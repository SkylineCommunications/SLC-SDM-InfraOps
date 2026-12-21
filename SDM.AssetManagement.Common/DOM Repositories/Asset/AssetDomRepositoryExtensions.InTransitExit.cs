namespace Skyline.DataMiner.SDM.AssetManagement.Models
{
    using System;

    using SharedCommonLibrary.AssetManagement.State_Management;
    using SharedMappers.DomIds;

    using Skyline.DataMiner.SDM.AssetManagement.Common.Exceptions;
    using Skyline.DataMiner.SDM.AssetManagement.Common.Validation;
    using Skyline.DataMiner.Utils.InfraOps.Common.Fields;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Validations;

    public static partial class AssetDomRepositoryExtensions
    {
        private const AssetSaveFlags InTransitExitFlags = AssetSaveFlags.SkipLocationEditGuard | AssetSaveFlags.SkipDestinationRequired;

        // States in which the consumer DOM behavior makes the Asset Location fields read-only.
        private static readonly System.Collections.Generic.HashSet<SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum> LocationLockedStates = new System.Collections.Generic.HashSet<SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum>
        {
            SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Installed,
            SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InService,
            SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Disposed,
        };

        /// <summary>
        /// Leaves the In Transit state: Location takes the Destination, Destination is cleared.
        /// Not Available wipes both. Installed, In Service and Disposed lock the location, so it is saved before the transition.
        /// The Location/Destination snapshot is restored, and the asset moved back to In Transit when the state
        /// machine allows it, if a step fails after something was committed.
        /// </summary>
        private static Asset ExitInTransit(
            IAssetRepository repository,
            Asset asset,
            SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum newState,
            AssetLocation destination)
        {
            repository.EnsureTransitionAllowedInternal(asset, newState);

            var wipe = newState == SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.NotAvailable;
            var locksLocation = LocationLockedStates.Contains(newState);

            var locationSnapshot = CopyLocation(asset.Location, new AssetLocation());
            var destinationSnapshot = CopyLocation(asset.DestinationLocation, new AssetLocation());

            if (!wipe && destination.IsEmpty)
            {
                var result = new ValidationResult();
                result.AddFailReason(AssetValidationHandler.AssetValidationField.DestinationLocation, "Destination Location is required to leave the 'In Transit' state.");
                throw new AssetTransitionValidationException(result);
            }

            if (!wipe)
            {
                PreflightInTransitExit(repository, asset, destination, newState);
            }

            var identifier = asset.Identifier;
            var locationTracking = asset.Location.Clone();
            var destinationTracking = asset.DestinationLocation.Clone();
            Asset current = asset;

            try
            {
                if (locksLocation)
                {
                    // Location is read-only in the target state (including the Installed hop towards In Service), so it has to be saved first.
                    current = SaveLocations(repository, asset, destination, InTransitExitFlags);
                }

                current = repository.TransitionToInternal(current, newState);

                return locksLocation
                    ? current
                    : SaveLocations(repository, current, wipe ? null : destination, AssetSaveFlags.SkipLocationEditGuard);
            }
            catch (Exception ex)
            {
                RestoreWorkingCopy(asset, locationTracking, destinationTracking, AssetSaveFlags.None);

                var toThrow = CompensateInTransitExit(repository, identifier, locationSnapshot, destinationSnapshot, ex);
                if (toThrow == null)
                {
                    throw;
                }

                throw toThrow;
            }
        }

        // Saves Location = newLocation (empty when null) and clears Destination on the given asset.
        private static Asset SaveLocations(IAssetRepository repository, Asset asset, AssetLocation newLocation, AssetSaveFlags flags)
        {
            CopyLocation(newLocation ?? new AssetLocation(), asset.Location);
            CopyLocation(new AssetLocation(), asset.DestinationLocation);

            var originalSaveFlags = asset.SaveFlags;
            asset.SaveFlags = flags | (newLocation == null ? AssetSaveFlags.None : AssetSaveFlags.ForceActualLocationValidation);
            try
            {
                var updated = repository.Update(asset);
                if (updated != null)
                {
                    updated.SaveFlags = originalSaveFlags;
                }

                return updated;
            }
            finally
            {
                asset.SaveFlags = originalSaveFlags;
            }
        }

        private static void RestoreWorkingCopy(
            Asset asset,
            ChangeTrackingBase locationTracking,
            ChangeTrackingBase destinationTracking,
            AssetSaveFlags saveFlags)
        {
            asset.Location.RestoreChangeTracking(locationTracking);
            asset.DestinationLocation.RestoreChangeTracking(destinationTracking);
            asset.SaveFlags = saveFlags;
        }

        // Validates the proposed final state before the exit.
        private static void PreflightInTransitExit(
            IAssetRepository repository,
            Asset asset,
            AssetLocation destination,
            SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum newState)
        {
            var locationTracking = asset.Location.Clone();
            var destinationTracking = asset.DestinationLocation.Clone();
            var originalState = asset.State;
            var stateWasChanged = asset.StateField.Changed;
            var originalSaveFlags = asset.SaveFlags;

            try
            {
                CopyLocation(destination, asset.Location);
                CopyLocation(new AssetLocation(), asset.DestinationLocation);
                asset.State = newState;
                asset.SaveFlags = AssetSaveFlags.SkipLocationEditGuard | AssetSaveFlags.ForceActualLocationValidation;
                repository.EnsureAssetUpdateValidInternal(asset);
            }
            finally
            {
                RestoreWorkingCopy(asset, locationTracking, destinationTracking, originalSaveFlags);
                if (stateWasChanged)
                {
                    asset.State = originalState;
                }
                else
                {
                    asset.StateField.Reset();
                }
            }
        }

        // Returns null when nothing was committed (caller rethrows the original), otherwise the exception to throw.
        private static Exception CompensateInTransitExit(IAssetRepository repository, string identifier, AssetLocation locationSnapshot, AssetLocation destinationSnapshot, Exception original)
        {
            const SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum inTransit = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit;

            Asset current;
            try
            {
                current = repository.ReadByIdentifier(identifier);
            }
            catch (Exception readException)
            {
                return new AggregateException($"Leaving '{inTransit}' failed for asset '{identifier}' and its current state could not be determined.", original, readException);
            }

            if (current == null)
            {
                return new InvalidOperationException($"Leaving '{inTransit}' failed for asset '{identifier}' and the asset could no longer be found.", original);
            }

            var restored = false;
            try
            {
                if (current.State != inTransit)
                {
                    if (!StateMachine.IsTransitionAllowed(current.State, inTransit))
                    {
                        return new InvalidOperationException($"Leaving '{inTransit}' failed for asset '{identifier}'. The asset is now in state '{current.State}' and no transition back to '{inTransit}' is possible.", original);
                    }

                    current = repository.TransitionToInternal(current, inTransit);
                    restored = true;
                }

                if (current.Location != locationSnapshot || current.DestinationLocation != destinationSnapshot)
                {
                    CopyLocation(locationSnapshot, current.Location);
                    CopyLocation(destinationSnapshot, current.DestinationLocation);

                    current.SaveFlags = InTransitExitFlags;
                    try
                    {
                        repository.Update(current);
                    }
                    finally
                    {
                        current.SaveFlags = AssetSaveFlags.None;
                    }

                    restored = true;
                }
            }
            catch (Exception compensationException)
            {
                var reached = TryReadState(repository, identifier);
                return new AggregateException($"Leaving '{inTransit}' failed for asset '{identifier}' and restoring it failed. The asset is now in state '{reached}'.", original, compensationException);
            }

            return restored
                ? new InvalidOperationException($"Leaving '{inTransit}' failed for asset '{identifier}'. The asset was restored to '{inTransit}' with its original Location and Destination Location.", original)
                : null;
        }

        private static string TryReadState(IAssetRepository repository, string identifier)
        {
            try
            {
                return repository.ReadByIdentifier(identifier)?.State.ToString() ?? "unknown";
            }
            catch (Exception)
            {
                return "unknown";
            }
        }

        private static AssetLocation CopyLocation(AssetLocation source, AssetLocation target)
        {
            target.ParentAsset = source.ParentAsset;
            target.HolderNumber = source.HolderNumber;
            target.RackId = source.RackId;
            target.RackPosition = source.RackPosition;
            target.Side = source.Side;
            target.DeskId = source.DeskId;
            target.ContainerId = source.ContainerId;
            target.RoomId = source.RoomId;
            return target;
        }
    }
}
