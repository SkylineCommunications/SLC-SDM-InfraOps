namespace Skyline.DataMiner.SDM.AssetManagement.Models
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Skyline.DataMiner.Net.Helper;
    using Skyline.DataMiner.Net.Messages.SLDataGateway;
    using Skyline.DataMiner.SDM.FacilityManagement.Models;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Extensions;

    public static partial class AssetDomRepositoryExtensions
    {
        /// <summary>
        /// Filter that excludes Disposed assets. Disposed assets keep their Location but never occupy it.
        /// </summary>
        internal static FilterElement<Asset> NotDisposed()
        {
            return AssetExposers.State.NotEqual(SharedMappers.DomIds.SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Disposed);
        }

        /// <summary>
        /// Reads assets currently located in the specified rack. Disposed assets are excluded.
        /// </summary>
        /// <param name="repository">The repository to read from.</param>
        /// <param name="rackIdentifier">The rack's DOM identifier.</param>
        /// <param name="excludeAssetIds">Optional asset identifiers to exclude from the results, compared without regard to case.</param>
        /// <returns>The matching assets, excluding the specified identifiers.</returns>
        /// <exception cref="ArgumentNullException">The repository is null.</exception>
        /// <exception cref="ArgumentException">The rack identifier is not a valid, non-empty GUID.</exception>
        public static IEnumerable<Asset> ReadByRackIdentifier(
            this IReadableRepository<Asset> repository,
            string rackIdentifier,
            IEnumerable<string> excludeAssetIds = null)
        {
            if (repository == null)
            {
                throw new ArgumentNullException(nameof(repository));
            }

            if (!Guid.TryParse(rackIdentifier, out var rackId) || rackId == Guid.Empty)
            {
                throw new ArgumentException("A valid rack identifier is required.", nameof(rackIdentifier));
            }

            var excludedIds = new HashSet<string>(excludeAssetIds ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            var filter = AssetExposers.Location.RackId.Equal(new SdmObjectReference<Rack>(rackIdentifier)).AND(NotDisposed());
            return repository.Read(filter).Where(asset => !excludedIds.Contains(asset.Identifier));
        }

        /// <summary>
        /// Reads assets currently located in the specified rack. Disposed assets are excluded.
        /// </summary>
        /// <param name="repository">The repository to read from.</param>
        /// <param name="rackReference">The rack reference.</param>
        /// <param name="excludeAssetIds">Optional asset identifiers to exclude from the results, compared without regard to case.</param>
        /// <returns>The matching assets, excluding the specified identifiers.</returns>
        /// <exception cref="ArgumentNullException">The repository is null.</exception>
        /// <exception cref="ArgumentException">The rack reference does not contain a valid, non-empty GUID.</exception>
        public static IEnumerable<Asset> ReadByRackIdentifier(
            this IReadableRepository<Asset> repository,
            SdmObjectReference<Rack> rackReference,
            IEnumerable<string> excludeAssetIds = null)
        {
            return ReadByRackIdentifier(repository, rackReference.Identifier, excludeAssetIds);
        }

        /// <summary>
        /// Reads the object matching the given identifier. Recommended to use <see cref="ReadByIdentifiers(IReadableRepository{Asset}, IEnumerable{string})"/> when retrieving multiple values.
        /// </summary>
        /// <param name="repository">The repository to read from.</param>
        /// <param name="id">The identifier to match.</param>
        /// <returns>The matching object, or <see langword="null"/> if none exists.</returns>
        public static Asset ReadByIdentifier(this IReadableRepository<Asset> repository, string id)
        {
            return ReadByIdentifiers(repository, new[] { id }).SingleOrDefault();
        }

        /// <summary>
        /// Reads objects matching any supplied identifiers in one combined retrieval.
        /// </summary>
        /// <param name="repository">The repository to read from.</param>
        /// <param name="identifiers">The identifiers to match.</param>
        /// <returns>The matching objects, or <see langword="null"/> when no values are supplied.</returns>
        public static IEnumerable<Asset> ReadByIdentifiers(this IReadableRepository<Asset> repository, IEnumerable<string> identifiers)
        {
            var notNullIdentifiers = identifiers?.Where(identifier => Guid.TryParse(identifier, out _));
            if (notNullIdentifiers.IsNullOrEmpty())
            {
                return Array.Empty<Asset>();
            }

            return RepositoryQueryExtensions.ReadByBigOrFilter(repository, notNullIdentifiers, value => AssetExposers.Identifier.Equal(value));
        }

    }
}
