namespace Skyline.DataMiner.SDM.AssetManagement.Models
{
    using System;
    using System.ComponentModel;
    using SharedCommonLibrary.AssetManagement.State_Management;
    using SharedMappers.DomIds;

    using Skyline.DataMiner.Net.Apps.DataMinerObjectModel;
    using Skyline.DataMiner.SDM.AssetManagement.Common.Exceptions;
    using Skyline.DataMiner.SDM.AssetManagement.Common.Extensions;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Validations;

    [AllowSdmMiddleware]
    public interface IAssetRepository : IBulkRepository<Asset>
    {
        /// <summary>
        /// Infrastructure hook used by <c>AssetDomRepositoryExtensions.TransitionTo</c>. Do not call directly:
        /// it validates and executes the transition but does not preserve pending edits or prepare state history tracking.
        /// Use the <c>TransitionTo</c> extension method instead.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        Asset TransitionToInternal(Asset asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum newState);

        /// <summary>
        /// Validates a transition without performing any writes. A request to stay in the current state is a no-op.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        void EnsureTransitionAllowedInternal(Asset asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum newState);

        /// <summary>
        /// Infrastructure hook for <c>UpdateAndTransitionTo</c>. Validates before calling the middleware-backed
        /// update and checks the updated asset's path before executing the transition.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        Asset UpdateAndTransitionToInternal(
            Asset asset,
            SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum newState,
            Func<Asset, Asset> update);

        /// <summary>
        /// Infrastructure hook for leaving In Transit. Runs the full Update validation (honouring the asset's
        /// internal save flags) on a candidate without writing, so placement problems surface before any transition.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        void EnsureInTransitExitValidInternal(Asset candidate);
    }

    internal partial class AssetDomRepository : IAssetRepository
    {
        internal TransitionValidatorBase<Asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum> TransitionValidator { get; set; }

        public Asset TransitionToInternal(Asset asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum newState)
        {
            EnsureTransitionAllowedInternal(asset, newState);

            return asset.State == newState ? asset : ExecuteStateTransition(asset, newState);
        }

        public Asset UpdateAndTransitionToInternal(
            Asset asset,
            SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum newState,
            Func<Asset, Asset> update)
        {
            if (update == null) throw new ArgumentNullException(nameof(update));

            EnsureTransitionAllowedInternal(asset, newState);

            var identifier = asset.Identifier;
            var previousState = asset.State;
            var updated = update(asset) ?? throw new InvalidOperationException("The update did not return an Asset.");
            if (previousState == newState)
            {
                return updated;
            }

            if (!String.Equals(updated.Identifier, identifier, StringComparison.OrdinalIgnoreCase) || updated.State != previousState)
            {
                throw new InvalidOperationException("The update returned a different Asset or source state than was validated.");
            }

            EnsureTransitionPathAllowed(updated, newState);
            var transitioned = ExecuteStateTransition(updated, newState);
            AssetDomRepositoryExtensions.MarkStateChange(transitioned, previousState);
            return transitioned;
        }

        public void EnsureInTransitExitValidInternal(Asset candidate)
        {
            if (candidate == null) throw new ArgumentNullException(nameof(candidate));

            var validator = TransitionValidator ?? throw new InvalidOperationException("No transition validator is configured for the Asset repository.");
            var result = validator.Validate(candidate, RepositoryAction.Update);
            if (!result.IsValid)
            {
                throw new AssetTransitionValidationException(result);
            }
        }

        public void EnsureTransitionAllowedInternal(Asset asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum newState)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));

            if (asset.State == newState)
            {
                return;
            }

            EnsureTransitionPathAllowed(asset, newState);
            var validator = TransitionValidator ?? throw new InvalidOperationException("No transition validator is configured for the Asset repository.");
            validator.EnsureTransitionAllowed(asset, newState);
        }

        private static void EnsureTransitionPathAllowed(Asset asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum newState)
        {
            if (!StateMachine.IsTransitionAllowed(asset.State, newState))
            {
                throw new InvalidOperationException($"State transition from {asset.State} to {newState} is not allowed.");
            }

            asset.ValidateTransitionPath(newState);
        }

        private Asset ExecuteStateTransition(Asset asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum toState)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));

            try
            {
                var transitions = StateMachine.GetTransitionPath(asset.State, toState);

                if (transitions.Count == 0)
                {
                    throw new InvalidOperationException($"No valid transition path found from {asset.State} to {toState}.");
                }

                var instanceId = new DomInstanceId(Guid.Parse(asset.Identifier))
                {
                    ModuleId = AssetDomMapper.ModuleId
                };

                DomInstance currentInstance = null;
                foreach (var transitionId in transitions)
                {
                    currentInstance = helper.DomInstances.DoStatusTransition(instanceId, SlcAsset_Management.Behaviors.Asset_Behavior.Transitions.ToValue(transitionId));
                }

                if (currentInstance == null)
                {
                    throw new InvalidOperationException($"State transition failed for asset '{asset.Identifier}' to {toState}.");
                }

                return FromInstance(currentInstance);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Failed to transition asset '{asset.Identifier}' from {asset.State} to {toState}: {ex.Message}",
                    ex);
            }
        }
    }
}