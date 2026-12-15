namespace SDM.AssetManagement.Tests.Assets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;
    using Moq;

    using SDM.AssetManagement.Tests.Setup;

    using SharedMappers.DomIds;

    using Skyline.DataMiner.Net.Messages.SLDataGateway;
    using Skyline.DataMiner.SDM;
    using Skyline.DataMiner.SDM.AssetManagement.Helpers;
    using Skyline.DataMiner.SDM.AssetManagement.Models;
    using Skyline.DataMiner.SDM.Common.Services;

    [TestClass]
    public class SdmEntityLoaderTests : BaseRepositoryTest
    {
        private const int LookupCount = 10000;

        [TestMethod]
        public void GetAssetsByAssetClassAndSerialNumbers_WhenKeysSpanChunks_ReturnsMatchesFromEveryChunk()
        {
            var firstClassId = Guid.NewGuid().ToString();
            var lastClassId = Guid.NewGuid().ToString();
            var keys = Enumerable.Range(0, LookupCount)
                .Select(index => (AssetClassId: index % 2 == 0 ? firstClassId : lastClassId, SerialNumber: $"SN-{index}"))
                .ToList();
            var storedAssets = new[]
            {
                NewAsset("SERIAL-FIRST", firstClassId, serialNumber: keys[0].SerialNumber),
                NewAsset("SERIAL-LAST", lastClassId, serialNumber: keys[LookupCount - 1].SerialNumber),
                NewAsset("SERIAL-UNREQUESTED", firstClassId, serialNumber: "SN-NOT-REQUESTED"),
                NewAsset("SERIAL-WRONG-CLASS", Guid.NewGuid().ToString(), serialNumber: keys[0].SerialNumber),
                NewAsset("SERIAL-SWAPPED-FIRST", lastClassId, serialNumber: keys[0].SerialNumber),
                NewAsset("SERIAL-SWAPPED-LAST", firstClassId, serialNumber: keys[LookupCount - 1].SerialNumber),
            };
            new AssetDomRepository(Helper.Connection).Create(storedAssets);

            var (loader, readCount) = CreateLoaderCountingAssetReads();

            var results = loader.GetAssetsByAssetClassAndSerialNumbers(keys);

            readCount().Should().BeGreaterThan(1);
            results.Select(asset => asset.Identifier).Should().BeEquivalentTo(storedAssets.Take(2).Select(asset => asset.Identifier));
        }

        [TestMethod]
        public void GetChildAssetsByParentIds_WhenIdsSpanChunks_ReturnsMatchesFromEveryChunk()
        {
            var parentIds = Enumerable.Range(0, LookupCount)
                .Select(_ => Guid.NewGuid().ToString())
                .ToList();
            var expectedChildren = new[]
            {
                NewAsset("CHILD-FIRST", parentId: parentIds[0]),
                NewAsset("CHILD-LAST", parentId: parentIds[LookupCount - 1]),
            };
            new AssetDomRepository(Helper.Connection).Create(expectedChildren.Concat(new[]
            {
                NewAsset("CHILD-UNREQUESTED", parentId: Guid.NewGuid().ToString()),
            }));

            var (loader, readCount) = CreateLoaderCountingAssetReads();

            var results = loader.GetChildAssetsByParentIds(parentIds);

            readCount().Should().BeGreaterThan(1);
            results.Select(asset => asset.Identifier).Should().BeEquivalentTo(expectedChildren.Select(asset => asset.Identifier));
        }

        private (SdmEntityLoader Loader, Func<int> ReadCount) CreateLoaderCountingAssetReads()
        {
            var readCount = 0;
            var assets = new Mock<IAssetRepository>();
            assets.Setup(repository => repository.Read(It.IsAny<FilterElement<Asset>>()))
                .Callback<FilterElement<Asset>>(_ => readCount++)
                .Returns((FilterElement<Asset> filter) => Helper.AssetManagement.Assets.Read(filter));

            var assetManagement = new Mock<IAssetManagementApiHelper>();
            assetManagement.SetupGet(helper => helper.Assets).Returns(assets.Object);

            return (new SdmEntityLoader(assetManagement.Object), () => readCount);
        }

        private static Asset NewAsset(string assetId, string assetClassId = null, string serialNumber = null, string parentId = null)
        {
            var asset = new Asset
            {
                Identifier = Guid.NewGuid().ToString(),
                AssetID = assetId,
                Name = assetId,
                SerialNumber = serialNumber,
            };

            if (assetClassId != null)
            {
                asset.AssetClassId = new SdmObjectReference<AssetClass>(assetClassId);
            }

            if (parentId != null)
            {
                asset.Location.ParentAsset = new SdmObjectReference<Asset>(parentId);
            }

            return asset;
        }
    }
}
