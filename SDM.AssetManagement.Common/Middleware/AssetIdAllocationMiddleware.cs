namespace Skyline.DataMiner.SDM.AssetManagement.Common.Middleware
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using Skyline.DataMiner.Net.Messages.SLDataGateway;
    using Skyline.DataMiner.SDM.AssetManagement.Helpers;
    using Skyline.DataMiner.SDM.AssetManagement.Common.Validation;
    using Skyline.DataMiner.SDM.AssetManagement.Models;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Validations;

    using SLDataGateway.API.Types.Querying;

    /// <summary>
    /// Allocates the <see cref="Asset.AssetID"/> of new assets that have none, when automatic Asset ID generation is enabled.
    /// A supplied Asset ID is kept. Runs before validation, so validation sees the allocated ID. Handles single and bulk
    /// creates and the new-asset subset of create-or-update. Mirrors <c>JobIdAllocationMiddleware</c> in Plan &amp; Build.
    /// </summary>
    internal class AssetIdAllocationMiddleware : IBulkRepositoryMiddleware<Asset>
    {
        internal const string AssetClassRequired = "An Asset Class is required to generate an Asset ID.";

        private readonly IAssetManagementApiHelper _api;

        internal AssetIdAllocationMiddleware(IAssetManagementApiHelper api)
        {
            _api = api ?? throw new ArgumentNullException(nameof(api));
        }

        public Asset OnCreate(Asset oToCreate, Func<Asset, Asset> next)
        {
            Allocate(new List<Asset> { oToCreate }, single: true);
            return next(oToCreate);
        }

        public IReadOnlyCollection<Asset> OnCreate(IEnumerable<Asset> oToCreate, Func<IEnumerable<Asset>, IReadOnlyCollection<Asset>> next)
        {
            var assets = oToCreate.ToList();
            Allocate(assets, single: false);
            return next(assets);
        }

        public IReadOnlyCollection<Asset> OnCreateOrUpdate(IEnumerable<Asset> oToCreateOrUpdate, Func<IEnumerable<Asset>, IReadOnlyCollection<Asset>> next)
        {
            var assets = oToCreateOrUpdate.ToList();
            Allocate(assets.Where(asset => asset.IsNew).ToList(), single: false);
            return next(assets);
        }

        public IReadOnlyCollection<Asset> OnUpdate(IEnumerable<Asset> oToUpdate, Func<IEnumerable<Asset>, IReadOnlyCollection<Asset>> next) => next(oToUpdate);

        public Asset OnUpdate(Asset oToUpdate, Func<Asset, Asset> next) => next(oToUpdate);

        public void OnDelete(IEnumerable<Asset> oToDelete, Action<IEnumerable<Asset>> next) => next(oToDelete);

        public void OnDelete(Asset oToDelete, Action<Asset> next) => next(oToDelete);

        public IEnumerable<Asset> OnRead(FilterElement<Asset> filter, Func<FilterElement<Asset>, IEnumerable<Asset>> next) => next(filter);

        public IEnumerable<Asset> OnRead(IQuery<Asset> query, Func<IQuery<Asset>, IEnumerable<Asset>> next) => next(query);

        public long OnCount(FilterElement<Asset> filter, Func<FilterElement<Asset>, long> next) => next(filter);

        public long OnCount(IQuery<Asset> query, Func<IQuery<Asset>, long> next) => next(query);

        public IEnumerable<IPagedResult<Asset>> OnReadPaged(FilterElement<Asset> filter, Func<FilterElement<Asset>, IEnumerable<IPagedResult<Asset>>> next) => next(filter);

        public IEnumerable<IPagedResult<Asset>> OnReadPaged(IQuery<Asset> query, Func<IQuery<Asset>, IEnumerable<IPagedResult<Asset>>> next) => next(query);

        public IEnumerable<IPagedResult<Asset>> OnReadPaged(FilterElement<Asset> filter, int pageSize, Func<FilterElement<Asset>, int, IEnumerable<IPagedResult<Asset>>> next) => next(filter, pageSize);

        public IEnumerable<IPagedResult<Asset>> OnReadPaged(IQuery<Asset> query, int pageSize, Func<IQuery<Asset>, int, IEnumerable<IPagedResult<Asset>>> next) => next(query, pageSize);

        // All-or-nothing: nothing is allocated (and the counter is not advanced) when any asset that needs an ID is rejected.
        private void Allocate(List<Asset> assets, bool single)
        {
            var pending = assets.Where(asset => string.IsNullOrWhiteSpace(asset.AssetID)).ToList();
            if (pending.Count == 0 || !_api.IsAutoAssetIdEnabled())
            {
                return;
            }

            var classNames = ReadClassNames(pending);
            var results = pending.Select(asset => Check(asset, classNames)).ToList();
            if (results.Any(result => !result.IsValid))
            {
                throw single
                    ? (Exception)results[0].ToException()
                    : new BulkValidationException<Asset>(pending, results, a => string.IsNullOrEmpty(a.Name) ? "Asset" : $"Asset '{a.Name}'");
            }

            var ids = AssetIdGenerator.AllocateAssetIds(_api, pending.Select(asset => classNames[asset.AssetClassId.Identifier]).ToList());
            for (int i = 0; i < pending.Count; i++)
            {
                pending[i].AssetID = ids[i];
            }
        }

        private static ValidationResult Check(Asset asset, IDictionary<string, string> classNames)
        {
            var result = new ValidationResult();
            if (asset.AssetClassId.Identifier == null
                || !classNames.TryGetValue(asset.AssetClassId.Identifier, out var name)
                || string.IsNullOrWhiteSpace(AssetIdGenerator.SanitizePrefix(name)))
            {
                result.AddFailReason(AssetValidationHandler.AssetValidationField.AssetClass, AssetClassRequired);
            }

            return result;
        }

        private Dictionary<string, string> ReadClassNames(List<Asset> assets)
        {
            var classIds = assets
                .Select(asset => asset.AssetClassId.Identifier)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return _api.AssetClasses.ReadByIdentifiers(classIds)
                .ToDictionary(assetClass => assetClass.Identifier, assetClass => assetClass.Name, StringComparer.OrdinalIgnoreCase);
        }
    }
}
