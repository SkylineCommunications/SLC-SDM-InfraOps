namespace SDM.AssetManagement.Tests.Assets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using FluentAssertions;
    using Microsoft.VisualStudio.TestTools.UnitTesting;
    using SDM.AssetManagement.Tests.Setup;
    using SharedCommonLibrary.AssetManagement.State_Management;
    using SharedMappers.DomIds;
    using Skyline.DataMiner.Net.Apps.DataMinerObjectModel;
    using Skyline.DataMiner.Net.Sections;
    using Skyline.DataMiner.Net.Messages.SLDataGateway;
    using Skyline.DataMiner.SDM;
    using Skyline.DataMiner.SDM.AssetManagement.Common.Exceptions;
    using Skyline.DataMiner.SDM.AssetManagement.Common.Validation;
    using Skyline.DataMiner.SDM.AssetManagement.Models;
    using Skyline.DataMiner.SDM.AssetManagement.Validation;
    using Skyline.DataMiner.SDM.Common.Services;
    using Skyline.DataMiner.SDM.FacilityManagement.Models;
    using Skyline.DataMiner.SDM.InfraOps.Core.ApiReferences;
    using Skyline.DataMiner.Solutions.PeopleAndOrganizations.API;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Validations;

    /// <summary>
    /// Tests that validate all Asset validation rules by intentionally violating them.
    /// Each test targets a specific validation rule to ensure proper error detection.
    /// </summary>
    [TestClass]
    public class AssetValidatorTests : BaseRepositoryTest
    {
        private Asset baseValidAsset = null!;
        private AssetClass testAssetClass = null!;

        [TestInitialize]
        public void TestInitialize()
        {
            // Setup: Create a valid asset class first
            Helper.PopulateWithDemoData(DemoDataLayer.AssetClasses);
            testAssetClass = Helper.TestData.AssetClasses.First();

            // Create a base valid asset for modification in tests
            baseValidAsset = new Asset
            {
                AssetID = "TEST-ASSET-001",
                Name = "Valid Test Asset",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Description = "Base valid asset for testing",
            };
        }

        #region Asset Class Validation Tests

        [TestMethod]
        public void Create_WithNullAssetClass_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-001",
                Name = "Asset Without Class",
                AssetClassId = null,
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Asset Class cannot be empty*");
        }

        [TestMethod]
        public void Create_WithEmptyAssetClassReference_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-002",
                Name = "Asset With Empty Class Reference",
                AssetClassId = new SdmObjectReference<AssetClass>(),
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Asset Class cannot be empty*");
        }

        [TestMethod]
        public void Create_WithNonExistingAssetClassReference_ShouldFail()
        {
            var missingId = Guid.NewGuid().ToString();
            var asset = new Asset
            {
                AssetID = "TEST-MISSING-CLASS-001",
                Name = "Asset With Missing Class",
                AssetClassId = new SdmObjectReference<AssetClass>(missingId),
            };

            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            act.Should().Throw<Exception>()
                .WithMessage($"*Referenced Asset Class '{missingId}' does not exist*");
        }

        [TestMethod]
        public void Create_WithDraftAssetClass_ShouldFail()
        {
            // Arrange
            var deviceType = Helper.TestData.NonPowerProviderDeviceType();
            var draftAssetClass = Helper.AssetManagement.AssetClasses.Create(new AssetClass
            {
                Manufacturer = SDM.AssetManagement.Tests.Setup.PeopleApiMock.NewManufacturer(),
                Name = "Draft Asset Class",
                DeviceTypeId = new SdmObjectReference<DeviceType>(deviceType.Identifier),
                Depth = 10,
                Width = 20,
                Height = 30,
                HeightU = 1,
                Weight = 5,
            });

            var asset = new Asset
            {
                AssetID = "TEST-DRAFT-CLASS-001",
                Name = "Asset With Draft Class",
                AssetClassId = new SdmObjectReference<AssetClass>(draftAssetClass.Identifier),
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Asset Class must be Active*");
        }

        [TestMethod]
        public void Create_WithActiveAssetClass_ShouldPassAssetClassStateValidation()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-ACTIVE-CLASS-001",
                Name = "Asset With Active Class",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().NotThrow();
        }

        #endregion

        #region Name Uniqueness Validation Tests

        [TestMethod]
        public void Create_WithEmptyName_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-003",
                Name = "",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Asset Name cannot be empty*");
        }

        [TestMethod]
        public void Create_WithDuplicateName_ShouldFail()
        {
            // Arrange
            var firstAsset = new Asset
            {
                AssetID = "TEST-004",
                Name = "Duplicate Name Asset",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
            };
            Helper.AssetManagement.Assets.Create(firstAsset);

            var duplicateAsset = new Asset
            {
                AssetID = "TEST-005",
                Name = "Duplicate Name Asset",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(duplicateAsset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Asset Name*already in use*");
        }

        #endregion

        #region Asset ID Uniqueness Validation Tests

        [TestMethod]
        public void Create_WithEmptyAssetID_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "",
                Name = "Asset Without ID",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Asset ID cannot be empty*");
        }

        [TestMethod]
        public void Create_WithDuplicateAssetID_ShouldFail()
        {
            // Arrange
            var firstAsset = new Asset
            {
                AssetID = "DUPLICATE-ID-001",
                Name = "First Asset",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
            };
            Helper.AssetManagement.Assets.Create(firstAsset);

            var duplicateAsset = new Asset
            {
                AssetID = "DUPLICATE-ID-001",
                Name = "Second Asset",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(duplicateAsset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Asset ID*already in use*");
        }

        #endregion

        #region Serial Number Uniqueness Validation Tests

        [TestMethod]
        public void Create_WithDuplicateSerialNumberSameClass_ShouldFail()
        {
            // Arrange
            var firstAsset = new Asset
            {
                AssetID = "TEST-SN-001",
                Name = "First Asset With Serial",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                SerialNumber = "SN-12345",
            };
            Helper.AssetManagement.Assets.Create(firstAsset);

            var duplicateAsset = new Asset
            {
                AssetID = "TEST-SN-002",
                Name = "Second Asset With Same Serial",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                SerialNumber = "SN-12345",
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(duplicateAsset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Serial Number is already in use for this Asset Class*");
        }

        #endregion

        #region MAC Address Uniqueness Validation Tests

        [TestMethod]
        public void Create_WithDuplicateMacAddress_ShouldFail()
        {
            // Arrange
            Helper.AssetManagement.Assets.Create(NewMacAsset("TEST-MAC-001", "02:00:00:00:00:01"));
            var duplicateAsset = NewMacAsset("TEST-MAC-002", "02:00:00:00:00:01");

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(duplicateAsset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*There is already an asset with the same Mac Address.*");
        }

        [TestMethod]
        public void Update_ChangingMacAddressToExistingOne_ShouldFail()
        {
            // Arrange
            Helper.AssetManagement.Assets.Create(NewMacAsset("TEST-MAC-011", "02:00:00:00:01:01"));
            var target = Helper.AssetManagement.Assets.Create(NewMacAsset("TEST-MAC-012", "02:00:00:00:01:02"));
            var update = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(target.Identifier)).Single();
            update.MacAddress = "02:00:00:00:01:01";

            // Act
            Action act = () => Helper.AssetManagement.Assets.CreateOrUpdate(new List<Asset> { update });

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*There is already an asset with the same Mac Address.*");
        }

        [TestMethod]
        public void Update_KeepingOwnMacAddress_ShouldSucceed()
        {
            // Arrange
            var created = Helper.AssetManagement.Assets.Create(NewMacAsset("TEST-MAC-021", "02:00:00:00:02:01"));
            var update = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(created.Identifier)).Single();
            update.MacAddress = "02:00:00:00:02:01";
            update.Name = "Renamed MAC Asset";

            // Act
            Action act = () => Helper.AssetManagement.Assets.CreateOrUpdate(new List<Asset> { update });

            // Assert
            act.Should().NotThrow();
        }

        [TestMethod]
        public void Create_WithDifferentMacAddresses_ShouldSucceed()
        {
            // Arrange
            Helper.AssetManagement.Assets.Create(NewMacAsset("TEST-MAC-031", "02:00:00:00:03:01"));

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(NewMacAsset("TEST-MAC-032", "02:00:00:00:03:02"));

            // Assert
            act.Should().NotThrow();
        }

        [TestMethod]
        public void CreateOrUpdate_WithDuplicateMacAddressesInBatch_ShouldFail()
        {
            // Arrange
            var assets = new List<Asset>
            {
                NewMacAsset("BATCH-MAC-001", "02:00:00:00:04:01"),
                NewMacAsset("BATCH-MAC-002", "02:00:00:00:04:01"),
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.CreateOrUpdate(assets);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Mac Address*duplicated within the validation batch*");
        }

        private Asset NewMacAsset(string assetId, string macAddress)
        {
            return new Asset
            {
                AssetID = assetId,
                Name = $"Asset {assetId}",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                MacAddress = macAddress,
            };
        }

        #endregion

        #region Location Validation Tests - Single Location Type

        [TestMethod]
        public void Create_WithMultipleLocationTypes_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.Racks);
            var rack = Helper.TestData.Racks.First();

            var asset = new Asset
            {
                AssetID = "TEST-LOC-001",
                Name = "Asset With Multiple Locations",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Location =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = 10,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                    DeskId = new SdmObjectReference<Desk>(Convert.ToString(Guid.NewGuid())), // Multiple location types
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*multiple Locations attached*");
        }

        #endregion

        #region Parent Asset Holder Validation Tests

        [TestMethod]
        public void Create_WithHolderNumberButNoParentAsset_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-HOLDER-001",
                Name = "Asset With Holder But No Parent",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Location =
                {
                    HolderNumber = 5,
                    // ParentAsset not set
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Holder Number cannot be set when there is no Parent Asset*");
        }

        [TestMethod]
        public void Create_WithNegativeHolderNumber_ShouldFail()
        {
            // Arrange
            var parentAsset = Helper.AssetManagement.Assets.Create(baseValidAsset);

            var childAsset = new Asset
            {
                AssetID = "TEST-HOLDER-003",
                Name = "Asset With Negative Holder",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Location =
                {
                    ParentAsset = new SdmObjectReference<Asset>(parentAsset.Identifier),
                    HolderNumber = -5,
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(childAsset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Holder Number cannot be negative*");
        }

        #endregion

        #region Rack Position Validation Tests

        [TestMethod]
        public void Create_WithRackPositionButNoRack_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-RACK-001",
                Name = "Asset With Position But No Rack",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Location =
                {
                    RackPosition = 10,
                    // RackId not set
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Rack Position cannot be set when there is no Rack*");
        }

        [TestMethod]
        public void Create_WithRackSideButNoRack_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-RACK-002",
                Name = "Asset With Side But No Rack",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Location =
                {
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                    // RackId not set
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Rack Side cannot be set when there is no Rack*");
        }

        [TestMethod]
        public void Create_WithRackButNoPosition_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.Racks);
            var rack = Helper.TestData.Racks.First();

            var asset = new Asset
            {
                AssetID = "TEST-RACK-003",
                Name = "Asset With Rack But No Position",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Location =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    // RackPosition not set
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Rack Position must be set when Rack is provided*");
        }

        [TestMethod]
        public void Create_WithRackButNoSide_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.Racks);
            var rack = Helper.TestData.Racks.First();

            var asset = new Asset
            {
                AssetID = "TEST-RACK-004",
                Name = "Asset With Rack But No Side",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Location =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = 10,
                    // Side not set
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Rack Side must be set when Rack is provided*");
        }

        [TestMethod]
        public void Create_WithZeroRackPosition_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.Racks);
            var rack = Helper.TestData.Racks.First();

            var asset = new Asset
            {
                AssetID = "TEST-RACK-005",
                Name = "Asset With Zero Position",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Location =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = 0,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Rack Position must be greater than 0*");
        }

        [TestMethod]
        public void Create_WithNegativeRackPosition_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.Racks);
            var rack = Helper.TestData.Racks.First();

            var asset = new Asset
            {
                AssetID = "TEST-RACK-006",
                Name = "Asset With Negative Position",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Location =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = -5,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Rack Position must be greater than 0*");
        }

        #endregion

        #region Destination Location Validation Tests

        [TestMethod]
        public void Create_WithDestinationLocationButNotInTransit_ShouldWarn()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-DEST-001",
                Name = "Asset With Destination But Not In Transit",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available,
                DestinationLocation =
                {
                    RoomId = new SdmObjectReference<Room>(Guid.NewGuid().ToString()),
                },
            };

            // Act
            var created = Helper.AssetManagement.Assets.Create(asset);

            // Assert - Destination location should be discarded
            created.DestinationLocation.IsEmpty.Should().BeTrue();
        }

        [TestMethod]
        public void Create_InTransitWithoutDestinationLocation_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-DEST-002",
                Name = "In Transit Asset Without Destination",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                // DestinationLocation not set
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Destination Location is mandatory when Asset is in 'In Transit' state*");
        }

        [TestMethod]
        public void Validate_InTransitAfterClearingDestination_ShouldFail()
        {
            var asset = ExistingInTransitAssetWithDestination();
            asset.DestinationLocation.RoomId = null;

            asset.DestinationLocation.IsEmpty.Should().BeTrue();
            asset.DestinationLocation.RoomIdField.Changed.Should().BeTrue();
            asset.StateField.Changed.Should().BeFalse();

            var result = new AssetValidationCore(null).ValidateWithoutDatabaseAccess(asset);

            result.GetFailReason(AssetValidationHandler.AssetValidationField.DestinationLocation)
                .Should().Contain("Destination Location is mandatory");
        }

        [TestMethod]
        public void Validate_LeavingInTransitAndClearingDestination_ShouldPass()
        {
            var asset = ExistingInTransitAssetWithDestination();
            asset.DestinationLocation.RoomId = null;
            asset.State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available;

            var result = new AssetValidationCore(null).ValidateWithoutDatabaseAccess(asset);

            result.IsValid.Should().BeTrue(result.GetCombinedFailureReasons(";"));
        }

        [TestMethod]
        public void Validate_InTransitWithUnchangedDestination_ShouldPass()
        {
            var asset = ExistingInTransitAssetWithDestination();
            asset.Description = "Updated description";

            var result = new AssetValidationCore(null).ValidateWithoutDatabaseAccess(asset);

            result.IsValid.Should().BeTrue(result.GetCombinedFailureReasons(";"));
        }

        [TestMethod]
        public void Validate_InTransitAfterChangingDestination_ShouldPass()
        {
            var asset = ExistingInTransitAssetWithDestination();
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(Guid.NewGuid().ToString());

            var result = new AssetValidationCore(null).ValidateWithoutDatabaseAccess(asset);

            result.IsValid.Should().BeTrue(result.GetCombinedFailureReasons(";"));
        }

        [TestMethod]
        public void Validate_ChangedDestinationRackWithUnchangedEmptyAssetClass_ShouldCheckRackPosition()
        {
            var asset = ExistingInTransitAssetWithDestination();
            asset.AssetClassId = new SdmObjectReference<AssetClass>();
            asset.ResetChangeTracking();
            asset.DestinationLocation.RoomId = null;
            asset.DestinationLocation.RackId = new SdmObjectReference<Rack>(Guid.NewGuid().ToString());

            var result = new AssetValidationCore(null).ValidateWithoutDatabaseAccess(asset);

            result.GetFailReason(AssetValidationHandler.AssetValidationField.DestinationRackPosition)
                .Should().Contain("Rack Position must be set");
        }

        [TestMethod]
        public void Validate_ChangedDestinationParentWithUnchangedEmptyAssetClass_ShouldCheckHolder()
        {
            var asset = ExistingInTransitAssetWithDestination();
            asset.AssetClassId = new SdmObjectReference<AssetClass>();
            asset.ResetChangeTracking();
            asset.DestinationLocation.RoomId = null;
            asset.DestinationLocation.ParentAsset = new SdmObjectReference<Asset>(Guid.NewGuid().ToString());

            var result = new AssetValidationCore(null).ValidateWithoutDatabaseAccess(asset);

            result.GetFailReason(AssetValidationHandler.AssetValidationField.DestinationHolderNumber)
                .Should().Contain("Holder Number must be set");
        }

        [TestMethod]
        public void Update_InTransitAfterClearingPersistedDestination_ShouldFail()
        {
            var asset = CreatePersistedInTransitAssetWithDestination();
            asset.DestinationLocation.RoomId = null;

            Action update = () => Helper.AssetManagement.Assets.Update(asset);

            update.Should().Throw<Exception>()
                .WithMessage("*Destination Location is mandatory when Asset is in 'In Transit' state*");
            var reloaded = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single();
            reloaded.DestinationLocation.RoomId.Identifier.Should().NotBeNullOrEmpty();
        }

        [TestMethod]
        public void TransitionAndUpdate_LeavingInTransitWithoutPendingEdits_ShouldMoveDestinationIntoLocation()
        {
            var asset = CreatePersistedInTransitAssetWithDestination();
            var destinationRoomId = asset.DestinationLocation.RoomId.Identifier;

            var updated = Helper.AssetManagement.Assets.TransitionAndUpdate(
                asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

            var reloaded = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(updated.Identifier)).Single();
            reloaded.State.Should().Be(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);
            reloaded.Location.RoomId.Identifier.Should().Be(destinationRoomId);
            reloaded.DestinationLocation.IsEmpty.Should().BeTrue();
        }

        [TestMethod]
        public void TransitionAndUpdate_LeavingInTransitAfterClearingPersistedDestination_ShouldFailAndKeepPersistedState()
        {
            var asset = CreatePersistedInTransitAssetWithDestination();
            var destinationRoomId = asset.DestinationLocation.RoomId.Identifier;
            asset.DestinationLocation.RoomId = null;

            Action act = () => Helper.AssetManagement.Assets.TransitionAndUpdate(
                asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

            act.Should().Throw<AssetTransitionValidationException>().WithMessage("*Destination Location is required to leave*");
            var reloaded = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single();
            reloaded.State.Should().Be(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);
            reloaded.Location.IsEmpty.Should().BeTrue();
            reloaded.DestinationLocation.RoomId.Identifier.Should().Be(destinationRoomId);
        }

        private Asset ExistingInTransitAssetWithDestination()
        {
            var asset = new Asset
            {
                AssetID = "TEST-DEST-UPDATE",
                Name = "Destination update",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RoomId = new SdmObjectReference<Room>(Guid.NewGuid().ToString()),
                },
            };
            asset.IsNewInternal = false;
            asset.ResetChangeTracking();
            return asset;
        }

        private Asset CreatePersistedInTransitAssetWithDestination()
        {
            var room = Helper.FacilityManagement.Rooms.Create(Helper.FacilityManagement.AttachFloor(new Room
            {
                Identifier = Guid.NewGuid().ToString(),
                RoomId = $"DEST-ROOM-{Guid.NewGuid():N}",
                Name = "Destination room",
            }));
            var asset = ExistingInTransitAssetWithDestination();
            asset.IsNewInternal = true;
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(room.Identifier);
            var created = Helper.AssetManagement.Assets.Create(asset);
            return Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(created.Identifier)).Single();
        }

        [TestMethod]
        public void Create_WithMultipleDestinationLocationTypes_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.Racks);
            var rack = Helper.TestData.Racks.First();

            var asset = new Asset
            {
                AssetID = "TEST-DEST-003",
                Name = "Asset With Multiple Destination Locations",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = 10,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                    DeskId = new SdmObjectReference<Desk>(Convert.ToString(Guid.NewGuid())), // Multiple destination types
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*multiple Destination Locations attached*");
        }

        #endregion

        #region Destination Parent Asset Holder Validation Tests

        [TestMethod]
        public void Create_WithDestinationHolderButNoParentAsset_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-DEST-HOLDER-001",
                Name = "In Transit With Holder But No Parent",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    ParentAsset = new SdmObjectReference<Asset>(Guid.NewGuid().ToString()),
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Holder Number must be set when Parent Asset is provided*");
        }

        [TestMethod]
        public void Create_WithNegativeDestinationHolderNumber_ShouldFail()
        {
            // Arrange
            var parentAsset = Helper.AssetManagement.Assets.Create(baseValidAsset);

            var asset = new Asset
            {
                AssetID = "TEST-DEST-HOLDER-003",
                Name = "In Transit With Negative Holder",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    ParentAsset = new SdmObjectReference<Asset>(parentAsset.Identifier),
                    HolderNumber = -3,
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Holder Number cannot be negative*");
        }

        #endregion

        #region Destination Rack Position Validation Tests

        [TestMethod]
        public void Create_WithDestinationRackPositionButNoRack_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-DEST-RACK-001",
                Name = "In Transit With Position But No Rack",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RackId = new SdmObjectReference<Rack>(Guid.NewGuid().ToString())
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Rack Position must be set when Rack is provided*");
        }

        [TestMethod]
        public void Create_WithDestinationRackButNoPosition_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.Racks);
            var rack = Helper.TestData.Racks.First();

            var asset = new Asset
            {
                AssetID = "TEST-DEST-RACK-002",
                Name = "In Transit With Rack But No Position",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    // RackPosition not set
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Rack Position must be set when Rack is provided*");
        }

        [TestMethod]
        public void Create_WithDestinationRackButNoSide_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.Racks);
            var rack = Helper.TestData.Racks.First();

            var asset = new Asset
            {
                AssetID = "TEST-DEST-RACK-003",
                Name = "In Transit With Rack But No Side",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = 10,
                    // Side not set
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Rack Side must be set when Rack is provided*");
        }

        [TestMethod]
        public void Create_WithZeroDestinationRackPosition_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.Racks);
            var rack = Helper.TestData.Racks.First();

            var asset = new Asset
            {
                AssetID = "TEST-DEST-RACK-004",
                Name = "In Transit With Zero Position",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = 0,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Rack Position must be greater than 0*");
        }

        #endregion

        #region Lifecycle Validation Tests

        [TestMethod]
        public void Create_WithInstallationUserButNoDate_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-LIFECYCLE-001",
                Name = "Asset With Installation User But No Date",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                InstallationUserId = new PnoObjectReference<Person>(Guid.NewGuid()),
                // InstallationDate not set
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Installation Date must be set when Installation User is provided*");
        }

        [TestMethod]
        public void Create_WithInstallationDateButNoUser_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-LIFECYCLE-002",
                Name = "Asset With Installation Date But No User",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                InstallationDate = DateTime.UtcNow,
                // InstallationUserId not set
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Installation User must be set when Installation Date is provided*");
        }

        [TestMethod]
        public void Create_WithModificationUserButNoDate_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-LIFECYCLE-003",
                Name = "Asset With Modification User But No Date",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                ModificationUserId = new PnoObjectReference<Person>(Guid.NewGuid()),
                // ModificationDate not set
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Modification Date must be set when Modification User is provided*");
        }

        [TestMethod]
        public void Create_WithModificationDateButNoUser_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-LIFECYCLE-004",
                Name = "Asset With Modification Date But No User",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                ModificationDate = DateTime.UtcNow,
                // ModificationUserId not set
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Modification User must be set when Modification Date is provided*");
        }

        [TestMethod]
        public void Validate_WithInstallationChangeInInstalledState_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-LIFECYCLE-005",
                Name = "Installed Asset",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Installed,
                InstallationUserId = new PnoObjectReference<Person>(Guid.NewGuid()),
                InstallationDate = DateTime.UtcNow.AddDays(-1),
            };
            asset.IsNewInternal = false;
            asset.ResetChangeTracking();
            asset.InstallationDate = DateTime.UtcNow;

            // Act
            var result = Helper.AssetManagement.AssetValidator.Validate(asset, RepositoryAction.Update);

            // Assert
            result.IsValid.Should().BeFalse();
            result.FailureReasons.Should().Contain(reason => reason.ToString().Contains("Cannot change Installation information in current State 'Installed'."));
        }

        [TestMethod]
        public void Validate_WithInstallationChangeInAvailableState_ShouldPassStateLockValidation()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-LIFECYCLE-006",
                Name = "Available Asset",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available,
                InstallationUserId = new PnoObjectReference<Person>(Guid.NewGuid()),
                InstallationDate = DateTime.UtcNow.AddDays(-1),
            };
            asset.IsNewInternal = false;
            asset.ResetChangeTracking();
            asset.InstallationDate = DateTime.UtcNow;

            // Act
            var result = Helper.AssetManagement.AssetValidator.Validate(asset, RepositoryAction.Update);

            // Assert
            result.IsValid.Should().BeTrue();
        }

        [TestMethod]
        public void IsReadyForInstall_WithMissingInstallationInfo_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.BuildPlanReady,
            };

            // Act
            var isValid = AssetValidationHandler.IsReadyForInstall(asset, out var result);
            Action transition = () => Helper.AssetManagement.Assets.TransitionTo(
                asset,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Installed);

            // Assert
            isValid.Should().BeFalse();
            result.IsValid.Should().BeFalse();
            transition.Should().Throw<AssetTransitionValidationException>()
                .Which.ValidationResult.FailureReasons.Values.Should()
                .Contain("Please assign an installation user and date to the asset before installing.");
        }

        [TestMethod]
        public void IsReadyForInstall_WithInstallationInfo_ShouldPass()
        {
            // Arrange
            var asset = new Asset
            {
                InstallationUserId = new PnoObjectReference<Person>(Guid.NewGuid()),
                InstallationDate = DateTime.UtcNow,
            };

            // Act
            var isValid = AssetValidationHandler.IsReadyForInstall(asset, out var result);

            // Assert
            isValid.Should().BeTrue();
            result.IsValid.Should().BeTrue();
        }

        [TestMethod]
        public void TransitionTo_WithInvalidStateTransition_ShouldFail()
        {
            var asset = new Asset
            {
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Disposed,
            };

            Action act = () => Helper.AssetManagement.Assets.TransitionTo(
                asset,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

            act.Should().Throw<InvalidOperationException>()
                .WithMessage("*State transition from Disposed to Available is not allowed*");
        }

        [TestMethod]
        public void TransitionTo_WithSameState_ShouldBeNoOp()
        {
            var asset = new Asset
            {
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available,
            };

            var result = Helper.AssetManagement.Assets.TransitionTo(
                asset,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

            result.Should().BeSameAs(asset);
        }

        [TestMethod]
        public void ValidatePath_WithValidSingleHop_ShouldPass()
        {
            var asset = new Asset
            {
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available,
            };
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(Guid.NewGuid().ToString());

            var result = AssetTransitionValidator.ValidatePath(
                asset,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);

            result.IsValid.Should().BeTrue();
        }

        [TestMethod]
        public void ValidatePath_WithValidMultiHop_ShouldPass()
        {
            var asset = new Asset
            {
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available,
            };

            var result = AssetTransitionValidator.ValidatePath(
                asset,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.BuildPlanReady);

            result.IsValid.Should().BeTrue();
        }

        [TestMethod]
        public void ValidatePath_WithUnreachableTarget_ShouldFail()
        {
            var asset = new Asset
            {
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Disposed,
            };

            var result = AssetTransitionValidator.ValidatePath(
                asset,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

            result.IsValid.Should().BeFalse();
        }

        [TestMethod]
        public void ValidatePath_WithSameState_ShouldPass()
        {
            var asset = new Asset
            {
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available,
            };

            var result = AssetTransitionValidator.ValidatePath(
                asset,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

            result.IsValid.Should().BeTrue();
        }

        [TestMethod]
        public void ValidateTransition_InvalidPath_ShouldReturnInvalid()
        {
            var asset = new Asset
            {
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Disposed,
            };

            var result = Helper.AssetManagement.AssetValidator.ValidateTransition(
                asset,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

            result.IsValid.Should().BeFalse();
            result.GetCombinedFailureReasons(Environment.NewLine).Should().Contain("is not allowed");
        }

        [TestMethod]
        public void ValidateTransition_ValidPath_ShouldReturnValid()
        {
            var asset = new Asset
            {
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available,
            };

            var result = Helper.AssetManagement.AssetValidator.ValidateTransition(
                asset,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.BuildPlanReady);

            result.IsValid.Should().BeTrue();
        }

        [TestMethod]
        public void ValidateTransition_AllStatePairs_ShouldMatchPathValidator()
        {
            var states = Enum.GetValues(typeof(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum))
                .Cast<SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum>();

            foreach (var from in states)
            {
                foreach (var to in states)
                {
                    var asset = new Asset
                    {
                        Identifier = Guid.NewGuid().ToString(),
                        State = from,
                    };

                    var pathResult = AssetTransitionValidator.ValidatePath(asset, to);
                    var expected = from == to || (StateMachine.IsTransitionAllowed(from, to) && pathResult.IsValid);

                    Helper.AssetManagement.AssetValidator.ValidateTransition(asset, to).IsValid
                        .Should().Be(expected, $"path validation for {from} -> {to}");
                }
            }
        }

        [DataTestMethod]
        [DataRow(null, "parent Asset identifier")]
        [DataRow(" ", "parent Asset identifier")]
        [DataRow("4edeab76-ff02-4c54-baed-f26ef4b1f377", "Asset repository is unavailable")]
        public void ValidateTransition_MissingChildQueryContext_ShouldExplainWhy(string identifier, string reason)
        {
            var assetValidator = new AssetValidator(new SdmEntityLoader());
            var assetResult = assetValidator.ValidateTransition(
                new Asset
                {
                    Identifier = identifier,
                    State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.NotAvailable,
                },
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Disposed);
            assetResult.IsValid.Should().BeFalse();
            assetResult.GetCombinedFailureReasons(Environment.NewLine).Should().Contain(reason);
        }

        [TestMethod]
        public void HasChildAssets_ShouldDistinguishMissingContextFromNoMatches()
        {
            var loader = new SdmEntityLoader();
            var identifier = Guid.NewGuid().ToString();
            Action missingIdentifier = () => loader.HasChildAssets(null!);
            Action missingRepository = () => loader.HasChildAssets(identifier);

            missingIdentifier.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("parentAssetIdentifier");
            missingRepository.Should().Throw<InvalidOperationException>().WithMessage("*Asset repository is unavailable*");
            Helper.CreateEntityLoader().HasChildAssets(identifier).Should().BeFalse();
        }

        [TestMethod]
        public void GetTransitionDestinationStates_NotAvailableToInService_ShouldReturnOrderedEnteredStates()
        {
            var enteredStates = StateMachine.GetTransitionDestinationStates(
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.NotAvailable,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InService);

            enteredStates.Should().Equal(
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InPlanning,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.BuildPlanReady,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Installed,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InService);
        }

        [TestMethod]
        public void TransitionTo_WithInvalidIntermediateStateRequirement_ShouldNotTransition()
        {
            var asset = new Asset
            {
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available,
            };

            Action transition = () => Helper.AssetManagement.Assets.TransitionTo(
                asset,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InService);

            transition.Should().Throw<AssetTransitionValidationException>();
            asset.State.Should().Be(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);
        }

        #endregion

        #region Ownership Validation Tests

        [TestMethod]
        public void Create_WithOwnerContactPersonButNoRole_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-OWNERSHIP-001",
                Name = "Asset With Owner Person But No Role",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Ownership =
                {
                    ContactPerson = new PnoObjectReference<Person>(Guid.NewGuid()),
                    // ContactPersonRole not set
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Owner Contact Person Role must be set when Contact Person is provided*");
        }

        [TestMethod]
        public void Create_WithOwnerRoleButNoPerson_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-OWNERSHIP-002",
                Name = "Asset With Owner Role But No Person",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Ownership =
                {
                    ContactPersonRole = new PnoObjectReference<Role>(Guid.NewGuid()),
                    // ContactPerson not set
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Owner Contact Person must be set when Contact Person Role is provided*");
        }

        #endregion

        #region Custody Validation Tests

        [TestMethod]
        public void Create_WithCustodyContactPersonButNoRole_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-CUSTODY-001",
                Name = "Asset With Custody Person But No Role",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Custody =
                {
                    ContactPerson = new PnoObjectReference<Person>(Guid.NewGuid()),
                    // ContactPersonRole not set
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Custody Contact Person Role must be set when Contact Person is provided*");
        }

        [TestMethod]
        public void Create_WithCustodyRoleButNoPerson_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-CUSTODY-002",
                Name = "Asset With Custody Role But No Person",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Custody =
                {
                    ContactPersonRole = new PnoObjectReference<Role>(Guid.NewGuid()),
                    // ContactPerson not set
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Custody Contact Person must be set when Contact Person Role is provided*");
        }

        #endregion

        #region Holder Collection Validation Tests

        [TestMethod]
        public void Create_WithHolderWithNegativeSlotNumber_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-HOLDER-COL-002",
                Name = "Asset With Negative Holder Slot",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Holders = new List<AssetHolder>
                {
                    new AssetHolder
                    {
                        SlotNumber = -5,
                        HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Card,
                    },
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Holder Slot number cannot be negative*");
        }

        [TestMethod]
        public void Create_WithDuplicateHolders_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-HOLDER-COL-003",
                Name = "Asset With Duplicate Holders",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Holders = new List<AssetHolder>
                {
                    new AssetHolder
                    {
                        SlotNumber = 1,
                        HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Card,
                    },
                    new AssetHolder
                    {
                        SlotNumber = 1, // Duplicate slot + role
                        HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Card,
                    },
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Duplicate Holder found*");
        }

        #endregion

        #region Element Collection Validation Tests

        [TestMethod]
        public void Create_WithMultiplePrimaryElements_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-ELEMENT-001",
                Name = "Asset With Multiple Primary Elements",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                ElementLinks = new List<ElementLink>
                {
                    new ElementLink
                    {
                        ElementID = "100/1",
                        IsPrimary = true,
                    },
                    new ElementLink
                    {
                        ElementID = "100/2",
                        IsPrimary = true, // Duplicate primary
                    },
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Only one Element can be marked as Primary*");
        }

        [TestMethod]
        public void Create_WithDuplicateElementIDs_ShouldFail()
        {
            // Arrange
            var asset = new Asset
            {
                AssetID = "TEST-ELEMENT-002",
                Name = "Asset With Duplicate Element IDs",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                ElementLinks = new List<ElementLink>
                {
                    new ElementLink
                    {
                        ElementID = "100/1",
                    },
                    new ElementLink
                    {
                        ElementID = "100/1", // Duplicate
                    },
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Duplicate Element ID found*");
        }

        #endregion

        #region Bulk Validation - Batch Conflicts

        [TestMethod]
        public void CreateOrUpdate_WithDuplicateNamesInBatch_ShouldFail()
        {
            // Arrange
            var assets = new List<Asset>
            {
                new Asset
                {
                    AssetID = "BATCH-001",
                    Name = "Duplicate Name In Batch",
                    AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                },
                new Asset
                {
                    AssetID = "BATCH-002",
                    Name = "Duplicate Name In Batch", // Duplicate in batch
                    AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.CreateOrUpdate(assets);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*duplicated within the validation batch*");
        }

        [TestMethod]
        public void CreateOrUpdate_WithDuplicateAssetIDsInBatch_ShouldFail()
        {
            // Arrange
            var assets = new List<Asset>
            {
                new Asset
                {
                    AssetID = "DUPLICATE-BATCH-ID",
                    Name = "First Asset",
                    AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                },
                new Asset
                {
                    AssetID = "DUPLICATE-BATCH-ID", // Duplicate in batch
                    Name = "Second Asset",
                    AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.CreateOrUpdate(assets);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Asset ID*duplicated within the validation batch*");
        }

        [TestMethod]
        public void CreateOrUpdate_WithDuplicateSerialNumbersInBatch_ShouldFail()
        {
            // Arrange
            var assets = new List<Asset>
            {
                new Asset
                {
                    AssetID = "BATCH-SN-001",
                    Name = "First Asset With Serial",
                    AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                    SerialNumber = "DUPLICATE-SERIAL-BATCH",
                },
                new Asset
                {
                    AssetID = "BATCH-SN-002",
                    Name = "Second Asset With Serial",
                    AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                    SerialNumber = "DUPLICATE-SERIAL-BATCH", // Duplicate in batch
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.CreateOrUpdate(assets);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Serial Number*duplicated within the validation batch*");
        }

        #endregion

        #region Rack Space Availability Tests

        [TestMethod]
        public void Create_WithRackPositionExceedingCapacity_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.Racks);
            var rack = Helper.TestData.Racks.First();
            var maxCapacity = rack.Capacity.MaximumRackCapacity;

            var asset = new Asset
            {
                AssetID = "TEST-RACK-CAPACITY-001",
                Name = "Asset Exceeding Rack Capacity",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Location =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = (long)maxCapacity + 10, // Exceeds capacity
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage($"*Invalid Position*. Extends beyond rack boundaries (Rack has {maxCapacity} units)*");
        }

        [TestMethod]
        public void Create_WithRackPositionConflictingWithExistingAsset_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.Assets);
            
            // Find an existing asset that's in a rack
            var existingAsset = Helper.TestData.Assets
                .FirstOrDefault(a => a.Location.RackId != null && a.Location.RackPosition > 0);
            
            if (existingAsset == null)
            {
                Assert.Inconclusive("No test data available with rack placement.");
                return;
            }

            // Try to create a new asset at the same position
            var conflictingAsset = new Asset
            {
                AssetID = "TEST-RACK-CONFLICT-001",
                Name = "Conflicting Rack Position Asset",
                AssetClassId = existingAsset.AssetClassId,
                Location =
                {
                    RackId = existingAsset.Location.RackId,
                    RackPosition = existingAsset.Location.RackPosition, // Same position
                    Side = existingAsset.Location.Side,
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(conflictingAsset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*occupied*");
        }

        [TestMethod]
       public void Create_WithRackPositionCausingOverlapWithExistingAsset_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.Racks);
            var rack = Helper.TestData.Racks.First();

            // Create first asset at position 10 with height 3U (occupies 10-12)
            var assetClass = Helper.TestData.AssetClasses
                .FirstOrDefault(ac => ac.HeightU > 1);
            
            if (assetClass == null)
            {
                Assert.Inconclusive("No asset class with height > 1U found.");
                return;
            }

            var firstAsset = new Asset
            {
                AssetID = "TEST-OVERLAP-FIRST",
                Name = "First Asset Occupying Space",
                AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                Location =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = 10,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };
            Helper.AssetManagement.Assets.Create(firstAsset);

            // Try to create second asset at position 11 (overlaps with first asset)
            var overlappingAsset = new Asset
            {
                AssetID = "TEST-OVERLAP-SECOND",
                Name = "Overlapping Asset",
                AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                Location =
                {
                    RackId = new SdmObjectReference<Rack>(rack.Identifier),
                    RackPosition = 11, // Overlaps with first asset (10-12)
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(overlappingAsset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*occupied*");
        }

        [TestMethod]
        public void Create_WithAssetHeightExceedingRackCapacity_BottomToTop_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.AssetClasses);
            var bottomRack = Helper.TestData.Racks.FirstOrDefault(r => r.Position == SlcFacility_Management.Enums.RackpositionenumEnum.Bottom);

            if(bottomRack == null)
            {
                Assert.Inconclusive("No bottom-to-top rack found in test data.");
            }

            var maxCapacity = bottomRack.Capacity.MaximumRackCapacity;

            // Find asset class with significant height
            var tallAssetClass = Helper.TestData.AssetClasses
                .FirstOrDefault(ac => ac.HeightU > 1);
            
            if (tallAssetClass == null)
            {
                Assert.Inconclusive("No asset class with height > 1U and RackUnitConsumer tag found.");
                return;
            }

            var assetHeight = (long)tallAssetClass.HeightU!.Value;
            var overflowPosition = (long)maxCapacity - assetHeight + 2;

            // Try to place asset where position + height exceeds capacity
            var asset = new Asset
            {
                AssetID = "TEST-RACK-OVERFLOW-001",
                Name = "Asset Causing Rack Overflow",
                AssetClassId = new SdmObjectReference<AssetClass>(tallAssetClass.Identifier),
                Location =
                {
                    RackId = new SdmObjectReference<Rack>(bottomRack.Identifier),
                    RackPosition = overflowPosition, // Calculated to exceed capacity
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Invalid Position*. Extends beyond rack boundaries*");
        }

        [TestMethod]
        public void Create_WithAssetHeightExceedingRackCapacity_TopToBottom_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.AssetClasses);

            // Create a top-to-bottom rack
            var topRack = Helper.TestData.Racks.FirstOrDefault(r => r.Position == SlcFacility_Management.Enums.RackpositionenumEnum.Top);

            if (topRack == null)
            {
                Assert.Inconclusive("No top-to-bottom rack found in test data.");
            }

            var tallAssetClass = Helper.TestData.AssetClasses
                .FirstOrDefault(ac => ac.HeightU > 1);

            if (tallAssetClass == null)
            {
                Assert.Inconclusive("No asset class with height > 1U found.");
                return;
            }

            var assetHeight = (long)tallAssetClass.HeightU!.Value;
            var overflowPosition = assetHeight - 1; // Will cause negative startPos

            var asset = new Asset
            {
                AssetID = "TEST-TOP-RACK-OVERFLOW-001",
                Name = "Asset Causing Top Rack Overflow",
                AssetClassId = new SdmObjectReference<AssetClass>(tallAssetClass.Identifier),
                Location =
                {
                    RackId = new SdmObjectReference<Rack>(topRack.Identifier),
                    RackPosition = overflowPosition,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Invalid Position*. Extends beyond rack boundaries*");
        }

        [TestMethod]
        public void CreateOrUpdate_WithOverlappingRackPositionsInBatch_ShouldFail()
        {
            // Arrange
            Helper.PopulateWithDemoData(DemoDataLayer.Racks);
            var rack = Helper.TestData.Racks.First();

            // Find asset class with height > 1U
            var assetClass = Helper.TestData.AssetClasses
                .FirstOrDefault(ac => ac.HeightU > 1);
            
            if (assetClass == null)
            {
                Assert.Inconclusive("No asset class with height > 1U found.");
                return;
            }

            var assets = new List<Asset>
            {
                new Asset
                {
                    AssetID = "BATCH-RACK-001",
                    Name = "First Batch Asset",
                    AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                    Location =
                    {
                        RackId = new SdmObjectReference<Rack>(rack.Identifier),
                        RackPosition = 10,
                        Side = SlcAsset_Management.Enums.SideEnum.Front,
                    },
                },
                new Asset
                {
                    AssetID = "BATCH-RACK-002",
                    Name = "Second Batch Asset",
                    AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                    Location =
                    {
                        RackId = new SdmObjectReference<Rack>(rack.Identifier),
                        RackPosition = 11,
                        Side = SlcAsset_Management.Enums.SideEnum.Front,
                    },
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.CreateOrUpdate(assets);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*conflicts with another asset in the validation batch*");
        }

        #endregion

        #region Parent Asset Holder Availability Tests

        [TestMethod]
       public void Create_WithHolderAlreadyOccupiedByAnotherAsset_ShouldFail()
        {

            var deviceType = Helper.TestData.DeviceTypes.First(dt => dt.Identifier == testAssetClass.DeviceTypeId.Identifier);

            // Arrange
            var parentAsset = new Asset
            {
                AssetID = "PARENT-WITH-HOLDERS",
                Name = "Parent Asset With Holders",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Holders = new List<AssetHolder>
                {
                    new AssetHolder
                    {
                        SlotNumber = 1,
                        HierarchyRole = deviceType.HierarchyInfo.HierarchyRole.Value,
                    },
                    new AssetHolder
                    {
                        SlotNumber = 2,
                        HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Card,
                    },
                },
            };
            var createdParent = Helper.AssetManagement.Assets.Create(parentAsset);

            // Create first child occupying holder slot 1
            var firstChild = new Asset
            {
                AssetID = "CHILD-IN-HOLDER-1",
                Name = "First Child Asset",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Location =
                {
                    ParentAsset = new SdmObjectReference<Asset>(createdParent.Identifier),
                    HolderNumber = 1,
                },
            };
            Helper.AssetManagement.Assets.Create(firstChild);

            // Try to create second child in the same holder slot
            var secondChild = new Asset
            {
                AssetID = "CHILD-CONFLICT-HOLDER-1",
                Name = "Conflicting Child Asset",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Location =
                {
                    ParentAsset = new SdmObjectReference<Asset>(createdParent.Identifier),
                    HolderNumber = 1, // Same holder as first child
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(secondChild);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Holder*already occupied*");
        }

        [TestMethod]
         public void Create_WithInvalidHolderSlotOnParent_ShouldFail()
        {
            // Arrange
            var parentAsset = new Asset
            {
                AssetID = "PARENT-LIMITED-HOLDERS",
                Name = "Parent With Limited Holders",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Holders = new List<AssetHolder>
                {
                    new AssetHolder
                    {
                        SlotNumber = 1,
                        HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Card,
                    },
                    new AssetHolder
                    {
                        SlotNumber = 2,
                        HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Fan,
                    },
                },
            };
            var createdParent = Helper.AssetManagement.Assets.Create(parentAsset);

            // Try to attach child to non-existent holder slot
            var childAsset = new Asset
            {
                AssetID = "CHILD-INVALID-HOLDER",
                Name = "Child With Invalid Holder",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Location =
                {
                    ParentAsset = new SdmObjectReference<Asset>(createdParent.Identifier),
                    HolderNumber = 5, // Slot 5 doesn't exist on parent
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(childAsset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*does not have a holder slot*");
        }

        [TestMethod]
        public void Create_WithMismatchedHierarchyRoleOnParent_ShouldFail()
        {
            // Arrange
            var parentAsset = new Asset
            {
                AssetID = "PARENT-MIXED-HOLDERS",
                Name = "Parent With Mixed Holder Types",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Holders = new List<AssetHolder>
                {
                    new AssetHolder
                    {
                        SlotNumber = 1,
                        HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Card,
                    },
                    new AssetHolder
                    {
                        SlotNumber = 2,
                        HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Fan,
                    },
                },
            };
            var createdParent = Helper.AssetManagement.Assets.Create(parentAsset);

            // Get asset class with Fan hierarchy role
            var fanAssetClass = Helper.TestData.AssetClasses
                .FirstOrDefault(ac => ac.DeviceTypeId != null); // Assume device type determines hierarchy role
            
            if (fanAssetClass == null)
            {
                fanAssetClass = testAssetClass; // Fallback
            }

            // Try to attach child with Fan role to Card slot
            var childAsset = new Asset
            {
                AssetID = "CHILD-WRONG-ROLE",
                Name = "Child With Mismatched Role",
                AssetClassId = new SdmObjectReference<AssetClass>(fanAssetClass.Identifier),
                Location =
                {
                    ParentAsset = new SdmObjectReference<Asset>(createdParent.Identifier),
                    HolderNumber = 1, // Slot 1 expects Card, but child is Fan
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(childAsset);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*does not have a holder slot*Hierarchy Role*");
        }

        [TestMethod]
        public void CreateOrUpdate_WithSameHolderInBatch_ShouldFail()
        {
            // Arrange
            var parentAsset = new Asset
            {
                AssetID = "PARENT-FOR-BATCH",
                Name = "Parent For Batch Test",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Holders = new List<AssetHolder>
                {
                    new AssetHolder
                    {
                        SlotNumber = 1,
                        HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Card,
                    },
                },
            };
            var createdParent = Helper.AssetManagement.Assets.Create(parentAsset);

            var assets = new List<Asset>
            {
                new Asset
                {
                    AssetID = "BATCH-CHILD-001",
                    Name = "First Batch Child",
                    AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                    Location =
                    {
                        ParentAsset = new SdmObjectReference<Asset>(createdParent.Identifier),
                        HolderNumber = 1,
                    },
                },
                new Asset
                {
                    AssetID = "BATCH-CHILD-002",
                    Name = "Second Batch Child",
                    AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                    Location =
                    {
                        ParentAsset = new SdmObjectReference<Asset>(createdParent.Identifier),
                        HolderNumber = 1, // Same holder as first child
                    },
                },
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.CreateOrUpdate(assets);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*already claimed by another asset in the validation batch*");
        }

        [TestMethod]
        public void Create_WithSameHolderNumberButDifferentHierarchyRole_ShouldPass()
        {
            // Arrange
            var parent = CreateParentWithHolders(
                (1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card),
                (1, SlcAsset_Management.Enums.HierarchyRoleEnum.Fan));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var fanClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Fan);

            Helper.AssetManagement.Assets.Create(NewChildAsset("ROLE-CARD-1", cardClass, parent, 1));

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(NewChildAsset("ROLE-FAN-1", fanClass, parent, 1));

            // Assert
            act.Should().NotThrow();
        }

        [TestMethod]
        public void Create_WithSameHolderNumberAndSameHierarchyRoleDifferentAssetClass_ShouldFail()
        {
            // Arrange
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var firstCardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var secondCardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);

            Helper.AssetManagement.Assets.Create(NewChildAsset("SAME-ROLE-1", firstCardClass, parent, 1));

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(NewChildAsset("SAME-ROLE-2", secondCardClass, parent, 1));

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Holder*already occupied*");
        }

        [TestMethod]
        public void CreateOrUpdate_WithSameHolderNumberButDifferentHierarchyRoleInBatch_ShouldPass()
        {
            // Arrange
            var parent = CreateParentWithHolders(
                (1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card),
                (1, SlcAsset_Management.Enums.HierarchyRoleEnum.Fan));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var fanClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Fan);

            var assets = new List<Asset>
            {
                NewChildAsset("BATCH-ROLE-CARD", cardClass, parent, 1),
                NewChildAsset("BATCH-ROLE-FAN", fanClass, parent, 1),
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.CreateOrUpdate(assets);

            // Assert
            act.Should().NotThrow();
        }

        [TestMethod]
        public void CreateOrUpdate_WithSameHolderNumberAndSameHierarchyRoleDifferentAssetClassInBatch_ShouldFail()
        {
            // Arrange
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var firstCardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var secondCardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);

            var assets = new List<Asset>
            {
                NewChildAsset("BATCH-SAME-ROLE-1", firstCardClass, parent, 1),
                NewChildAsset("BATCH-SAME-ROLE-2", secondCardClass, parent, 1),
            };

            // Act
            Action act = () => Helper.AssetManagement.Assets.CreateOrUpdate(assets);

            // Assert: the no-db batch check passes (different Asset Classes), the db check resolves the same role
            act.Should().Throw<Exception>()
                .WithMessage("*conflicts with another asset in the same batch*");
        }

        [TestMethod]
        public void Create_WithDestinationHolderMatchingRole_ShouldPassEvenWhenSlotIsOccupied()
        {
            // Arrange
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            Helper.AssetManagement.Assets.Create(NewChildAsset("DEST-OCCUPANT", cardClass, parent, 1));

            var inTransit = NewInTransitAsset("DEST-HOLDER-OK", cardClass, parent, 1);

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(inTransit);

            // Assert
            act.Should().NotThrow();
        }

        [TestMethod]
        public void Create_WithDestinationHolderSlotMissing_ShouldFail()
        {
            // Arrange
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);

            var inTransit = NewInTransitAsset("DEST-HOLDER-NO-SLOT", cardClass, parent, 9);

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(inTransit);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Destination Parent Asset does not have a holder slot*");
        }

        [TestMethod]
        public void Create_WithDestinationHolderOfDifferentRole_ShouldFail()
        {
            // Arrange
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Fan));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);

            var inTransit = NewInTransitAsset("DEST-HOLDER-WRONG-ROLE", cardClass, parent, 1);

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(inTransit);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Destination Parent Asset does not have a holder slot*Hierarchy Role*");
        }

        [TestMethod]
        public void Create_WithDestinationHolderAndAssetClassWithoutHierarchyRole_ShouldFail()
        {
            // Arrange
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var noRoleClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.None);

            var inTransit = NewInTransitAsset("DEST-HOLDER-NO-ROLE", noRoleClass, parent, 1);

            // Act
            Action act = () => Helper.AssetManagement.Assets.Create(inTransit);

            // Assert
            act.Should().Throw<Exception>()
                .WithMessage("*Device Type must have a Hierarchy Role*");
        }

        [TestMethod]
        public void Update_ShelfAssetAndClassCannotIntroduceDuplicateSlotNumbers()
        {
            var shelfClass = CreateShelfClass(2);
            var shelf = CreateShelf(shelfClass, 1);
            shelfClass.Holders.Add(new AssetHolder { SlotNumber = 1, HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Card });
            shelfClass.Holders.Add(new AssetHolder { SlotNumber = 1, HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Fan });
            shelf.Holders.Add(new AssetHolder { SlotNumber = 1, HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Fan });

            Action updateAsset = () => Helper.AssetManagement.Assets.Update(shelf);
            Action updateClass = () => Helper.AssetManagement.AssetClasses.Update(shelfClass);
            updateAsset.Should().Throw<Exception>().WithMessage("*Shelf holders must have distinct slot numbers*");
            updateClass.Should().Throw<Exception>().WithMessage("*Shelf holders must have distinct slot numbers*");
        }

        [TestMethod]
        public void Update_LegacyShelfDuplicateSlots_AllowsLabelEditButNotAnotherDuplicate()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1, 2);
            var dom = new DomHelper(((TestApiHelper)Helper).Connection.HandleMessages, SlcAsset_Management.ModuleId);
            var filter = DomInstanceExposers.Id.Equal(Guid.Parse(shelf.Identifier));
            var instance = dom.DomInstances.Read(filter).Single();
            var slot = instance.Sections.Single(section =>
                section.SectionDefinitionID.Equals(AssetDomMapper.Holders.SectionDefinitionId)
                && section.GetValue<long>(AssetDomMapper.Holders.SlotNumber).Value == 2);
            slot.AddOrUpdateValue<long>(AssetDomMapper.Holders.SlotNumber, 1);
            slot.AddOrUpdateValue<string>(AssetDomMapper.Holders.HierarchyRole,
                SlcAsset_Management.Enums.Hierarchyrole.ToValue(SlcAsset_Management.Enums.HierarchyRoleEnum.Fan));
            dom.DomInstances.Update(instance);

            var legacy = Helper.AssetManagement.Assets.ReadByIdentifier(shelf.Identifier);
            legacy.Holders.Single(holder => holder.HierarchyRole == SlcAsset_Management.Enums.HierarchyRoleEnum.Fan).Label = "Rear bay";
            Helper.AssetManagement.Assets.Update(legacy);
            legacy = Helper.AssetManagement.Assets.ReadByIdentifier(shelf.Identifier);
            ShelfPlacement.DuplicateSlotNumbers(legacy.Holders).Should().Equal(1L);
            legacy.Holders.Should().Contain(holder => holder.Label == "Rear bay");

            legacy.Holders.Add(new AssetHolder { SlotNumber = 1, HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Card });
            Action act = () => Helper.AssetManagement.Assets.Update(legacy);
            act.Should().Throw<Exception>().WithMessage("*Shelf holders must have distinct slot numbers*");
        }

        [TestMethod]
        public void ShelfPlacement_ReportsLegacyDuplicateAndCountsThatSlotOnlyOnce()
        {
            var holders = new[]
            {
                new AssetHolder { SlotNumber = 1, HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Card },
                new AssetHolder { SlotNumber = 1, HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.Fan },
                new AssetHolder { SlotNumber = 2 },
            };
            var placement = new Skyline.DataMiner.SDM.AssetManagement.Validation.ShelfPlacement(holders, new long?[] { 1, 1, 9 });

            placement.TotalSlots.Should().Be(2);
            placement.OccupiedSlots.Should().Be(1);
            placement.AvailableSlots.Should().Equal(2L);
            placement.CountOccupiedAfterPlacement(new long?[] { 1 }, 1).Should().Be(1);
            placement.GetMoveProblem(1, 2, null, true).Should().Contain("already occupied");
            placement.GetMoveProblem(2, 2, null, false).Should().BeNull();
            placement.GetMoveProblem(2, 2, 3, false).Should().Contain("too tall");
            Skyline.DataMiner.SDM.AssetManagement.Validation.ShelfPlacement.DuplicateSlotNumbers(holders).Should().Equal(1L);
            Skyline.DataMiner.SDM.AssetManagement.Validation.ShelfPlacement.FindNewDuplicate(holders, holders).Should().BeNull();
        }

        [TestMethod]
        public void Create_UnderShelf_WithAnyOrNoHierarchyRole_ShouldPass()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1, 2);
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var noRoleClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.None);

            Action act = () =>
            {
                Helper.AssetManagement.Assets.Create(NewChildAsset("SHELF-CARD", cardClass, shelf, 1));
                Helper.AssetManagement.Assets.Create(NewChildAsset("SHELF-NOROLE", noRoleClass, shelf, 2));
            };

            act.Should().NotThrow();
        }

        [TestMethod]
        public void Create_UnderShelf_WithOccupiedSlotAndDifferentRole_ShouldFail()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);
            Helper.AssetManagement.Assets.Create(NewChildAsset("SHELF-OCC-1", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card), shelf, 1));

            Action act = () => Helper.AssetManagement.Assets.Create(
                NewChildAsset("SHELF-OCC-2", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Fan), shelf, 1));

            act.Should().Throw<Exception>().WithMessage("*Holder Number '1' is already occupied*");
        }

        [TestMethod]
        public void Create_UnderShelf_BatchWithSameSlotAndDifferentRoles_ShouldFail()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);
            var batch = new[]
            {
                NewChildAsset("SHELF-BATCH-1", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card), shelf, 1),
                NewChildAsset("SHELF-BATCH-2", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Fan), shelf, 1),
            };

            Action act = () => Helper.AssetManagement.Assets.Create(batch);

            act.Should().Throw<Exception>().WithMessage("*conflicts with another asset in the same batch*");
        }

        [TestMethod]
        public void Create_UnderShelf_WithMissingSlot_ShouldFail()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);

            Action act = () => Helper.AssetManagement.Assets.Create(
                NewChildAsset("SHELF-NOSLOT", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card), shelf, 5));

            act.Should().Throw<Exception>().WithMessage("*Parent Shelf does not have a holder slot '5'*");
        }

        [TestMethod]
        public void Create_UnderShelf_WithSide_ShouldPass()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);
            var child = NewChildAsset("SHELF-SIDE", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card), shelf, 1);
            child.Location.Side = SlcAsset_Management.Enums.SideEnum.Front;

            Action act = () => Helper.AssetManagement.Assets.Create(child);

            act.Should().NotThrow();
        }

        [TestMethod]
        public void Create_UnderNonShelfParent_WithSide_ShouldFail()
        {
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var child = NewChildAsset("NONSHELF-SIDE", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card), parent, 1);
            child.Location.Side = SlcAsset_Management.Enums.SideEnum.Front;

            Action act = () => Helper.AssetManagement.Assets.Create(child);

            act.Should().Throw<Exception>().WithMessage("*Rack Side can only be set under a Parent Asset when the parent is a Shelf*");
        }

        [TestMethod]
        public void Create_WithSideAndNoParentOrRack_ShouldFail()
        {
            var asset = new Asset
            {
                AssetID = $"SIDE-ONLY-{Guid.NewGuid():N}",
                Name = $"Side Only {Guid.NewGuid():N}",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Location = { Side = SlcAsset_Management.Enums.SideEnum.Front },
            };

            Action act = () => Helper.AssetManagement.Assets.Create(asset);

            act.Should().Throw<Exception>().WithMessage("*Rack Side cannot be set when there is no Rack*");
        }

        [TestMethod]
        public void Create_UnderShelf_WithChildTallerThanShelf_ShouldFail()
        {
            var shelf = CreateShelf(CreateShelfClass(1), 1);
            var tallClass = CreateShelfClass(2);

            Action act = () => Helper.AssetManagement.Assets.Create(NewChildAsset("SHELF-TALL", tallClass, shelf, 1));

            act.Should().Throw<Exception>().WithMessage("*cannot exceed the Height of the parent Shelf*");
        }

        [TestMethod]
        public void Create_NestedShelfUnderShelf_ShouldPass()
        {
            var outer = CreateShelf(CreateShelfClass(2), 1);

            Action act = () => Helper.AssetManagement.Assets.Create(NewChildAsset("SHELF-NESTED", CreateShelfClass(1), outer, 1));

            act.Should().NotThrow();
        }

        [TestMethod]
        public void Update_ShelfUnderItsOwnDescendant_ShouldFail()
        {
            var outerClass = CreateShelfClass(1);
            var outer = CreateShelf(outerClass, 1);
            var inner = Helper.AssetManagement.Assets.Create(WithHolders(NewChildAsset("SHELF-INNER", outerClass, outer, 1), 1));

            outer.State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available;
            outer.Location.ParentAsset = new SdmObjectReference<Asset>(inner.Identifier);
            outer.Location.HolderNumber = 1;

            Action act = () => Helper.AssetManagement.Assets.Update(outer);

            act.Should().Throw<Exception>().WithMessage("*Parent Asset cannot be the asset itself or one of its descendants*");
        }

        [TestMethod]
        public void Create_InTransitToShelf_WithAnyRole_ShouldPass()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);

            Action act = () => Helper.AssetManagement.Assets.Create(
                NewInTransitAsset("SHELF-DEST", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Fan), shelf, 1));

            act.Should().NotThrow();
        }

        [TestMethod]
        public void Create_UnderShelf_AllowsTwentyAncestorsButRejectsTwentyOne()
        {
            var shelfClass = CreateShelfClass(1);
            var parent = CreateShelf(shelfClass, 1);
            for (int i = 1; i <= 20; i++)
            {
                parent = Helper.AssetManagement.Assets.Create(WithHolders(NewChildAsset($"SHELF-DEPTH-{i}", shelfClass, parent, 1), 1));
            }

            Action act = () => Helper.AssetManagement.Assets.Create(NewChildAsset("SHELF-DEPTH-21", shelfClass, parent, 1));
            act.Should().Throw<Exception>().WithMessage("*deeper than 20 levels*");
        }

        [TestMethod]
        public void Create_InTransitToSameShelfSlot_AllowsOverlappingPlansWithoutReservingSlot()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var first = Helper.AssetManagement.Assets.Create(NewInTransitAsset("SHELF-PLAN-FIRST", cardClass, shelf, 1));
            var second = Helper.AssetManagement.Assets.Create(NewInTransitAsset("SHELF-PLAN-SECOND", cardClass, shelf, 1));
            var placed = Helper.AssetManagement.Assets.Create(NewChildAsset("SHELF-PLACED", cardClass, shelf, 1));

            first.DestinationLocation.HolderNumber.Should().Be(1);
            second.DestinationLocation.HolderNumber.Should().Be(1);
            placed.Location.HolderNumber.Should().Be(1);
        }

        [TestMethod]
        public void Create_InTransitToShelf_WithMissingSlot_ShouldFail()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);

            Action act = () => Helper.AssetManagement.Assets.Create(
                NewInTransitAsset("SHELF-DEST-NOSLOT", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Fan), shelf, 7));

            act.Should().Throw<Exception>().WithMessage("*Destination Parent Shelf does not have a holder slot '7'*");
        }

        [TestMethod]
        public void Create_WithRackAndParentAsset_ShouldStillFail()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);
            var child = NewChildAsset("SHELF-RACK-AND-PARENT", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card), shelf, 1);
            child.Location.RackId = new SdmObjectReference<Rack>(GetBottomRack().Identifier);

            Action act = () => Helper.AssetManagement.Assets.Create(child);

            act.Should().Throw<Exception>();
        }

        [TestMethod]
        public void Delete_ShelfWithChildren_ShouldFail()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);
            Helper.AssetManagement.Assets.Create(NewChildAsset("SHELF-DEL-CHILD", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card), shelf, 1));
            shelf.State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.NotAvailable;

            Action act = () => Helper.AssetManagement.Assets.Delete(shelf);

            act.Should().Throw<Exception>().WithMessage("*Shelf still holds child assets*");
        }

        [TestMethod]
        public void Delete_ShelfTogetherWithItsChildren_ShouldPass()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);
            var child = Helper.AssetManagement.Assets.Create(NewChildAsset("SHELF-DEL-BATCH", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card), shelf, 1));
            shelf.State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.NotAvailable;
            child.State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.NotAvailable;

            Action act = () => Helper.AssetManagement.Assets.Delete(new[] { shelf, child });

            act.Should().NotThrow();
        }

        [TestMethod]
        public void TransitionTo_Disposed_ShelfWithChildren_ShouldFail()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);
            Helper.AssetManagement.Assets.Create(NewChildAsset("SHELF-TRANS-CHILD", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card), shelf, 1));

            Action act = () => Helper.AssetManagement.Assets.TransitionTo(
                shelf,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Disposed);

            act.Should().Throw<AssetTransitionValidationException>()
                .Which.ValidationResult.FailureReasons.Values.Should().Contain(v => v.Contains("Asset cannot be disposed"));
        }

        [TestMethod]
        public void ValidateTransition_Disposed_ShelfWithChildren_ShouldReturnInvalidWithoutThrowing()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);
            Helper.AssetManagement.Assets.Create(NewChildAsset("SHELF-VALTRANS-CHILD", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card), shelf, 1));

            var result = Helper.AssetManagement.AssetValidator.ValidateTransition(
                shelf,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Disposed);

            result.IsValid.Should().BeFalse();
            result.GetCombinedFailureReasons(";").Should().Contain("Asset cannot be disposed");
        }

        [TestMethod]
        public void ValidateTransition_NotAvailable_ShelfWithChildren_ShouldReturnInvalid()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);
            Helper.AssetManagement.Assets.Create(NewChildAsset("SHELF-NOTAVAILABLE-CHILD", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card), shelf, 1));
            shelf.State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available;

            var result = Helper.AssetManagement.AssetValidator.ValidateTransition(
                shelf,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.NotAvailable);

            result.IsValid.Should().BeFalse();
            result.GetCombinedFailureReasons(";").Should().Contain("Shelf still holds child assets");
        }

        [TestMethod]
        public void ValidateTransition_Disposed_EmptyShelf_ShouldReturnValid()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);

            var result = Helper.AssetManagement.AssetValidator.ValidateTransition(
                shelf,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Disposed);

            result.IsValid.Should().BeTrue(result.GetCombinedFailureReasons(";"));
        }

        [TestMethod]
        public void TransitionTo_Disposed_EmptyShelf_ShouldPass()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1);

            Action act = () => Helper.AssetManagement.Assets.TransitionTo(
                shelf,
                SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Disposed);

            act.Should().NotThrow();
        }

        private AssetClass CreateShelfClass(long heightU)
        {
            var deviceType = Helper.TestData.DeviceTypes.First(dt => dt.HierarchyInfo.HierarchyRole == SlcAsset_Management.Enums.HierarchyRoleEnum.Shelf);

            return Helper.AssetManagement.AssetClasses.Create(new AssetClass
            {
                Manufacturer = SDM.AssetManagement.Tests.Setup.PeopleApiMock.NewManufacturer(),
                Name = $"Shelf asset class {Guid.NewGuid():N}",
                DeviceTypeId = new SdmObjectReference<DeviceType>(deviceType.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum.Active,
                Height = 4.45 * heightU,
                Width = 10,
                Depth = 1,
                HeightU = heightU,
                Weight = 1,
            });
        }

        private Asset CreateShelf(AssetClass shelfClass, params long[] slots)
        {
            return Helper.AssetManagement.Assets.Create(WithHolders(new Asset
            {
                AssetID = $"SHELF-{Guid.NewGuid():N}",
                Name = $"Shelf {Guid.NewGuid():N}",
                AssetClassId = new SdmObjectReference<AssetClass>(shelfClass.Identifier),
            }, slots));
        }

        private static Asset WithHolders(Asset asset, params long[] slots)
        {
            asset.Holders = slots
                .Select(s => new AssetHolder { SlotNumber = s, HierarchyRole = SlcAsset_Management.Enums.HierarchyRoleEnum.None })
                .ToList();
            return asset;
        }

        [TestMethod]
        public void TransitionToInTransit_ChecksHolderCompatibilityButNotOccupancy()
        {
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            Helper.AssetManagement.Assets.Create(NewChildAsset("ENTRY-OCCUPANT", cardClass, parent, 1));
            var asset = Helper.AssetManagement.Assets.Create(new Asset
            {
                AssetID = "ENTRY-HOLDER",
                Name = "Entry holder",
                AssetClassId = new SdmObjectReference<AssetClass>(cardClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available,
            });
            asset.DestinationLocation.ParentAsset = new SdmObjectReference<Asset>(parent.Identifier);
            asset.DestinationLocation.HolderNumber = 2;

            Action invalid = () => Helper.AssetManagement.Assets.TransitionTo(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);
            invalid.Should().Throw<Exception>().WithMessage("*does not have a holder*");
            Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single()
                .State.Should().Be(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

            asset.DestinationLocation.HolderNumber = 1;
            var result = Helper.AssetManagement.Assets.TransitionTo(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);
            result.DestinationLocation.HolderNumber.Should().Be(1);
        }

        [TestMethod]
        public void TransitionToInTransit_UnchangedDestination_RechecksHolderCompatibility()
        {
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var asset = new AssetDomRepository(Helper.Connection).Create(NewInTransitAsset("UNCHANGED-INVALID-HOLDER", cardClass, parent, 2));
            Helper.AssetManagement.Assets.TransitionToInternal(asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);
            asset = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single();

            Action act = () => Helper.AssetManagement.Assets.TransitionTo(
                asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);

            act.Should().Throw<AssetTransitionValidationException>().WithMessage("*does not have a holder*");
            Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single()
                .State.Should().Be(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);
        }

        [TestMethod]
        public void ExitInTransit_PendingDestination_RejectsOccupiedHolder()
        {
            var parent = CreateParentWithHolders(
                (1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card),
                (2, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            Helper.AssetManagement.Assets.Create(NewChildAsset("EXIT-OCCUPANT", cardClass, parent, 1));
            var asset = Helper.AssetManagement.Assets.Create(NewInTransitAsset("EXIT-HOLDER", cardClass, parent, 2));
            asset.DestinationLocation.HolderNumber = 1;

            Action act = () => Helper.AssetManagement.Assets.TransitionTo(
                asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

            act.Should().Throw<AssetTransitionValidationException>().WithMessage("*Holder*already occupied*");
            asset.DestinationLocation.HolderNumber.Should().Be(1);
            asset.DestinationLocation.Changed.Should().BeTrue();
            var persisted = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single();
            persisted.State.Should().Be(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);
            persisted.DestinationLocation.HolderNumber.Should().Be(2);
        }

        [TestMethod]
        public void ExitInTransit_ToShelf_ChecksSlotOccupancyAndKeepsSide()
        {
            var shelf = CreateShelf(CreateShelfClass(2), 1, 2);
            Helper.AssetManagement.Assets.Create(NewChildAsset("SHELF-EXIT-OCCUPANT", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Fan), shelf, 1));
            var pending = NewInTransitAsset("SHELF-EXIT", CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card), shelf, 2);
            pending.DestinationLocation.Side = SlcAsset_Management.Enums.SideEnum.Back;
            var asset = Helper.AssetManagement.Assets.Create(pending);

            asset.DestinationLocation.HolderNumber = 1;
            Action occupied = () => Helper.AssetManagement.Assets.TransitionTo(
                asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);
            occupied.Should().Throw<AssetTransitionValidationException>().WithMessage("*already occupied*");

            asset = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single();
            var result = Helper.AssetManagement.Assets.TransitionTo(
                asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

            result.Location.ParentAsset.Identifier.Should().Be(shelf.Identifier);
            result.Location.HolderNumber.Should().Be(2);
            result.Location.Side.Should().Be(SlcAsset_Management.Enums.SideEnum.Back);
            result.DestinationLocation.IsEmpty.Should().BeTrue();
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ExitInTransit_UnchangedHolder_RechecksOccupancyWithoutConflictingWithItself(bool occupied)
        {
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var asset = NewInTransitAsset("UNCHANGED-HOLDER", cardClass, parent, 1);
            asset.Location.ParentAsset = new SdmObjectReference<Asset>(parent.Identifier);
            asset.Location.HolderNumber = 1;
            asset = new AssetDomRepository(Helper.Connection).Create(asset);

            if (occupied)
            {
                new AssetDomRepository(Helper.Connection).Create(NewChildAsset("UNCHANGED-OCCUPANT", cardClass, parent, 1));
            }

            if (occupied)
            {
                Action act = () => Helper.AssetManagement.Assets.TransitionTo(
                    asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

                act.Should().Throw<AssetTransitionValidationException>().WithMessage("*Holder*already occupied*");
                var persisted = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(asset.Identifier)).Single();
                persisted.State.Should().Be(SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit);
                persisted.DestinationLocation.HolderNumber.Should().Be(1);
            }
            else
            {
                var result = Helper.AssetManagement.Assets.TransitionTo(
                    asset, SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.Available);

                result.Location.HolderNumber.Should().Be(1);
                result.DestinationLocation.IsEmpty.Should().BeTrue();
            }
        }

        private Asset CreateParentWithHolders(params (long Slot, SlcAsset_Management.Enums.HierarchyRoleEnum Role)[] holders)
        {
            return Helper.AssetManagement.Assets.Create(new Asset
            {
                AssetID = $"HOLDER-PARENT-{Guid.NewGuid():N}",
                Name = $"Holder Parent {Guid.NewGuid():N}",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                Holders = holders
                    .Select(h => new AssetHolder { SlotNumber = h.Slot, HierarchyRole = h.Role })
                    .ToList(),
            });
        }

        private AssetClass CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum role)
        {
            var deviceType = Helper.TestData.DeviceTypes.First(dt => dt.HierarchyInfo.HierarchyRole == role);

            return Helper.AssetManagement.AssetClasses.Create(new AssetClass
            {
                Manufacturer = SDM.AssetManagement.Tests.Setup.PeopleApiMock.NewManufacturer(),
                Name = $"{role} asset class {Guid.NewGuid():N}",
                DeviceTypeId = new SdmObjectReference<DeviceType>(deviceType.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum.Active,
                Height = 4.45,
                Width = 10,
                Depth = 1,
                HeightU = 1,
                Weight = 1,
            });
        }

        private static Asset NewChildAsset(string suffix, AssetClass assetClass, Asset parent, long holderNumber)
        {
            return new Asset
            {
                AssetID = $"HOLDER-CHILD-{suffix}",
                Name = $"Holder Child {suffix}",
                AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                Location =
                {
                    ParentAsset = new SdmObjectReference<Asset>(parent.Identifier),
                    HolderNumber = holderNumber,
                },
            };
        }

        private static Asset NewInTransitAsset(string suffix, AssetClass assetClass, Asset destinationParent, long holderNumber)
        {
            return new Asset
            {
                AssetID = $"HOLDER-TRANSIT-{suffix}",
                Name = $"Holder In Transit {suffix}",
                AssetClassId = new SdmObjectReference<AssetClass>(assetClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    ParentAsset = new SdmObjectReference<Asset>(destinationParent.Identifier),
                    HolderNumber = holderNumber,
                },
            };
        }

        #endregion

        #region Placement Validator Direct Tests

        [TestMethod]
        public void PlacementValidator_IsNotPartOfThePublicApi()
        {
            typeof(AssetValidator).Assembly.GetExportedTypes().Should().NotContain(typeof(PlacementValidator));
        }

        [TestMethod]
        public void PlacementValidator_WithRackButNoPosition_ShouldNotFailTheBatch()
        {
            // Arrange
            var rack = GetBottomRack();
            var rackClass = CreateRackClass(tagged: true, heightU: 1);
            var asset = NewRackAsset("PLC-NOPOS", rackClass, rack, position: null);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { asset });

            // Assert
            results.Single().IsValid.Should().BeTrue();
        }

        [TestMethod]
        public void PlacementValidator_WithParentButNoHolderNumber_ShouldNotFail()
        {
            // Arrange
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var child = NewChildAsset("PLC-NOHOLDER", cardClass, parent, 1);
            child.Location.HolderNumber = null;

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { child });

            // Assert
            results.Single().IsValid.Should().BeTrue();
        }

        [TestMethod]
        public void PlacementValidator_WithAssetClassWithoutRackUnitConsumerTag_ShouldIgnoreHeightInRack()
        {
            // Arrange
            var rack = GetBottomRack();
            var untaggedClass = CreateRackClass(tagged: false, heightU: 3);
            var asset = NewRackAsset("PLC-UNTAGGED", untaggedClass, rack, position: (long)rack.Capacity.MaximumRackCapacity);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { asset });

            // Assert: a tagged class of the same height would extend beyond the rack
            results.Single().IsValid.Should().BeTrue();
        }

        [TestMethod]
        public void PlacementValidator_WithUntaggedNeighbourAtSamePosition_ShouldNotBlock()
        {
            // Arrange
            var rack = GetBottomRack();
            var untaggedClass = CreateRackClass(tagged: false, heightU: 2);
            var taggedClass = CreateRackClass(tagged: true, heightU: 2);
            Helper.AssetManagement.Assets.Create(NewRackAsset("PLC-NEIGHBOUR", untaggedClass, rack, position: 10));
            var asset = NewRackAsset("PLC-TAGGED", taggedClass, rack, position: 10);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { asset });

            // Assert
            results.Single().IsValid.Should().BeTrue();
        }

        [TestMethod]
        public void PlacementValidator_WithUnchangedRackLocation_ShouldNotRevalidateExistingAsset()
        {
            // Arrange
            var rack = GetBottomRack();
            var taggedClass = CreateRackClass(tagged: true, heightU: 2);
            var created = Helper.AssetManagement.Assets.Create(NewRackAsset("PLC-UNCHANGED-RACK", taggedClass, rack, position: 10));
            var existing = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(created.Identifier)).Single();
            existing.Name = "Renamed Rack Asset";
            var incoming = NewRackAsset("PLC-INCOMING-RACK", taggedClass, rack, position: 10);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { existing, incoming });

            // Assert: only the asset whose location is being set is validated
            results[0].IsValid.Should().BeTrue("the existing asset's rack location did not change");
            results[1].IsValid.Should().BeFalse();
        }

        [TestMethod]
        public void PlacementValidator_WithUnchangedHolderLocation_ShouldNotRevalidateExistingAsset()
        {
            // Arrange
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var created = Helper.AssetManagement.Assets.Create(NewChildAsset("PLC-UNCHANGED-HOLDER", cardClass, parent, 1));
            var existing = Helper.AssetManagement.Assets.Read(AssetExposers.Identifier.Equal(created.Identifier)).Single();
            existing.Name = "Renamed Holder Asset";
            var incoming = NewChildAsset("PLC-INCOMING-HOLDER", cardClass, parent, 1);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { existing, incoming });

            // Assert
            results[0].IsValid.Should().BeTrue("the existing asset's holder location did not change");
            results[1].IsValid.Should().BeFalse();
        }

        [TestMethod]
        public void PlacementValidator_WithNullOrEmptyAssets_ShouldReturnEmptyResults()
        {
            var validator = new PlacementValidator(Helper.CreateEntityLoader());

            validator.ValidateBulkPlacements(null).Should().BeEmpty();
            validator.ValidateBulkPlacements(new List<Asset>()).Should().BeEmpty();
        }

        [TestMethod]
        public void PlacementValidator_WithUnknownParentAsset_ShouldFailOnParentAsset()
        {
            // Arrange
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var child = NewChildAsset("PLC-NOPARENT", cardClass, new Asset { Identifier = Guid.NewGuid().ToString() }, 1);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { child });

            // Assert
            results.Single().IsValid.Should().BeFalse();
            results.Single().GetFailReason(AssetValidationHandler.AssetValidationField.ParentAsset)
                .Should().Be("Parent Asset not found.");
        }

        [TestMethod]
        public void PlacementValidator_WithUnknownDestinationParentAsset_ShouldFailOnDestinationParentAsset()
        {
            // Arrange
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var inTransit = NewInTransitAsset("PLC-NODESTPARENT", cardClass, new Asset { Identifier = Guid.NewGuid().ToString() }, 1);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { inTransit });

            // Assert
            results.Single().GetFailReason(AssetValidationHandler.AssetValidationField.DestinationParentAsset)
                .Should().Be("Destination Parent Asset not found.");
        }

        [TestMethod]
        public void PlacementValidator_WithAssetClassWithoutHierarchyRole_ShouldFailOnAssetClass()
        {
            // Arrange
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var noRoleClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.None);
            var child = NewChildAsset("PLC-NOROLE", noRoleClass, parent, 1);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { child });

            // Assert
            results.Single().GetFailReason(AssetValidationHandler.AssetValidationField.AssetClass)
                .Should().Contain("must have a Hierarchy Role");
        }

        [TestMethod]
        public void PlacementValidator_WithHolderSlotMissingOnParent_ShouldFailOnHolderNumber()
        {
            // Arrange
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var child = NewChildAsset("PLC-NOSLOT", cardClass, parent, 7);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { child });

            // Assert
            results.Single().GetFailReason(AssetValidationHandler.AssetValidationField.HolderNumber)
                .Should().Contain("does not have a holder slot '7'");
        }

        [TestMethod]
        public void PlacementValidator_WithHolderOccupiedByExistingAsset_ShouldFailOnHolderNumber()
        {
            // Arrange
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            Helper.AssetManagement.Assets.Create(NewChildAsset("PLC-OCCUPANT", cardClass, parent, 1));
            var incoming = NewChildAsset("PLC-INCOMING-OCCUPIED", cardClass, parent, 1);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { incoming });

            // Assert
            results.Single().GetFailReason(AssetValidationHandler.AssetValidationField.HolderNumber)
                .Should().Contain("already occupied");
        }

        [TestMethod]
        public void PlacementValidator_WithHolderOccupiedByExistingAssetOnOtherSlot_ShouldPass()
        {
            // Arrange
            var parent = CreateParentWithHolders(
                (1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card),
                (2, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            Helper.AssetManagement.Assets.Create(NewChildAsset("PLC-OCCUPANT-SLOT1", cardClass, parent, 1));
            var incoming = NewChildAsset("PLC-INCOMING-SLOT2", cardClass, parent, 2);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { incoming });

            // Assert
            results.Single().IsValid.Should().BeTrue();
        }

        [TestMethod]
        public void PlacementValidator_WithSameHolderInBatch_ShouldFailBothAssets()
        {
            // Arrange
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var first = NewChildAsset("PLC-BATCH-1", cardClass, parent, 1);
            var second = NewChildAsset("PLC-BATCH-2", cardClass, parent, 1);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { first, second });

            // Assert
            results.Should().HaveCount(2);
            results.Should().OnlyContain(r => r.GetFailReason(AssetValidationHandler.AssetValidationField.HolderNumber)
                .Contains("conflicts with another asset in the same batch"));
        }

        [TestMethod]
        public void PlacementValidator_WithSameHolderNumberOnDifferentParentsInBatch_ShouldPass()
        {
            // Arrange
            var firstParent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var secondParent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var first = NewChildAsset("PLC-PARENT-A", cardClass, firstParent, 1);
            var second = NewChildAsset("PLC-PARENT-B", cardClass, secondParent, 1);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { first, second });

            // Assert
            results.Should().OnlyContain(r => r.IsValid);
        }

        [TestMethod]
        public void PlacementValidator_WithSameHolderNumberAndDifferentRoleInBatch_ShouldPass()
        {
            // Arrange
            var parent = CreateParentWithHolders(
                (1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card),
                (1, SlcAsset_Management.Enums.HierarchyRoleEnum.Fan));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            var fanClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Fan);
            var card = NewChildAsset("PLC-ROLE-CARD", cardClass, parent, 1);
            var fan = NewChildAsset("PLC-ROLE-FAN", fanClass, parent, 1);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { card, fan });

            // Assert
            results.Should().OnlyContain(r => r.IsValid);
        }

        [TestMethod]
        public void PlacementValidator_WithSameParentAsCurrentAndDestination_ShouldNotCheckDestinationOccupancy()
        {
            // Arrange
            var parent = CreateParentWithHolders((1, SlcAsset_Management.Enums.HierarchyRoleEnum.Card));
            var cardClass = CreateAssetClassWithRole(SlcAsset_Management.Enums.HierarchyRoleEnum.Card);
            Helper.AssetManagement.Assets.Create(NewChildAsset("PLC-CURRENT-OCCUPANT", cardClass, parent, 1));
            var inTransit = NewInTransitAsset("PLC-SAME-PARENT", cardClass, parent, 1);

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { inTransit });

            // Assert
            results.Single().IsValid.Should().BeTrue();
        }

        [TestMethod]
        public void PlacementValidator_WithUnknownRack_ShouldFailEveryAssetInTheBatch()
        {
            // Arrange
            var rack = GetBottomRack();
            var rackClass = CreateRackClass(tagged: true, heightU: 1);
            var valid = NewRackAsset("PLC-VALID", rackClass, rack, position: 5);
            var orphan = NewRackAsset("PLC-ORPHAN", rackClass, rack, position: 6);
            orphan.Location.RackId = new SdmObjectReference<Rack>(Guid.NewGuid().ToString());

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { valid, orphan });

            // Assert
            results.Should().HaveCount(2);
            results.Should().OnlyContain(r => r.GetFailReason(AssetValidationHandler.AssetValidationField.Asset)
                .Contains("not found during context building"));
        }

        [TestMethod]
        public void PlacementValidator_WithUnknownDestinationRack_ShouldFailTheBatch()
        {
            // Arrange
            var rackClass = CreateRackClass(tagged: true, heightU: 1);
            var inTransit = new Asset
            {
                AssetID = "RACK-PLC-NODESTRACK",
                Name = "Rack Asset PLC-NODESTRACK",
                AssetClassId = new SdmObjectReference<AssetClass>(rackClass.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum.InTransit,
                DestinationLocation =
                {
                    RackId = new SdmObjectReference<Rack>(Guid.NewGuid().ToString()),
                    RackPosition = 5,
                    Side = SlcAsset_Management.Enums.SideEnum.Front,
                },
            };

            // Act
            var results = new PlacementValidator(Helper.CreateEntityLoader()).ValidateBulkPlacements(new List<Asset> { inTransit });

            // Assert
            results.Single().GetFailReason(AssetValidationHandler.AssetValidationField.Asset)
                .Should().Contain("not found during context building");
        }

        private Rack GetBottomRack()
        {
            Helper.PopulateWithDemoData(DemoDataLayer.Racks);
            var rack = Helper.TestData.Racks.FirstOrDefault(r => r.Position == SlcFacility_Management.Enums.RackpositionenumEnum.Bottom);
            if (rack == null)
            {
                Assert.Inconclusive("No bottom-to-top rack found in test data.");
            }

            return rack;
        }

        private AssetClass CreateRackClass(bool tagged, long heightU)
        {
            var deviceType = tagged
                ? Helper.TestData.RackMountableDeviceType()
                : Helper.TestData.DeviceTypes.First(d =>
                    !d.TagsInfo.Tags.Contains(SlcAsset_Management.Enums.TagOption.RackUnitConsumer) &&
                    !d.TagsInfo.Tags.Contains(SlcAsset_Management.Enums.TagOption.PowerProvider));

            return Helper.AssetManagement.AssetClasses.Create(new AssetClass
            {
                Manufacturer = SDM.AssetManagement.Tests.Setup.PeopleApiMock.NewManufacturer(),
                Name = $"Rack class {Guid.NewGuid():N}",
                DeviceTypeId = new SdmObjectReference<DeviceType>(deviceType.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum.Active,
                Height = 4.45,
                Width = 10,
                Depth = 1,
                HeightU = heightU,
                Weight = 1,
            });
        }

        private static Asset NewRackAsset(string suffix, AssetClass assetClass, Rack rack, long? position)
        {
            return new Asset
            {
                AssetID = $"RACK-{suffix}",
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

        #endregion

        #region Ported From Shared Tests

        [TestMethod]
        public void IsAssetNameValid_WithWhitespaceName_ShouldReturnInvalid()
        {
            var validator = Helper.CreateAssetValidator();

            var result = validator.IsAssetNameValid("   ");

            result.IsValid.Should().BeFalse();
            result.TryGetFailReason(AssetValidationHandler.AssetValidationField.Name, out var reason).Should().BeTrue();
            reason.Should().Contain("cannot be empty or whitespace");
        }

        [TestMethod]
        public void IsAssetNameValid_WithNameNotInRepository_ShouldReturnValid()
        {
            Helper.AssetManagement.Assets.Create(baseValidAsset);
            var validator = Helper.CreateAssetValidator();

            var result = validator.IsAssetNameValid("Name Not In Repository");

            result.IsValid.Should().BeTrue();
            result.FailureReasons.Should().BeEmpty();
        }

        [TestMethod]
        public void IsAssetNameValid_WithExistingNameExcludingOwnIdentifier_ShouldReturnValid()
        {
            var created = Helper.AssetManagement.Assets.Create(baseValidAsset);
            var validator = Helper.CreateAssetValidator();

            var withoutExclusion = validator.IsAssetNameValid(created.Name);
            var withExclusion = validator.IsAssetNameValid(created.Name, created.Identifier);

            withoutExclusion.IsValid.Should().BeFalse("name is already in use by the created asset");
            withExclusion.IsValid.Should().BeTrue("the asset owning the name is excluded");
        }

        [TestMethod]
        public void IsAssetIdValid_WithWhitespaceId_ShouldReturnInvalid()
        {
            var validator = Helper.CreateAssetValidator();

            var result = validator.IsAssetIdValid("   ");

            result.IsValid.Should().BeFalse();
            result.TryGetFailReason(AssetValidationHandler.AssetValidationField.AssetId, out var reason).Should().BeTrue();
            reason.Should().Contain("cannot be empty or whitespace");
        }

        [TestMethod]
        public void IsAssetIdValid_WithIdNotInRepository_ShouldReturnValid()
        {
            Helper.AssetManagement.Assets.Create(baseValidAsset);
            var validator = Helper.CreateAssetValidator();

            var result = validator.IsAssetIdValid("ID-NOT-IN-REPOSITORY");

            result.IsValid.Should().BeTrue();
            result.FailureReasons.Should().BeEmpty();
        }

        [TestMethod]
        public void IsAssetIdValid_WithExistingIdExcludingOwnIdentifier_ShouldReturnValid()
        {
            var created = Helper.AssetManagement.Assets.Create(baseValidAsset);
            var validator = Helper.CreateAssetValidator();

            var withoutExclusion = validator.IsAssetIdValid(created.AssetID);
            var withExclusion = validator.IsAssetIdValid(created.AssetID, created.Identifier);

            withoutExclusion.IsValid.Should().BeFalse("asset ID is already in use by the created asset");
            withExclusion.IsValid.Should().BeTrue("the asset owning the ID is excluded");
        }

        [TestMethod]
        public void Create_WithEmptySerialNumberOnTwoAssetsSameClass_ShouldSucceed()
        {
            Helper.AssetManagement.Assets.Create(new Asset
            {
                AssetID = "TEST-EMPTY-SN-001",
                Name = "First Asset Without Serial",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                SerialNumber = string.Empty,
            });

            Action act = () => Helper.AssetManagement.Assets.Create(new Asset
            {
                AssetID = "TEST-EMPTY-SN-002",
                Name = "Second Asset Without Serial",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                SerialNumber = string.Empty,
            });

            act.Should().NotThrow();
        }

        [TestMethod]
        public void Create_WithUniqueSerialNumber_ShouldPersistSerialNumber()
        {
            baseValidAsset.SerialNumber = "UNIQUE-SN-0001";

            var created = Helper.AssetManagement.Assets.Create(baseValidAsset);
            var reloaded = Helper.AssetManagement.Assets.Read(AssetExposers.AssetName.Equal(baseValidAsset.Name)).Single();

            created.SerialNumber.Should().Be("UNIQUE-SN-0001");
            reloaded.SerialNumber.Should().Be("UNIQUE-SN-0001");
        }

        [TestMethod]
        public void Create_WithDuplicateSerialNumberDifferentClass_ShouldSucceed()
        {
            var otherAssetClass = Helper.TestData.AssetClasses.First(ac => ac.Identifier != testAssetClass.Identifier);
            Helper.AssetManagement.Assets.Create(new Asset
            {
                AssetID = "TEST-SN-CLASS-001",
                Name = "Serial In First Class",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                SerialNumber = "SN-SHARED-ACROSS-CLASSES",
            });

            Action act = () => Helper.AssetManagement.Assets.Create(new Asset
            {
                AssetID = "TEST-SN-CLASS-002",
                Name = "Serial In Other Class",
                AssetClassId = new SdmObjectReference<AssetClass>(otherAssetClass.Identifier),
                SerialNumber = "SN-SHARED-ACROSS-CLASSES",
            });

            act.Should().NotThrow();
        }

        [TestMethod]
        public void ValidateBulkSerialNumberUniqueness_ShouldMatchSerialWithinItsAssetClass()
        {
            var otherClass = Helper.TestData.AssetClasses.First(ac => ac.Identifier != testAssetClass.Identifier);
            var existing = Helper.AssetManagement.Assets.Create(new Asset
            {
                AssetID = "SERIAL-EXISTING",
                Name = "Existing Serial",
                AssetClassId = new SdmObjectReference<AssetClass>(testAssetClass.Identifier),
                SerialNumber = "SHARED-SERIAL",
            });
            var assets = new List<Asset>
            {
                new Asset { AssetClassId = new SdmObjectReference<AssetClass>(otherClass.Identifier), SerialNumber = existing.SerialNumber },
                new Asset { AssetClassId = existing.AssetClassId, SerialNumber = existing.SerialNumber },
            };
            var core = new AssetValidationCore(Helper.CreateEntityLoader());

            var results = core.ValidateBulkSerialNumberUniquenessAgainstDatabase(assets);
            var selfResult = core.ValidateBulkSerialNumberUniquenessAgainstDatabase(new List<Asset> { existing });

            results[0].IsValid.Should().BeTrue();
            results[1].IsValid.Should().BeFalse();
            selfResult[0].IsValid.Should().BeTrue();
        }

        [TestMethod]
        public void Validate_WithBasicValidAsset_ShouldReturnValid()
        {
            var validator = Helper.CreateAssetValidator();

            var result = validator.Validate(baseValidAsset, RepositoryAction.Create);

            result.IsValid.Should().BeTrue();
            result.FailureReasons.Should().BeEmpty();
        }

        [TestMethod]
        public void Validate_WithMultipleIndependentFailures_ShouldAccumulateAllFailures()
        {
            var validator = Helper.CreateAssetValidator();
            baseValidAsset.InstallationUserId = new PnoObjectReference<Person>(Guid.NewGuid());
            baseValidAsset.Ownership.ContactPerson = new PnoObjectReference<Person>(Guid.NewGuid());

            var result = validator.Validate(baseValidAsset, RepositoryAction.Create);

            result.IsValid.Should().BeFalse();
            result.TryGetFailReason(AssetValidationHandler.AssetValidationField.InstallationDate, out _).Should().BeTrue();
            result.TryGetFailReason(AssetValidationHandler.AssetValidationField.OwnerContactPersonRole, out _).Should().BeTrue();
        }

        [TestMethod]
        public void Validate_WithInstallationUserWithoutDate_ShouldFailOnInstallationDateOnly()
        {
            var validator = Helper.CreateAssetValidator();
            baseValidAsset.InstallationUserId = new PnoObjectReference<Person>(Guid.NewGuid());

            var result = validator.Validate(baseValidAsset, RepositoryAction.Create);

            result.IsValid.Should().BeFalse();
            result.TryGetFailReason(AssetValidationHandler.AssetValidationField.InstallationDate, out _).Should().BeTrue();
            result.TryGetFailReason(AssetValidationHandler.AssetValidationField.InstallationUserId, out _).Should().BeFalse();
        }

        #endregion
    }
}
