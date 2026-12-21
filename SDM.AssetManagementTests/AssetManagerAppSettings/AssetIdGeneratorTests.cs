namespace SDM.AssetManagement.Tests.AssetManagerAppSettings
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using FluentAssertions;
    using FluentAssertions.Execution;

    using SDM.AssetManagement.Tests.Setup;

    using Skyline.DataMiner.Net.Messages.SLDataGateway;
    using Skyline.DataMiner.SDM;
    using Skyline.DataMiner.SDM.AssetManagement.Helpers;
    using Skyline.DataMiner.SDM.AssetManagement.Models;

    [TestClass]
    public class AssetIdGeneratorTests : BaseRepositoryTest
    {
        private AssetClass _assetClass;
        private string _prefix;

        [TestInitialize]
        public void TestInitialize()
        {
            Helper.PopulateWithDemoData(DemoDataLayer.AssetClasses);
            _assetClass = Helper.TestData.AssetClasses.First();
            _prefix = AssetIdGenerator.SanitizePrefix(_assetClass.Name);
        }

        [TestMethod]
        public void AppSettings_AutoAssetIdFields_RoundTrip()
        {
            var settings = CreateSettings(true, 42, 5, 6);

            var reloaded = Reload(settings);

            using (new AssertionScope())
            {
                reloaded.EnableAutoAssetId.Should().BeTrue();
                reloaded.AssetIdNextSequence.Should().Be(42);
                reloaded.AssetIdIncrement.Should().Be(5);
                reloaded.AssetIdMinimumDigits.Should().Be(6);
            }
        }

        [TestMethod]
        public void Create_AutoIdEnabled_EmptyAssetId_AllocatesSequentialIds()
        {
            var settings = CreateSettings(true, 1, 2, 3);

            var first = Helper.AssetManagement.Assets.Create(NewAsset());
            var second = Helper.AssetManagement.Assets.Create(NewAsset());

            using (new AssertionScope())
            {
                first.AssetID.Should().Be($"{_prefix}-001");
                second.AssetID.Should().Be($"{_prefix}-003");
                Reload(settings).AssetIdNextSequence.Should().Be(5);
            }
        }

        [TestMethod]
        public void Create_AutoIdEnabled_WithAssetId_KeepsItAndCounter()
        {
            var settings = CreateSettings(true);

            var created = Helper.AssetManagement.Assets.Create(NewAsset("MANUAL-1"));

            using (new AssertionScope())
            {
                created.AssetID.Should().Be("MANUAL-1");
                Reload(settings).AssetIdNextSequence.Should().Be(1);
            }
        }

        [TestMethod]
        public void Create_AutoIdDisabled_EmptyAssetId_FailsValidation()
        {
            var settings = CreateSettings(false);

            Action act = () => Helper.AssetManagement.Assets.Create(NewAsset());

            act.Should().Throw<Exception>().WithMessage("*Asset ID cannot be empty*");
            Reload(settings).AssetIdNextSequence.Should().Be(1);
        }

        [TestMethod]
        public void Create_AutoIdDisabled_WithAssetId_KeepsIt()
        {
            CreateSettings(false);

            Helper.AssetManagement.Assets.Create(NewAsset("MANUAL-2")).AssetID.Should().Be("MANUAL-2");
        }

        [TestMethod]
        public void Update_AutoIdEnabled_NeverAllocates()
        {
            var settings = CreateSettings(true);
            var created = Helper.AssetManagement.Assets.Create(NewAsset());

            created.Name = "Renamed " + Guid.NewGuid();
            var updated = Helper.AssetManagement.Assets.Update(created);

            using (new AssertionScope())
            {
                updated.AssetID.Should().Be($"{_prefix}-0001");
                Reload(settings).AssetIdNextSequence.Should().Be(2);
            }
        }

        [TestMethod]
        public void CreateOrUpdate_AutoIdEnabled_AllocatesOnlyNewAssets()
        {
            var settings = CreateSettings(true);
            var existing = Helper.AssetManagement.Assets.Create(NewAsset());
            existing.Name = "Renamed " + Guid.NewGuid();

            var saved = Helper.AssetManagement.Assets.CreateOrUpdate(new List<Asset> { existing, NewAsset(), NewAsset() });

            using (new AssertionScope())
            {
                saved.Select(asset => asset.AssetID).Should().BeEquivalentTo($"{_prefix}-0001", $"{_prefix}-0002", $"{_prefix}-0003");
                Reload(settings).AssetIdNextSequence.Should().Be(4);
            }
        }

        [TestMethod]
        public void BulkCreate_AutoIdEnabled_MixedIds_AllocatesOnlyEmptyOnes()
        {
            var settings = CreateSettings(true);

            var created = Helper.AssetManagement.Assets.Create(new List<Asset> { NewAsset(), NewAsset("MANUAL-3") });

            using (new AssertionScope())
            {
                created.Select(asset => asset.AssetID).Should().BeEquivalentTo($"{_prefix}-0001", "MANUAL-3");
                Reload(settings).AssetIdNextSequence.Should().Be(2);
            }
        }

        [TestMethod]
        public void BulkCreate_AutoIdEnabled_OneWithoutAssetClass_AllocatesNothing()
        {
            var settings = CreateSettings(true);
            var valid = NewAsset();
            var withoutClass = NewAsset();
            withoutClass.AssetClassId = default;

            Action act = () => Helper.AssetManagement.Assets.Create(new List<Asset> { valid, withoutClass });

            act.Should().Throw<Exception>().WithMessage("*Asset Class is required to generate an Asset ID*");
            using (new AssertionScope())
            {
                valid.AssetID.Should().BeNullOrEmpty();
                Reload(settings).AssetIdNextSequence.Should().Be(1);
            }
        }

        [TestMethod]
        public void Create_AutoIdEnabled_SkipsIdsAlreadyInUse()
        {
            var settings = CreateSettings(false);
            foreach (var sequence in Enumerable.Range(1, 50))
            {
                Helper.AssetManagement.Assets.Create(NewAsset(AssetIdGenerator.Compose(_prefix, sequence, 4)));
            }

            settings.EnableAutoAssetId = true;
            Helper.AssetManagement.AppSettings.Update(settings);

            Helper.AssetManagement.Assets.Create(NewAsset()).AssetID.Should().Be($"{_prefix}-0051");
        }

        [TestMethod]
        public void Create_AutoIdEnabled_IdsAboveCounter_AreSkippedAndCounterOnlyGoesUp()
        {
            var settings = CreateSettings(true);
            foreach (var existing in new[] { 1, 2, 3, 7 })
            {
                Helper.AssetManagement.Assets.Create(NewAsset(AssetIdGenerator.Compose(_prefix, existing, 4)));
            }

            var created = Enumerable.Range(0, 4).Select(_ => Helper.AssetManagement.Assets.Create(NewAsset()).AssetID).ToList();

            using (new AssertionScope())
            {
                created.Should().Equal($"{_prefix}-0004", $"{_prefix}-0005", $"{_prefix}-0006", $"{_prefix}-0008");
                Reload(settings).AssetIdNextSequence.Should().Be(9);
            }
        }

        [TestMethod]
        public void Create_AutoIdEnabled_WithTwoSettingsInstances_Fails()
        {
            CreateSettings(true);
            CreateSettings(true);

            Action act = () => Helper.AssetManagement.Assets.Create(NewAsset());

            act.Should().Throw<InvalidOperationException>().WithMessage("*More than one Asset Manager app settings*");
        }

        [TestMethod]
        public void PeekNextAssetId_DoesNotReserve()
        {
            var settings = CreateSettings(true, 7);

            var first = Helper.AssetManagement.PeekNextAssetId(_assetClass.Name);
            var second = Helper.AssetManagement.PeekNextAssetId(_assetClass.Name);
            var created = Helper.AssetManagement.Assets.Create(NewAsset());

            using (new AssertionScope())
            {
                first.Should().Be($"{_prefix}-0007");
                second.Should().Be(first);
                created.AssetID.Should().Be(first);
                Reload(settings).AssetIdNextSequence.Should().Be(8);
            }
        }

        [TestMethod]
        public void PeekNextAssetId_Disabled_ReturnsNull()
        {
            CreateSettings(false);

            using (new AssertionScope())
            {
                Helper.AssetManagement.PeekNextAssetId("Switch").Should().BeNull();
                Helper.AssetManagement.IsAutoAssetIdEnabled().Should().BeFalse();
            }
        }

        [TestMethod]
        public void PeekNextAssetId_InvalidSettings_FallBackToDefaults()
        {
            CreateSettings(true, 0, 0, 0);

            Helper.AssetManagement.PeekNextAssetId("Rack").Should().Be("Rack-0001");
        }

        [TestMethod]
        public void PeekNextAssetId_EmptyClassName_Throws()
        {
            CreateSettings(true);

            Helper.AssetManagement.Invoking(x => x.PeekNextAssetId(" ")).Should().Throw<ArgumentException>();
        }

        [TestMethod]
        public void Compose_And_SanitizePrefix_BehaveAsExpected()
        {
            using (new AssertionScope())
            {
                AssetIdGenerator.SanitizePrefix("Power Dist. Unit/2").Should().Be("PowerDistUnit2");
                AssetIdGenerator.SanitizePrefix(null).Should().BeEmpty();
                AssetIdGenerator.Compose("Rack", 7, 4).Should().Be("Rack-0007");
            }
        }

        private AssetManagerAppSettings CreateSettings(bool enabled, long next = 1, long increment = 1, long minDigits = 4)
        {
            var settings = new AssetManagerAppSettings
            {
                Identifier = Guid.NewGuid().ToString(),
                EnableAutoAssetId = enabled,
                AssetIdNextSequence = next,
                AssetIdIncrement = increment,
                AssetIdMinimumDigits = minDigits,
            };

            return Helper.AssetManagement.AppSettings.Create(settings);
        }

        private AssetManagerAppSettings Reload(AssetManagerAppSettings settings)
        {
            return Helper.AssetManagement.AppSettings.Read(AssetManagerAppSettingsExposers.Identifier.Equal(settings.Identifier)).Single();
        }

        private Asset NewAsset(string assetId = null)
        {
            return new Asset
            {
                AssetID = assetId,
                Name = "Generated " + Guid.NewGuid(),
                AssetClassId = new SdmObjectReference<AssetClass>(_assetClass.Identifier),
            };
        }
    }
}
