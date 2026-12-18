namespace Skyline.DataMiner.SDM.AssetManagement.Models
{
    using System;
    using System.Linq;

    using SharedMappers.DomIds;

    using Skyline.DataMiner.SDM.AssetManagement.Common.Exceptions;
    using Skyline.DataMiner.SDM.AssetManagement.Common.Validation;
    using Skyline.DataMiner.Utils.InfraOps.Common.Fields;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Validations;

    public static partial class AssetDomRepositoryExtensions
    {
        /// <summary>
        /// Transitions asset to a new state.
        /// Use this AFTER updating fields if the new state has different validation rules.
        /// When leaving <c>In Transit</c> the proposed Destination Location becomes the Location and the Destination Location is cleared
        /// (Not Available clears both; Disposed saves the Location before the transition because it is read-only afterwards).
        /// Pending Location edits are discarded on success; other pending edits remain unsaved.
        /// If a step fails after something was committed, the asset is moved back to <c>In Transit</c> with its original
        /// Location and Destination Location when the state machine allows it.
        /// When entering <c>In Transit</c>, the destination is validated before the transition and saved afterwards.
        /// If that save fails, the transition may already be persisted.
        /// </summary>
        /// <param name="repository">The asset repository.</param>
        /// <param name="asset">The asset to transition.</param>
        /// <param name="newState">The new state to transition the asset to.</param>
        /// <exception cref="Common.Exceptions.AssetTransitionValidationException">The destination is missing or invalid for entry or exit (except an exit to Not Available).</exception>
        /// <exception cref="InvalidOperationException">A step failed after the transition started.</exception>
        public static Asset TransitionTo(this IAssetRepository repository, Asset asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum newState)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));

            if(asset.State == newState)
            {
                return asset;
            }

            var initialState = asset.State;
            var leavingInTransit = initialState == SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit;
            var enteringInTransit = newState == SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit;
            var destinationSnapshot = enteringInTransit || leavingInTransit ? CopyLocation(asset.DestinationLocation, new AssetLocation()) : null;
            var changes = SdmChangeTracking.RevertFieldChanges(asset);
            ApplyChangesResult result;
            var transitLocationChangesHandled = false;

            try
            {
                if (leavingInTransit)
                {
                    asset = ExitInTransit(repository, asset, newState, destinationSnapshot);
                    transitLocationChangesHandled = true;
                }
                else if (enteringInTransit)
                {
                    asset = EnterInTransit(repository, asset, newState, destinationSnapshot);
                    transitLocationChangesHandled = true;
                }
                else
                {
                    asset = repository.TransitionToInternal(asset, newState);
                }
            }
            finally
            {
                result = SdmChangeTracking.ApplyFieldChanges(asset, transitLocationChangesHandled
                    ? changes.Where(change => change.Section != nameof(Asset.DestinationLocation)
                        && (!leavingInTransit || change.Section != nameof(Asset.Location)))
                    : changes);
            }

            MarkStateChange(asset, initialState);

            if (result?.Skipped.Any() ?? false)
            {
                var skippedFields = string.Join(Environment.NewLine, result.Skipped.Select(s => $"{s.Change.FieldName} - Reason: {s.Reason}"));
                throw new InvalidOperationException($"Failed to apply changes to the asset after transitioning to {newState}.{Environment.NewLine}Skipped fields:{Environment.NewLine}{skippedFields}");
            }

            return asset;
        }

        /// <summary>
        /// Validates entry, transitions the asset, and saves the proposed destination.
        /// </summary>
        /// <param name="repository">The asset repository.</param>
        /// <param name="asset">The original asset with pending field edits reverted; state tracking is retained.</param>
        /// <param name="newState">The In Transit state.</param>
        /// <param name="destination">The proposed destination captured before reverting pending edits.</param>
        private static Asset EnterInTransit(
            IAssetRepository repository,
            Asset asset,
            SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum newState,
            AssetLocation destination)
        {
            EnsureInTransitEntryValid(repository, asset, newState, destination);

            asset = repository.TransitionToInternal(asset, newState);
            CopyLocation(destination, asset.DestinationLocation);
            var transitioned = asset;
            var originalSaveFlags = transitioned.SaveFlags;
            transitioned.SaveFlags |= AssetSaveFlags.ForceDestinationLocationValidation;

            try
            {
                asset = repository.Update(asset)
                    ?? throw new InvalidOperationException("The update did not return an Asset.");
                asset.SaveFlags = originalSaveFlags;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Asset '{transitioned.Identifier}' entered 'In Transit', but saving its Destination Location could not be confirmed. Re-read the asset before retrying.", ex);
            }
            finally
            {
                transitioned.SaveFlags = originalSaveFlags;
            }

            return asset;
        }

        /// <summary>
        /// Validates entry before any transition or destination update and throws if validation fails.
        /// </summary>
        /// <param name="repository">The asset repository.</param>
        /// <param name="asset">The original asset with pending field edits reverted; state tracking is retained.</param>
        /// <param name="newState">The In Transit state used temporarily for update validation.</param>
        /// <param name="destination">The proposed destination captured before reverting pending edits.</param>
        /// <remarks>
        /// Uses the asset's loaded values without re-reading it. The temporary destination and state are reverted
        /// before returning or propagating an error.
        /// </remarks>
        private static void EnsureInTransitEntryValid(
            IAssetRepository repository,
            Asset asset,
            SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum newState,
            AssetLocation destination)
        {
            repository.EnsureTransitionAllowedInternal(asset, newState);

            if (destination.IsEmpty)
            {
                var validation = new ValidationResult();
                validation.AddFailReason(AssetValidationHandler.AssetValidationField.DestinationLocation, "Destination Location is required to enter the 'In Transit' state.");
                throw new AssetTransitionValidationException(validation);
            }

            var originalState = asset.State;
            var stateWasChanged = asset.StateField.Changed;
            var destinationTracking = asset.DestinationLocation.Clone();
            var originalSaveFlags = asset.SaveFlags;
            try
            {
                CopyLocation(destination, asset.DestinationLocation);
                asset.State = newState;
                asset.SaveFlags |= AssetSaveFlags.ForceDestinationLocationValidation;
                repository.EnsureAssetUpdateValidInternal(asset);
            }
            finally
            {
                asset.DestinationLocation.RestoreChangeTracking(destinationTracking);
                asset.SaveFlags = originalSaveFlags;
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

        // The transition returns a freshly loaded asset whose state is already the original value.
        // Re-baseline the field on the previous state so GetChanges reports previous -> new.
        internal static void MarkStateChange(Asset asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum previousState)
        {
            var currentState = asset.State;
            if (currentState == previousState || !(asset.StateField is IDomInstanceFieldApplyChanges stateField))
            {
                return;
            }

            asset.State = previousState;
            stateField.ApplyChanges();
            asset.State = currentState;
        }

        /// <summary>
        /// Updates fields first, then transitions state. The transition path and business rules are checked
        /// before the update and rechecked as required by the transition path.
        /// If a later validation or transition step fails, the field update may remain persisted.
        /// Use when you need to prepare the asset for the new state.
        /// When entering <c>In Transit</c>, the destination is set aside while other fields are updated, then
        /// validated and saved through <see cref="TransitionTo"/>. A failed write may have persisted.
        /// When leaving <c>In Transit</c> pending Location edits are discarded. The Destination Location is saved with
        /// the update first, then moved into the Location as described on <see cref="TransitionTo"/>.
        /// </summary>
        /// <param name="repository">The asset repository.</param>
        /// <param name="asset">The asset to update and transition.</param>
        /// <param name="newState">The new state to transition the asset to.</param>
        public static Asset UpdateAndTransitionTo(this IAssetRepository repository, Asset asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum newState)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));

            if (asset.State != newState && newState == SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit)
            {
                repository.EnsureTransitionAllowedInternal(asset, newState);

                var destinationTracking = (AssetLocation)asset.DestinationLocation.Clone();
                var identifier = asset.Identifier;
                var previousState = asset.State;
                try
                {
                    SdmChangeTracking.RevertFieldChanges(asset.DestinationLocation);
                    var updated = repository.Update(asset) ?? throw new InvalidOperationException("The update did not return an Asset.");
                    if (!String.Equals(updated.Identifier, identifier, StringComparison.OrdinalIgnoreCase) || updated.State != previousState)
                    {
                        throw new InvalidOperationException("The update returned a different Asset or source state than was validated.");
                    }

                    CopyLocation(destinationTracking, updated.DestinationLocation);
                    return repository.TransitionTo(updated, newState);
                }
                catch
                {
                    asset.DestinationLocation.RestoreChangeTracking(destinationTracking);
                    throw;
                }
            }

            if (asset.State == SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit && newState != asset.State)
            {
                var locationChanges = SdmChangeTracking.RevertFieldChanges(asset.Location);
                try
                {
                    repository.EnsureTransitionAllowedInternal(asset, newState);

                    var updated = repository.Update(asset) ?? throw new InvalidOperationException("The update did not return an Asset.");
                    var destination = CopyLocation(updated.DestinationLocation, new AssetLocation());
                    var exited = ExitInTransit(repository, updated, newState, destination);
                    MarkStateChange(exited, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);
                    return exited;
                }
                catch (Exception ex)
                {
                    var restored = SdmChangeTracking.ApplyFieldChanges(asset.Location, locationChanges);
                    if (restored.Skipped.Any())
                    {
                        var skippedFields = string.Join(Environment.NewLine, restored.Skipped.Select(s => $"{s.Change.FieldName} - Reason: {s.Reason}"));
                        throw new AggregateException($"Failed to restore pending Location changes.{Environment.NewLine}{skippedFields}", ex);
                    }

                    throw;
                }
            }

            return repository.UpdateAndTransitionToInternal(asset, newState, repository.Update);
        }

        /// <summary>
        /// Transitions state first, then updates fields.
        /// Order: State transition occurs, then fields are updated.
        /// If the field update fails, the state transition remains persisted.
        /// Use when the new state enables certain field changes.
        /// 
        /// Example: Transitioning to In Repair before changing Location.
        /// </summary>
        /// <param name="repository">The asset repository.</param>
        /// <param name="asset">The asset to transition and update.</param>
        /// <param name="newState">The new state to transition the asset to.</param>
        public static Asset TransitionAndUpdate(this IAssetRepository repository, Asset asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum newState)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));

            var enteringInTransit = asset.State != newState
                && newState == SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit;
            asset = AssetDomRepositoryExtensions.TransitionTo(repository, asset, newState);

            // Entry already saved the destination; skip an empty second write.
            if (enteringInTransit && SdmChangeTracking.GetFieldChanges(asset)
                .All(change =>
                {
                    var isStateChange = change.Section == null && change.FieldName == nameof(Asset.State);
                    return isStateChange;
                }))
            {
                return asset;
            }

            return repository.Update(asset);
        }

    }
}
