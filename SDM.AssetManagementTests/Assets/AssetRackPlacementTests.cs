namespace SDM.AssetManagement.Tests.Assets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using Castle.DynamicProxy;

    using FluentAssertions;
    using FluentAssertions.Execution;

    using Microsoft.VisualStudio.TestTools.UnitTesting;
    using Moq;

    using SDM.AssetManagement.Tests.Setup;

    using SharedMappers.DomIds;

    using Skyline.DataMiner.Net.Messages.SLDataGateway;
    using Skyline.DataMiner.SDM;
    using Skyline.DataMiner.SDM.AssetManagement.Common.Exceptions;
    using Skyline.DataMiner.SDM.AssetManagement.Common.Validation;
    using Skyline.DataMiner.SDM.AssetManagement.Common.Validation.Reservations;
    using Skyline.DataMiner.SDM.AssetManagement.Helpers;
    using Skyline.DataMiner.SDM.AssetManagement.Models;
    using Skyline.DataMiner.SDM.AssetManagement.Validation;
    using Skyline.DataMiner.SDM.Common.Services;
    using Skyline.DataMiner.SDM.FacilityManagement.Models;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Validations;

    /// <summary>
    /// Rack placement boundary and occupancy tests, exercised through asset create/update validation.
    /// Ported from the SLC-S-InfraOps RackValidationHandler.ValidateRackSpace and RackHelper.AssignAssetToRack tests.
    /// </summary>
    [TestClass]
    public class AssetRackPlacementTests : BaseRepositoryTest
    {
        private const bool Top = true;
        private const bool Bottom = false;

        [TestInitialize]
        public void TestInitialize()
        {
            Helper.PopulateWithDemoData(DemoDataLayer.DeviceTypes);
        }

        #region Rack Space Boundaries

        [DataTestMethod]
        [DataRow(Bottom, 1, 1, DisplayName = "Bottom_1U_AtMinPosition")]
        [DataRow(Bottom, 10, 1, DisplayName = "Bottom_1U_AtMaxPosition")]
        [DataRow(Bottom, 9, 2, DisplayName = "Bottom_2U_AtLastFittingPosition")]
        [DataRow(Bottom, 1, 3, DisplayName = "Bottom_3U_AtMinPosition")]
        [DataRow(Bottom, 8, 3, DisplayName = "Bottom_3U_AtLastFittingPosition")]
        [DataRow(Bottom, 1, 10, DisplayName = "Bottom_MaxU_AtPosition1_FillsEntireRack")]
        [DataRow(Top, 1, 1, DisplayName = "Top_1U_AtMinPosition")]
        [DataRow(Top, 10, 1, DisplayName = "Top_1U_AtMaxPosition")]
        [DataRow(Top, 2, 2, DisplayName = "Top_2U_AtFirstValidPosition")]
        [DataRow(Top, 10, 2, DisplayName = "Top_2U_AtMaxPosition")]
        [DataRow(Top, 3, 3, DisplayName = "Top_3U_AtFirstValidPosition")]
        [DataRow(Top, 10, 3, DisplayName = "Top_3U_AtMaxPosition")]
        [DataRow(Top, 10, 10, DisplayName = "Top_MaxU_AtMaxPosition_FillsEntireRack")]
        public void Create_InTenUnitRack_WithinBoundaries_ShouldSucceed(bool topNumbering, int position, int heightU)
        {
            var rack = CreateRack(10, topNumbering);
            var assetClass = CreateRackAssetClass(heightU);

            var created = Helper.AssetManagement.Assets.Create(NewRackAsset("FIT", assetClass, rack, position));

            var reloaded = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(created.Identifier)).Single();
            using (new AssertionScope())
            {
                reloaded.Location.RackId.Identifier.Should().Be(rack.Identifier);
                reloaded.Location.RackPosition.Should().Be(position);
            }
        }

        [DataTestMethod]
        [DataRow(Bottom, 9, 5, DisplayName = "HeightGoesOutOfRack")]
        [DataRow(Bottom, 10, 2, DisplayName = "Bottom_2U_AtMaxPosition")]
        [DataRow(Bottom, 9, 3, DisplayName = "Bottom_3U_ExceedsAtPosition9")]
        [DataRow(Bottom, 2, 10, DisplayName = "Bottom_MaxU_AtPosition2")]
        [DataRow(Top, 1, 2, DisplayName = "Top_2U_AtMinPosition")]
        [DataRow(Top, 1, 3, DisplayName = "Top_3U_AtMinPosition")]
        [DataRow(Top, 1, 10, DisplayName = "Top_MaxU_AtMinPosition")]
        public void Create_InTenUnitRack_ExtendingBeyondBoundaries_ShouldFail(bool topNumbering, int position, int heightU)
        {
            var rack = CreateRack(10, topNumbering);
            var assetClass = CreateRackAssetClass(heightU);

            Action act = () => Helper.AssetManagement.Assets.Create(NewRackAsset("OVERFLOW", assetClass, rack, position));

            act.Should().Throw<Exception>()
                .WithMessage($"*Invalid Position {position}. Extends beyond rack boundaries (Rack has 10 units)*");
        }

        [TestMethod]
        public void Create_WithRackPositionZero_And2UAsset_ShouldFail()
        {
            var rack = CreateRack(42, Bottom);
            var assetClass = CreateRackAssetClass(2);

            Action act = () => Helper.AssetManagement.Assets.Create(NewRackAsset("ZERO", assetClass, rack, 0));

            act.Should().Throw<Exception>()
                .WithMessage("*Rack Position must be greater than 0*");
        }

        #endregion

        #region Rack Space Occupancy

        [TestMethod]
        public void Create_2UAssetAtPosition1InEmpty42URack_ShouldAttachAssetToRack()
        {
            var rack = CreateRack(42, Bottom);
            var assetClass = CreateRackAssetClass(2);

            var created = Helper.AssetManagement.Assets.Create(NewRackAsset("ASSIGN", assetClass, rack, 1));

            var reloaded = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(created.Identifier)).Single();
            using (new AssertionScope())
            {
                reloaded.Location.RackId.Identifier.Should().Be(rack.Identifier);
                reloaded.Location.RackPosition.Should().Be(1);
                reloaded.Location.Side.Should().Be(SlcAsset_Management.Enums.SideEnum.Front);
            }
        }

        [DataTestMethod]
        [DataRow(1, DisplayName = "AssignAssetToRack_PositionOccupied")]
        [DataRow(5, DisplayName = "ValidateRackSpace_PositionOccupied")]
        public void Create_2UAssetAtPositionOccupiedBy2UAsset_ShouldFail(int position)
        {
            var rack = CreateRack(42, Bottom);
            var assetClass = CreateRackAssetClass(2);
            Helper.AssetManagement.Assets.Create(NewRackAsset("EXISTING", assetClass, rack, position));

            Action act = () => Helper.AssetManagement.Assets.Create(NewRackAsset("NEW", assetClass, rack, position));

            act.Should().Throw<Exception>()
                .WithMessage($"*Rack space is already occupied by asset 'Rack Asset EXISTING' at position {position}*");
        }

        [TestMethod]
        public void Create_AtPositionHeldByDisposedAsset_ShouldSucceed()
        {
            var rack = CreateRack(42, Bottom);
            var assetClass = CreateRackAssetClass(2);
            var disposed = NewRackAsset("DISPOSED", assetClass, rack, 1);
            disposed.State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Disposed;
            new AssetDomRepository(Helper.Connection).Create(disposed);

            var created = Helper.AssetManagement.Assets.Create(NewRackAsset("OVER-DISPOSED", assetClass, rack, 1));

            created.Location.RackPosition.Should().Be(1);
        }

        [TestMethod]
        public void Create_5UAssetAtPosition8In10URack_ShouldFail()
        {
            var rack = CreateRack(10, Bottom);
            var assetClass = CreateRackAssetClass(5);

            Action act = () => Helper.AssetManagement.Assets.Create(NewRackAsset("OUT", assetClass, rack, 8));

            act.Should().Throw<Exception>()
                .WithMessage("*Invalid Position 8. Extends beyond rack boundaries (Rack has 10 units)*");
        }

        [TestMethod]
        public void Update_AssetKeepingItsOwnRackPosition_ShouldExcludeItselfFromOccupancy()
        {
            var rack = CreateRack(42, Bottom);
            var assetClass = CreateRackAssetClass(2);
            var created = Helper.AssetManagement.Assets.Create(NewRackAsset("SELF", assetClass, rack, 5));

            var update = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(created.Identifier)).Single();
            update.Description = "Updated in place";

            Action act = () => Helper.AssetManagement.Assets.CreateOrUpdate([update]);

            act.Should().NotThrow();
            var reloaded = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(created.Identifier)).Single();
            using (new AssertionScope())
            {
                reloaded.Description.Should().Be("Updated in place");
                reloaded.Location.RackPosition.Should().Be(5);
            }
        }

        [TestMethod]
        public void ValidateBatchConflicts_WithMultipleRacksAndAssetClasses_ShouldReportOnlyOverlappingAssets()
        {
            var firstRack = CreateRack(42, Bottom);
            var secondRack = CreateRack(42, Bottom);
            var twoUnitClass = CreateRackAssetClass(2);
            var oneUnitClass = CreateRackAssetClass(1);
            var missingClassAsset = NewRackAsset("MISSING", oneUnitClass, secondRack, 5);
            missingClassAsset.AssetClassId = new SdmObjectReference<AssetClass>(Guid.NewGuid().ToString());

            var assets = new List<Asset>
            {
                NewRackAsset("FIRST", twoUnitClass, firstRack, 5),
                NewRackAsset("OTHER-RACK", oneUnitClass, secondRack, 5),
                NewRackAsset("OVERLAP", oneUnitClass, firstRack, 6),
                NewRackAsset("NO-OVERLAP", oneUnitClass, secondRack, 7),
                missingClassAsset,
            };

            var core = new AssetValidationCore(Helper.CreateEntityLoader());
            var results = core.ValidateBatchConflicts(assets);

            using (new AssertionScope())
            {
                results.Should().HaveCount(assets.Count);
                results[0].GetFailReason(AssetValidationHandler.AssetValidationField.RackPosition)
                    .Should().Contain("conflicts with another asset in the validation batch");
                results[1].IsValid.Should().BeTrue();
                results[2].GetFailReason(AssetValidationHandler.AssetValidationField.RackPosition)
                    .Should().Contain("conflicts with another asset in the validation batch");
                results[3].IsValid.Should().BeTrue();
                results[4].IsValid.Should().BeTrue();
            }
        }

        [TestMethod]
        public void ValidateReservations_WithMultipleRacks_ShouldRespectOccupancyAndExcludeEachReservation()
        {
            var firstRack = CreateRack(42, Bottom);
            var secondRack = CreateRack(42, Bottom);
            var assetClass = CreateRackAssetClass(2);
            Helper.AssetManagement.Assets.Create(NewRackAsset("RESERVED-FIRST", assetClass, firstRack, 5));
            Helper.AssetManagement.Assets.Create(NewRackAsset("RESERVED-SECOND", assetClass, secondRack, 20));
            var existing = Helper.AssetManagement.Reservations.Create(NewRackReservation(firstRack, 10));

            var reservations = new List<InfraopsReservation>
            {
                existing,
                NewRackReservation(firstRack, 5),
                NewRackReservation(firstRack, 10),
                NewRackReservation(secondRack, 5),
                NewRackReservation(secondRack, 20),
            };
            var validator = new InfraopsReservationValidator(Helper.CreateEntityLoader());

            var results = validator.ValidateBulk(reservations, RepositoryAction.Create);

            using (new AssertionScope())
            {
                results.Should().HaveCount(reservations.Count);
                results[0].IsValid.Should().BeTrue();
                results[1].IsValid.Should().BeFalse();
                results[2].IsValid.Should().BeFalse();
                results[3].IsValid.Should().BeTrue();
                results[4].IsValid.Should().BeFalse();
            }
        }

        [TestMethod]
        public void BuildRackOccupants_WithMissingHeight_ShouldSkipOnlyTheInvalidOccupant()
        {
            var rack = new Rack { Identifier = Guid.NewGuid().ToString() };
            var validClass = new AssetClass { Identifier = Guid.NewGuid().ToString(), HeightU = 2 };
            var invalidClass = new AssetClass { Identifier = Guid.NewGuid().ToString() };
            var validAsset = NewRackAsset("VALID-HEIGHT", validClass, rack, 5);
            var invalidAsset = NewRackAsset("MISSING-HEIGHT", invalidClass, rack, 10);
            var classes = new Dictionary<string, AssetClass>
            {
                [validClass.Identifier] = validClass,
                [invalidClass.Identifier] = invalidClass,
            };

            var occupants = AssetValidationCore.BuildRackOccupants(new[] { invalidAsset, validAsset }, classes);

            occupants.Should().ContainSingle();
            occupants[0].Asset.Should().BeSameAs(validAsset);
            occupants[0].HeightU.Should().Be(2);
        }

        [DataTestMethod]
        [DataRow(Bottom, false)]
        [DataRow(Top, false)]
        [DataRow(Bottom, true)]
        [DataRow(Top, true)]
        public void ValidateRackOccupancy_WithNonConsumersOrMissingDeviceType_IsIgnoredByBothValidators(bool topNumbering, bool missingDeviceType)
        {
            var rack = CreateRack(42, topNumbering);
            var rackClass = CreateRackAssetClass(1);
            var nonRackDeviceType = Helper.TestData.DeviceTypes.First(d =>
                !d.TagsInfo.Tags.Contains(SlcAsset_Management.Enums.TagOption.RackUnitConsumer) &&
                !d.TagsInfo.Tags.Contains(SlcAsset_Management.Enums.TagOption.PowerProvider));
            var nonRackClass = Helper.AssetManagement.AssetClasses.Create(new AssetClass
            {
                Manufacturer = PeopleApiMock.NewManufacturer(),
                Name = $"Non-rack asset class {Guid.NewGuid():N}",
                DeviceTypeId = new SdmObjectReference<DeviceType>(nonRackDeviceType.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum.Active,
                Height = 4.45,
                Width = 10,
                Depth = 1,
                HeightU = 1,
                Weight = 1,
            });
            if (missingDeviceType)
            {
                nonRackClass.DeviceTypeId = new SdmObjectReference<DeviceType>(Guid.NewGuid().ToString());
                new AssetClassDomRepository(Helper.Connection).Update(nonRackClass);
            }

            var stored = NewRackAsset("NON-RACK-STORED", nonRackClass, rack, 5);
            stored.Identifier = Guid.NewGuid().ToString();
            new AssetDomRepository(Helper.Connection).Create(stored);

            var incomingNonRack = NewRackAsset("NON-RACK-INCOMING", nonRackClass, rack, 10);
            var assets = new List<Asset>
            {
                NewRackAsset("RACK-AT-STORED", rackClass, rack, 5),
                NewRackAsset("RACK-AT-INCOMING", rackClass, rack, 10),
                incomingNonRack,
            };
            foreach (var asset in assets)
            {
                asset.Identifier = Guid.NewGuid().ToString();
            }

            var placements = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(assets);
            var assetResults = Helper.AssetManagement.AssetValidator.ValidateBulk(assets, RepositoryAction.Create);
            var reservation = new InfraopsReservationValidator(Helper.CreateEntityLoader())
                .Validate(NewRackReservation(rack, 5), RepositoryAction.Create);

            placements[0].IsValid.Should().BeTrue(placements[0].GetCombinedFailureReasons(";"));
            placements[1].IsValid.Should().BeTrue(placements[1].GetCombinedFailureReasons(";"));
            assetResults.Should().OnlyContain(result => result.IsValid);
            reservation.IsValid.Should().BeTrue(reservation.GetCombinedFailureReasons(";"));

            var created = Helper.AssetManagement.Reservations.Create(NewRackReservation(rack, 5));
            var persisted = Helper.AssetManagement.Reservations
                .Read(InfraopsReservationExposers.Identifier.Equal(created.Identifier)).Single();
            persisted.ReservedPositions.Single().LowerBound.Should().Be(5);
        }

        [TestMethod]
        public void ValidateReservations_WithOverlappingUnsavedReservations_DoesNotCheckWithinBatch()
        {
            var rack = CreateRack(42, Bottom);
            var reservations = new List<InfraopsReservation>
            {
                NewRackReservation(rack, 5),
                NewRackReservation(rack, 5),
            };

            var results = new InfraopsReservationValidator(Helper.CreateEntityLoader())
                .ValidateBulk(reservations, RepositoryAction.Create);

            results.Should().HaveCount(2);
            results.Should().OnlyContain(result => result.IsValid);
        }

        [TestMethod]
        public void ValidateReservations_WithMissingRack_PreservesResultOrderAndFastFail()
        {
            var rack = CreateRack(42, Bottom);
            Helper.AssetManagement.Assets.Create(NewRackAsset("FAST-FAIL-OCCUPANT", CreateRackAssetClass(1), rack, 5));
            var missingRack = new Rack { Identifier = Guid.NewGuid().ToString() };
            var reservations = new List<InfraopsReservation>
            {
                NewRackReservation(rack, 5),
                NewRackReservation(missingRack, 5),
                NewRackReservation(rack, 10),
            };

            var results = new InfraopsReservationValidator(Helper.CreateEntityLoader())
                .ValidateBulk(reservations, RepositoryAction.Create);

            results.Should().HaveCount(3);
            results[0].IsValid.Should().BeTrue();
            results[1].GetFailReason(InfraopsReservationValidator.InfraopsReservationValidationField.Rack)
                .Should().Be($"Referenced Rack '{missingRack.Identifier}' does not exist.");
            results[2].IsValid.Should().BeTrue();
        }

        [TestMethod]
        public void ValidateReservations_WithSwappedStoredReservations_ChecksOtherStoredVersions()
        {
            var rack = CreateRack(42, Bottom);
            var first = Helper.AssetManagement.Reservations.Create(NewRackReservation(rack, 5));
            var second = Helper.AssetManagement.Reservations.Create(NewRackReservation(rack, 10));
            first.ReservedPositions = NewRackReservation(rack, 10).ReservedPositions;
            second.ReservedPositions = NewRackReservation(rack, 5).ReservedPositions;

            var results = new InfraopsReservationValidator(Helper.CreateEntityLoader())
                .ValidateBulk(new List<InfraopsReservation> { first, second }, RepositoryAction.Update);

            results.Should().HaveCount(2);
            results[0].GetCombinedFailureReasons(";").Should().Contain("already reserved (units 10-10)");
            results[1].GetCombinedFailureReasons(";").Should().Contain("already reserved (units 5-5)");
        }

        [TestMethod]
        public void ValidateReservations_WhenDeviceTypeReadFails_ReportsErrorForEachReservation()
        {
            var rack = CreateRack(42, Bottom);
            Helper.AssetManagement.Assets.Create(NewRackAsset("DEVICE-READ-FAILURE", CreateRackAssetClass(1), rack, 5));
            var deviceTypes = new Mock<IBulkRepository<DeviceType>>();
            deviceTypes.Setup(repository => repository.Read(It.IsAny<FilterElement<DeviceType>>()))
                .Throws(new InvalidOperationException("Device type read failed."));
            var assetManager = new Mock<IAssetManagementApiHelper>();
            assetManager.SetupGet(helper => helper.Assets).Returns(Helper.AssetManagement.Assets);
            assetManager.SetupGet(helper => helper.AssetClasses).Returns(Helper.AssetManagement.AssetClasses);
            assetManager.SetupGet(helper => helper.DeviceTypes).Returns(deviceTypes.Object);
            assetManager.SetupGet(helper => helper.Reservations).Returns(Helper.AssetManagement.Reservations);
            var validator = new InfraopsReservationValidator(new SdmEntityLoader(assetManager.Object, Helper.FacilityManagement));

            var results = validator.ValidateBulk(
                new List<InfraopsReservation> { NewRackReservation(rack, 5), NewRackReservation(rack, 10) },
                RepositoryAction.Create);

            results.Should().HaveCount(2);
            results.Should().OnlyContain(result => !result.IsValid);
            foreach (var result in results)
            {
                result.GetCombinedFailureReasons(";").Should().Contain("Device type read failed.");
            }
        }

        [TestMethod]
        public void ValidateBulkPlacements_WithMultipleRacks_ShouldMatchOccupantsAndReservationsToTheirRack()
        {
            var firstRack = CreateRack(42, Bottom);
            var secondRack = CreateRack(42, Bottom);
            var assetClass = CreateRackAssetClass(2);
            Helper.AssetManagement.Assets.Create(NewRackAsset("PLACED", assetClass, firstRack, 5));
            Helper.AssetManagement.Reservations.Create(NewRackReservation(secondRack, 10));
            var assets = new List<Asset>
            {
                NewRackAsset("CONFLICT-ASSET", assetClass, firstRack, 5),
                NewRackAsset("OTHER-RACK", assetClass, secondRack, 5),
                NewRackAsset("CONFLICT-RESERVATION", assetClass, secondRack, 10),
            };
            foreach (var asset in assets)
            {
                asset.Identifier = Guid.NewGuid().ToString();
            }

            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(assets);

            results[0].IsValid.Should().BeFalse();
            results[1].IsValid.Should().BeTrue(results[1].GetCombinedFailureReasons(";"));
            results[2].IsValid.Should().BeFalse();
        }

        [TestMethod]
        public void ValidateBusinessRules_WithDestinationRack_DoesNotRequireLoadedAssetClass()
        {
            var asset = new Asset
            {
                AssetID = "DEST-NO-LOOKUP",
                Name = "Destination without lookup",
                AssetClassId = new SdmObjectReference<AssetClass>(Guid.NewGuid().ToString()),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RackId = new SdmObjectReference<Rack>(Guid.NewGuid().ToString()),
                    RackPosition = 1,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };

            var result = new AssetValidationCore(null).ValidateWithoutDatabaseAccess(asset);

            result.IsValid.Should().BeTrue(result.GetCombinedFailureReasons(";"));
        }

        [TestMethod]
        public void ValidatePlacements_WithChangedDestinationAndUnchangedMissingAssetClass_ShouldFollowReferenceValidation()
        {
            var rack = CreateRack(42, Bottom);
            var validClass = CreateRackAssetClass(2);
            var nonRackDeviceType = Helper.TestData.DeviceTypes.First(d =>
                !d.TagsInfo.Tags.Contains(SlcAsset_Management.Enums.TagOption.RackUnitConsumer) &&
                !d.TagsInfo.Tags.Contains(SlcAsset_Management.Enums.TagOption.PowerProvider));
            var zeroHeightClass = Helper.AssetManagement.AssetClasses.Create(new AssetClass
            {
                Manufacturer = PeopleApiMock.NewManufacturer(),
                Name = $"Zero height class {Guid.NewGuid():N}",
                DeviceTypeId = new SdmObjectReference<DeviceType>(nonRackDeviceType.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum.Active,
                Height = 4.45,
                Width = 10,
                Depth = 1,
                HeightU = 0,
                Weight = 1,
            });
            var valid = NewRackAsset("DEST-VALID", validClass, rack, 1);
            var missing = NewRackAsset("DEST-MISSING", validClass, rack, 1);
            missing.AssetClassId = new SdmObjectReference<AssetClass>(Guid.NewGuid().ToString());
            var zeroHeight = NewRackAsset("DEST-ZERO", zeroHeightClass, rack, 1);
            foreach (var asset in new[] { valid, missing, zeroHeight })
            {
                asset.Identifier = Guid.NewGuid().ToString();
                asset.State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit;
                asset.DestinationLocation.RackId = asset.Location.RackId;
                asset.DestinationLocation.RackPosition = 1;
                asset.DestinationLocation.Side = asset.Location.Side;
                asset.IsNewInternal = false;
                asset.ResetChangeTracking();
                asset.DestinationLocation.RackPosition = 2;
            }

            var results = new PlacementValidator(Helper.CreateEntityLoader())
                .ValidateBulkPlacements(new List<Asset> { valid, missing, zeroHeight });

            results[0].IsValid.Should().BeTrue(results[0].GetCombinedFailureReasons(";"));
            results[1].IsValid.Should().BeTrue(results[1].GetCombinedFailureReasons(";"));
            results[2].IsValid.Should().BeTrue(results[2].GetCombinedFailureReasons(";"));

            var missingResult = Helper.AssetManagement.AssetValidator.Validate(missing, RepositoryAction.Update);
            missingResult.GetFailReason(AssetValidationHandler.AssetValidationField.AssetClass)
                .Should().Be($"Referenced Asset Class '{missing.AssetClassId.Identifier}' does not exist.");

            var fullResult = Helper.AssetManagement.AssetValidator.Validate(zeroHeight, RepositoryAction.Update);
            fullResult.IsValid.Should().BeTrue(fullResult.GetCombinedFailureReasons(";"));
        }

        [TestMethod]
        public void Validate_ChangedDestinationAndAssetClass_WithMissingClass_ReportsMissingReference()
        {
            var rack = CreateRack(42, Bottom);
            var assetClass = CreateRackAssetClass(2);
            var asset = NewRackAsset("DEST-CHANGED-CLASS", assetClass, rack, 1);
            asset.Identifier = Guid.NewGuid().ToString();
            asset.State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit;
            asset.DestinationLocation.RackId = asset.Location.RackId;
            asset.DestinationLocation.RackPosition = 1;
            asset.DestinationLocation.Side = asset.Location.Side;
            asset.IsNewInternal = false;
            asset.ResetChangeTracking();

            var missingId = Guid.NewGuid().ToString();
            asset.AssetClassId = new SdmObjectReference<AssetClass>(missingId);
            asset.DestinationLocation.RackPosition = 2;

            var result = Helper.AssetManagement.AssetValidator.Validate(asset, RepositoryAction.Update);

            result.GetFailReason(AssetValidationHandler.AssetValidationField.AssetClass)
                .Should().Be($"Referenced Asset Class '{missingId}' does not exist.");
        }

        #endregion

        #region Reservation Placement

        [DataTestMethod]
        [DataRow(Top, 2)]
        [DataRow(Bottom, 2)]
        [DataRow(Top, 4)]
        public void CreateReservation_WithAssetOutsideRequestedSlots_PersistsRequestedBounds(bool topNumbering, int assetPosition)
        {
            var rack = CreateRack(40, topNumbering);
            Helper.AssetManagement.Assets.Create(NewRackAsset("EXISTING", CreateRackAssetClass(1), rack, assetPosition));

            var created = Helper.AssetManagement.Reservations.Create(NewReservation(rack, 5, 8));

            var reloaded = Helper.AssetManagement.Reservations.Read(InfraopsReservationExposers.Identifier.Equal(created.Identifier)).Single();
            var bounds = reloaded.ReservedPositions.Single();
            bounds.LowerBound.Should().Be(5);
            bounds.UpperBound.Should().Be(8);
        }

        [DataTestMethod]
        [DataRow(Top, false)]
        [DataRow(Top, true)]
        [DataRow(Bottom, false)]
        [DataRow(Bottom, true)]
        public void CreateReservation_WithConflictAtUpperBound_ShouldFail(bool topNumbering, bool existingReservation)
        {
            var rack = CreateRack(40, topNumbering);
            if (existingReservation)
            {
                Helper.AssetManagement.Reservations.Create(NewReservation(rack, 8, 8));
            }
            else
            {
                Helper.AssetManagement.Assets.Create(NewRackAsset("EXISTING", CreateRackAssetClass(1), rack, 8));
            }

            Action act = () => Helper.AssetManagement.Reservations.Create(NewReservation(rack, 5, 8));

            act.Should().Throw<Exception>()
                .WithMessage(existingReservation ? "*already reserved (units 8-8)*" : "*occupied by asset*at position 8*");
        }

        [DataTestMethod]
        [DataRow(1, 40, true)]
        [DataRow(40, 40, true)]
        [DataRow(5, 41, false)]
        [DataRow(0, 4, false)]
        [DataRow(8, 5, false)]
        public void ValidateReservation_OnTopRack_ChecksRequestedBounds(int lower, int upper, bool expectedValid)
        {
            var rack = CreateRack(40, Top);
            var validator = Helper.AssetManagement.InfraopsReservationValidator;

            var result = validator.Validate(NewReservation(rack, lower, upper), RepositoryAction.Create);

            result.IsValid.Should().Be(expectedValid);
        }

        private static InfraopsReservation NewReservation(Rack rack, int lower, int upper)
        {
            return new InfraopsReservation
            {
                Identifier = Guid.NewGuid().ToString(),
                Description = "Rack placement test reservation",
                RackFk = { Rack = new SdmObjectReference<Rack>(rack.Identifier) },
                ReservedPositions = [new InfraopsReservationBounderies { LowerBound = lower, UpperBound = upper }],
            };
        }

        #endregion

        #region Destination Rack Placement

        [DataTestMethod]
        [DataRow(false, false)]
        [DataRow(false, true)]
        [DataRow(true, false)]
        [DataRow(true, true)]
        public void ValidateBulkPlacements_WithEmptyAssetClass_SkipsRackPlacement(bool destination, bool nullReference)
        {
            var rack = CreateRack(42, Bottom);
            var asset = new Asset
            {
                AssetClassId = nullReference ? null : new SdmObjectReference<AssetClass>(Guid.Empty.ToString()),
            };
            var location = destination ? asset.DestinationLocation : asset.Location;
            location.RackId = new SdmObjectReference<Rack>(rack.Identifier);
            location.RackPosition = 1;
            location.Side = SlcAsset_Management.Enums.SideEnum.Front;

            var result = new PlacementValidator(Helper.CreateEntityLoader())
                .ValidateBulkPlacements(new List<Asset> { asset })[0];

            result.IsValid.Should().BeTrue(result.GetCombinedFailureReasons(";"));
        }

        [TestMethod]
        public void ValidateBulkPlacements_WithNegativeHeight_ShouldRejectCurrentAndDestinationRack()
        {
            var rack = CreateRack(42, Bottom);
            var assetClass = CreateRackAssetClass(1);
            assetClass.HeightU = -1;
            new AssetClassDomRepository(Helper.Connection).Update(assetClass);
            var current = NewRackAsset("NEGATIVE-CURRENT", assetClass, rack, 1);
            var destination = new Asset
            {
                AssetID = "NEGATIVE-DEST",
                Name = "Negative destination height",
                AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = 2,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };

            var results = new PlacementValidator(Helper.CreateEntityLoader())
                .ValidateBulkPlacements(new List<Asset> { current, destination });

            results[0].GetFailReason(AssetValidationHandler.AssetValidationField.AssetClass).Should().Contain("cannot be negative");
            results[1].GetFailReason(AssetValidationHandler.AssetValidationField.AssetClass).Should().Contain("cannot be negative");
        }

        [TestMethod]
        public void ValidateBulkPlacements_DestinationRack_ShouldIgnoreAssetsAndReservations()
        {
            var rack = CreateRack(42, Bottom);
            var assetClass = CreateRackAssetClass(2);
            Helper.AssetManagement.Assets.Create(NewRackAsset("EXISTING-DEST", assetClass, rack, 5));
            Helper.AssetManagement.Reservations.Create(NewRackReservation(rack, 10));
            var assets = new[] { 5, 10 }.Select(position => new Asset
            {
                AssetID = $"DEST-OCCUPIED-{position}",
                Name = $"Destination occupied {position}",
                AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = position,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            }).ToList();

            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(assets);

            results.Should().OnlyContain(result => result.IsValid);
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void Entry_ChecksDestinationBoundsButNotOccupancyOrReservations(bool updateFirst)
        {
            var rack = CreateRack(10, Bottom);
            var assetClass = CreateRackAssetClass(1);
            Helper.AssetManagement.Assets.Create(NewRackAsset("ENTRY-OCCUPANT", assetClass, rack, 3));
            Helper.AssetManagement.Reservations.Create(NewRackReservation(rack, 6));

            foreach (var position in new[] { 3, 6, 11 })
            {
                var asset = Helper.AssetManagement.Assets.Create(new Asset
                {
                    Name = $"Entry destination {position}",
                    AssetID = $"ENTRY-{position}",
                    AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                    State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available,
                });
                asset.DestinationLocation.RackId = new SdmObjectReference<Rack>(rack.Identifier);
                asset.DestinationLocation.RackPosition = position;
                asset.DestinationLocation.Side = SlcAsset_Management.Enums.SideEnum.Front;
                Func<Asset> enter = () => updateFirst
                    ? Helper.AssetManagement.Assets.UpdateAndTransitionTo(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit)
                    : Helper.AssetManagement.Assets.TransitionTo(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);

                if (position == 11)
                {
                    Action act = () => enter();
                    act.Should().Throw<AssetTransitionValidationException>().WithMessage("*beyond rack boundaries*");
                    Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single()
                        .State.Should().Be(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);
                }
                else
                {
                    var result = enter();
                    result.DestinationLocation.RackPosition.Should().Be(position);
                }
            }
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ExitInTransit_PendingDestination_ValidatesActualRackPlacement(bool reserved)
        {
            var rack = CreateRack(10, Bottom);
            var assetClass = CreateRackAssetClass(1);
            if (reserved)
            {
                Helper.AssetManagement.Reservations.Create(NewRackReservation(rack, 3));
            }
            else
            {
                Helper.AssetManagement.Assets.Create(NewRackAsset("EXIT-OCCUPANT", assetClass, rack, 3));
            }

            var asset = Helper.AssetManagement.Assets.Create(new Asset
            {
                Name = "Exit destination",
                AssetID = "EXIT-DESTINATION",
                AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = 1,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            });
            asset.DestinationLocation.RackPosition = 3;

            Action act = () => Helper.AssetManagement.Assets.TransitionTo(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

            act.Should().Throw<AssetTransitionValidationException>();
            asset.DestinationLocation.RackPosition.Should().Be(3);
            asset.DestinationLocation.Changed.Should().BeTrue();
            var persisted = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single();
            persisted.State.Should().Be(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);
            persisted.DestinationLocation.RackPosition.Should().Be(1);
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ExitInTransit_UnchangedLocationAndDestination_RechecksRackOccupancy(bool reserved)
        {
            var rack = CreateRack(10, Bottom);
            var assetClass = CreateRackAssetClass(1);
            var asset = NewRackAsset("UNCHANGED-EXIT", assetClass, rack, 3);
            asset.State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit;
            asset.DestinationLocation.RackId = new SdmObjectReference<Rack>(rack.Identifier);
            asset.DestinationLocation.RackPosition = 3;
            asset.DestinationLocation.Side = SlcAsset_Management.Enums.SideEnum.Front;
            asset = new AssetDomRepository(Helper.Connection).Create(asset);

            if (reserved)
            {
                new InfraopsReservationDomRepository(Helper.Connection).Create(NewRackReservation(rack, 3));
            }
            else
            {
                new AssetDomRepository(Helper.Connection).Create(NewRackAsset("UNCHANGED-OCCUPANT", assetClass, rack, 3));
            }

            asset.Location.Changed.Should().BeFalse();
            asset.DestinationLocation.Changed.Should().BeFalse();

            Action act = () => Helper.AssetManagement.Assets.TransitionTo(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

            act.Should().Throw<AssetTransitionValidationException>();
            asset.Location.Changed.Should().BeFalse();
            asset.DestinationLocation.Changed.Should().BeFalse();
            var persisted = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single();
            persisted.State.Should().Be(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);
            persisted.Location.RackPosition.Should().Be(3);
            persisted.DestinationLocation.RackPosition.Should().Be(3);
        }

        [TestMethod]
        public void ExitInTransit_UnchangedRackLocation_DoesNotConflictWithItself()
        {
            var rack = CreateRack(10, Bottom);
            var assetClass = CreateRackAssetClass(1);
            var asset = NewRackAsset("UNCHANGED-SELF", assetClass, rack, 3);
            asset.State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit;
            asset.DestinationLocation.RackId = new SdmObjectReference<Rack>(rack.Identifier);
            asset.DestinationLocation.RackPosition = 3;
            asset.DestinationLocation.Side = SlcAsset_Management.Enums.SideEnum.Front;
            asset = new AssetDomRepository(Helper.Connection).Create(asset);

            var result = Helper.AssetManagement.Assets.TransitionTo(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

            result.State.Should().Be(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);
            result.Location.RackPosition.Should().Be(3);
            result.DestinationLocation.IsEmpty.Should().BeTrue();
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ExitInTransit_UnchangedRackLocation_RechecksConflictsDuringSave(bool reserved)
        {
            var rack = CreateRack(10, Bottom);
            var assetClass = CreateRackAssetClass(1);
            var asset = NewRackAsset("SAVE-TARGET", assetClass, rack, 3);
            asset.State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit;
            asset.DestinationLocation.RackId = new SdmObjectReference<Rack>(rack.Identifier);
            asset.DestinationLocation.RackPosition = 3;
            asset.DestinationLocation.Side = SlcAsset_Management.Enums.SideEnum.Front;
            asset = new AssetDomRepository(Helper.Connection).Create(asset);

            var repo = new ProxyGenerator().CreateInterfaceProxyWithTarget<IAssetRepository>(
                Helper.AssetManagement.Assets,
                new BeforeFirstUpdate(() =>
                {
                    if (reserved)
                    {
                        new InfraopsReservationDomRepository(Helper.Connection).Create(NewRackReservation(rack, 3));
                    }
                    else
                    {
                        new AssetDomRepository(Helper.Connection).Create(NewRackAsset("SAVE-OCCUPANT", assetClass, rack, 3));
                    }
                }));

            Action act = () => repo.TransitionTo(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

            var error = act.Should().Throw<Exception>().Which;
            error.ToString().Should().Contain(reserved ? "reserved" : "occupied");
        }

        [DataTestMethod]
        [DataRow(false, false)]
        [DataRow(true, false)]
        [DataRow(false, true)]
        [DataRow(true, true)]
        public void Entry_UnchangedInvalidDestination_FailsBeforeTransition(bool missingPosition, bool updateFirst)
        {
            var rack = CreateRack(10, Bottom);
            var assetClass = CreateRackAssetClass(1);
            var asset = new Asset
            {
                Name = "Entry with unchanged invalid destination",
                AssetID = "ENTRY-UNCHANGED-INVALID",
                AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = missingPosition ? (long?)null : 11,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };
            asset = new AssetDomRepository(Helper.Connection).Create(asset);
            Helper.AssetManagement.Assets.TransitionToInternal(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);
            asset = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single();
            asset.DestinationLocation.Changed.Should().BeFalse();

            Action act = () =>
            {
                if (updateFirst)
                {
                    Helper.AssetManagement.Assets.UpdateAndTransitionTo(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);
                }
                else
                {
                    Helper.AssetManagement.Assets.TransitionTo(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);
                }
            };

            act.Should().Throw<AssetTransitionValidationException>()
                .WithMessage(missingPosition ? "*Rack Position must be set*" : "*beyond rack boundaries*");
            Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single()
                .State.Should().Be(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);
        }

        [TestMethod]
        public void TransitionToInTransit_UnchangedDestination_RechecksBoundsDuringSave()
        {
            var rack = CreateRack(10, Bottom);
            var assetClass = CreateRackAssetClass(1);
            var asset = new Asset
            {
                Name = "Entry with saved destination",
                AssetID = "ENTRY-SAVED-BOUNDS",
                AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = 3,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };
            asset = new AssetDomRepository(Helper.Connection).Create(asset);
            Helper.AssetManagement.Assets.TransitionToInternal(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);
            asset = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single();
            var repo = new ProxyGenerator().CreateInterfaceProxyWithTarget<IAssetRepository>(
                Helper.AssetManagement.Assets,
                new BeforeFirstUpdate(() =>
                {
                    rack.Capacity.MaximumRackCapacity = 2;
                    Helper.FacilityManagement.Racks.Update(rack);
                }));

            Action act = () => repo.TransitionTo(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);

            var error = act.Should().Throw<InvalidOperationException>().Which;
            error.ToString().Should().Contain("beyond rack boundaries");
        }

        [TestMethod]
        public void TransitionToInTransit_ChangedSavedDestination_RestoresTrackingOnValidationFailure()
        {
            var rack = CreateRack(10, Bottom);
            var assetClass = CreateRackAssetClass(1);
            var asset = new Asset
            {
                Name = "Entry with saved destination",
                AssetID = "ENTRY-SAVED-DESTINATION",
                AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
            };
            asset.DestinationLocation.RackId = new SdmObjectReference<Rack>(rack.Identifier);
            asset.DestinationLocation.RackPosition = 11;
            asset.DestinationLocation.Side = SlcAsset_Management.Enums.SideEnum.Front;
            asset = new AssetDomRepository(Helper.Connection).Create(asset);
            Helper.AssetManagement.Assets.TransitionToInternal(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);
            asset = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single();
            var destination = asset.DestinationLocation;
            destination.Changed.Should().BeFalse();
            destination.RackPosition = 12;

            Action act = () => Helper.AssetManagement.Assets.TransitionTo(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);

            act.Should().Throw<AssetTransitionValidationException>().WithMessage("*beyond rack boundaries*");
            asset.State.Should().Be(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);
            asset.DestinationLocation.Should().BeSameAs(destination);
            destination.RackPosition.Should().Be(12);
            destination.RackPositionField.GetChanges().Should().Be((11L, 12L));
            Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single()
                .State.Should().Be(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);
        }

        [TestMethod]
        public void ValidateBulkPlacements_CurrentAndDestinationRack_ShouldBothCheckBounds()
        {
            var rack = CreateRack(10, Bottom);
            var assetClass = CreateRackAssetClass(2);
            var current = NewRackAsset("BOUNDS-CURRENT", assetClass, rack, 10);
            var destination = new Asset
            {
                AssetID = "BOUNDS-DEST",
                Name = "Destination beyond rack",
                AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = 10,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };

            var results = new PlacementValidator(Helper.CreateEntityLoader())
                .ValidateBulkPlacements(new List<Asset> { current, destination });

            results[0].FailureReasons.Should().Contain(reason => reason.ToString().Contains("Extends beyond rack boundaries"));
            results[1].GetFailReason(AssetValidationHandler.AssetValidationField.DestinationRackPosition)
                .Should().Contain("Extends beyond rack boundaries");
        }

        [TestMethod]
        public void Create_InTransitWithDestinationRackPositionOutOfRange_ShouldFail()
        {
            var rack = CreateRack(42, Bottom);
            var assetClass = CreateRackAssetClass(1);
            var asset = new Asset
            {
                AssetID = "RACK-ASSET-DEST",
                Name = "Rack Asset DEST",
                AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = 100000,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };

            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            act.Should().Throw<Exception>();
        }

        #endregion

        [TestMethod]
        public void ReadByRackIdentifier_ReturnsCurrentRackAssetsAndExcludesSpecifiedIds()
        {
            var rack = CreateRack(42, Bottom);
            var otherRack = CreateRack(42, Bottom);
            var assetClass = CreateRackAssetClass(1);
            var firstAsset = NewRackAsset("READ-FIRST", assetClass, rack, 1);
            firstAsset.Identifier = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";
            var first = Helper.AssetManagement.Assets.Create(firstAsset);
            var second = Helper.AssetManagement.Assets.Create(NewRackAsset("READ-SECOND", assetClass, rack, 2));
            Helper.AssetManagement.Assets.Create(NewRackAsset("READ-OTHER", assetClass, otherRack, 1));

            var assets = Helper.AssetManagement.Assets.ReadByRackIdentifier(rack.Identifier).ToList();
            var withoutFirst = Helper.AssetManagement.Assets.ReadByRackIdentifier(rack.Identifier, new[] { first.Identifier }).ToList();
            var withoutFirstUppercase = Helper.AssetManagement.Assets.ReadByRackIdentifier(rack.Identifier, new[] { first.Identifier.ToUpperInvariant() }).ToList();
            var missingRack = Helper.AssetManagement.Assets.ReadByRackIdentifier(Guid.NewGuid().ToString()).ToList();

            assets.Select(asset => asset.Identifier).Should().BeEquivalentTo(first.Identifier, second.Identifier);
            withoutFirst.Select(asset => asset.Identifier).Should().Equal(second.Identifier);
            withoutFirstUppercase.Select(asset => asset.Identifier).Should().Equal(second.Identifier);
            missingRack.Should().BeEmpty();
        }

        [TestMethod]
        public void ReadByRackIdentifier_ExcludesDisposedAssets()
        {
            var rack = CreateRack(42, Bottom);
            var assetClass = CreateRackAssetClass(1);
            var active = Helper.AssetManagement.Assets.Create(NewRackAsset("READ-ACTIVE", assetClass, rack, 1));
            var disposed = NewRackAsset("READ-DISPOSED", assetClass, rack, 2);
            disposed.State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Disposed;
            new AssetDomRepository(Helper.Connection).Create(disposed);

            Helper.AssetManagement.Assets.ReadByRackIdentifier(rack.Identifier)
                .Select(asset => asset.Identifier).Should().Equal(active.Identifier);
            Helper.CreateEntityLoader().GetAssetsByRackIds(new List<string> { rack.Identifier })
                .Select(asset => asset.Identifier).Should().Equal(active.Identifier);
        }

        [DataTestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("not-a-guid")]
        [DataRow("00000000-0000-0000-0000-000000000000")]
        public void ReadByRackIdentifier_WithInvalidRackIdentifier_Throws(string rackIdentifier)
        {
            Action act = () => Helper.AssetManagement.Assets.ReadByRackIdentifier(rackIdentifier);

            act.Should().Throw<ArgumentException>();
        }

        [TestMethod]
        public void ReadByRackIdentifier_WithNullLiteral_Throws()
        {
            Action act = () => Helper.AssetManagement.Assets.ReadByRackIdentifier(null);

            act.Should().Throw<ArgumentException>();
        }

        [TestMethod]
        public void ReadByRackIdentifier_WithNullRepository_Throws()
        {
            Action act = () => AssetDomRepositoryExtensions.ReadByRackIdentifier(null, Guid.NewGuid().ToString());

            act.Should().Throw<ArgumentNullException>();
        }

        [TestMethod]
        public void ReadByRackIdentifier_WithRackReference_ReturnsAssetsAndExcludesSpecifiedIds()
        {
            var rack = CreateRack(42, Bottom);
            var otherRack = CreateRack(42, Bottom);
            var assetClass = CreateRackAssetClass(1);
            var first = Helper.AssetManagement.Assets.Create(NewRackAsset("REFERENCE-FIRST", assetClass, rack, 1));
            var second = Helper.AssetManagement.Assets.Create(NewRackAsset("REFERENCE-SECOND", assetClass, rack, 2));
            Helper.AssetManagement.Assets.Create(NewRackAsset("REFERENCE-OTHER", assetClass, otherRack, 1));
            var rackReference = new SdmObjectReference<Rack>(rack.Identifier);

            var assets = Helper.AssetManagement.Assets.ReadByRackIdentifier(rackReference).ToList();
            var withoutFirst = Helper.AssetManagement.Assets.ReadByRackIdentifier(rackReference, new[] { first.Identifier.ToUpperInvariant() }).ToList();

            assets.Select(asset => asset.Identifier).Should().BeEquivalentTo(first.Identifier, second.Identifier);
            withoutFirst.Select(asset => asset.Identifier).Should().Equal(second.Identifier);
        }

        [DataTestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("not-a-guid")]
        [DataRow("00000000-0000-0000-0000-000000000000")]
        public void ReadByRackIdentifier_WithInvalidRackReference_Throws(string identifier)
        {
            var rackReference = new SdmObjectReference<Rack>(identifier);

            Action act = () => Helper.AssetManagement.Assets.ReadByRackIdentifier(rackReference);

            act.Should().Throw<ArgumentException>();
        }

        [TestMethod]
        public void ReadByRackIdentifier_WithDefaultRackReference_Throws()
        {
            var rackReference = default(SdmObjectReference<Rack>);

            Action act = () => Helper.AssetManagement.Assets.ReadByRackIdentifier(rackReference);

            act.Should().Throw<ArgumentException>();
        }

        [TestMethod]
        public void ReadByRackIdentifier_WithRackReferenceAndNullRepository_Throws()
        {
            var rackReference = new SdmObjectReference<Rack>(Guid.NewGuid().ToString());

            Action act = () => AssetDomRepositoryExtensions.ReadByRackIdentifier(null, rackReference);

            act.Should().Throw<ArgumentNullException>();
        }

        #region Helpers

        private sealed class BeforeFirstUpdate : IInterceptor
        {
            private readonly Action _beforeUpdate;
            private bool _executed;

            public BeforeFirstUpdate(Action beforeUpdate)
            {
                _beforeUpdate = beforeUpdate;
            }

            public void Intercept(Castle.DynamicProxy.IInvocation invocation)
            {
                if (!_executed && invocation.Method.Name == "Update")
                {
                    _executed = true;
                    _beforeUpdate();
                }

                invocation.Proceed();
            }
        }

        private Rack CreateRack(int capacity, bool topNumbering)
        {
            var rack = new Rack
            {
                Identifier = Guid.NewGuid().ToString(),
                RackId = $"RACK-{Guid.NewGuid():N}",
                Name = $"Placement Rack {Guid.NewGuid():N}",
                Position = topNumbering
                    ? SlcFacility_Management.Enums.RackpositionenumEnum.Top
                    : SlcFacility_Management.Enums.RackpositionenumEnum.Bottom,
            };
            rack.Capacity.MaximumRackCapacity = capacity;

            return Helper.FacilityManagement.Racks.Create(Helper.FacilityManagement.AttachRow(rack));
        }

        private AssetClass CreateRackAssetClass(int heightU)
        {
            var deviceType = Helper.TestData.RackMountableDeviceType();

            return Helper.AssetManagement.AssetClasses.Create(new AssetClass
            {
                Manufacturer = PeopleApiMock.NewManufacturer(),
                Name = $"Rack asset class {heightU}U {Guid.NewGuid()}",
                DeviceTypeId = new SdmObjectReference<DeviceType>(deviceType.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum.Active,
                Height = heightU * 4.45,
                Width = 10,
                Depth = 1,
                HeightU = heightU,
                Weight = 1,
            });
        }

        private static Asset NewRackAsset(string suffix, AssetClass assetClass, Rack rack, int position)
        {
            return new Asset
            {
                AssetID = $"RACK-ASSET-{suffix}",
                Name = $"Rack Asset {suffix}",
                AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                Location =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = position,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };
        }

        private static InfraopsReservation NewRackReservation(Rack rack, int position)
        {
            return new InfraopsReservation
            {
                Identifier = Guid.NewGuid().ToString(),
                Description = "Rack reservation",
                RackFk = { Rack = new SdmObjectReference<Rack>(rack.Identifier) },
                ReservedPositions = new List<InfraopsReservationBounderies>
                {
                    new InfraopsReservationBounderies { LowerBound = position, UpperBound = position },
                },
            };
        }

        #endregion
    }
}
