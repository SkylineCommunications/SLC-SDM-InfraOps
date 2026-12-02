namespace Skyline.DataMiner.SDM.AssetManagement.Models
{
    using System;

    using SharedCommonLibrary.AssetManagement.State_Management;

    using SharedMappers.DomIds;

    using Skyline.DataMiner.Net.Apps.DataMinerObjectModel;
    using Skyline.DataMiner.SDM;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Validations;

    [AllowSdmMiddleware]
    public interface IAssetClassRepository : IBulkRepository<AssetClass>
    {
        AssetClass TransitionTo(AssetClass assetClass, SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum newState);
    }

    internal partial class AssetClassDomRepository : IAssetClassRepository
    {
        internal TransitionValidatorBase<AssetClass, SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum> TransitionValidator { get; set; }

        public AssetClass TransitionTo(
            AssetClass assetClass,
            SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum newState)
        {
            if (assetClass == null)
            {
                throw new ArgumentNullException(nameof(assetClass));
            }

            if (assetClass.State == newState)
            {
                return assetClass;
            }

            if (!StateMachine.IsTransitionAllowed(assetClass.State, newState))
            {
                throw new InvalidOperationException($"State transition from {assetClass.State} to {newState} is not allowed.");
            }

            var validator = TransitionValidator ?? throw new InvalidOperationException("No transition validator is configured for the Asset Class repository.");
            validator.EnsureTransitionAllowed(assetClass, newState);

            return ExecuteStateTransition(assetClass, newState);
        }

        private AssetClass ExecuteStateTransition(
            AssetClass assetClass,
            SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum toState)
        {
            if (assetClass == null)
            {
                throw new ArgumentNullException(nameof(assetClass));
            }

            try
            {
                var transitions = StateMachine.GetTransitionPath(assetClass.State, toState);
                if (transitions.Count == 0)
                {
                    throw new InvalidOperationException($"No valid transition path found from {assetClass.State} to {toState}.");
                }

                var instanceId = new DomInstanceId(Guid.Parse(assetClass.Identifier))
                {
                    ModuleId = AssetClassDomMapper.ModuleId,
                };

                DomInstance currentInstance = null;
                foreach (var transitionId in transitions)
                {
                    currentInstance = helper.DomInstances.DoStatusTransition(
                        instanceId,
                        SlcAsset_Management.Behaviors.Asset_Class_Behavior.Transitions.ToValue(transitionId));
                }

                if (currentInstance == null)
                {
                    throw new InvalidOperationException($"State transition failed for asset class '{assetClass.Identifier}' to {toState}.");
                }

                assetClass.State = SlcAsset_Management.Behaviors.Asset_Class_Behavior.Statuses.ToEnum(currentInstance.StatusId);
                return assetClass;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Failed to transition asset class '{assetClass.Identifier}' from {assetClass.State} to {toState}: {ex.Message}",
                    ex);
            }
        }
    }
}