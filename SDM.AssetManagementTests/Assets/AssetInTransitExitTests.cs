namespace SDM.AssetManagement.Tests.Assets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using Castle.DynamicProxy;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using SDM.AssetManagement.Tests.Setup;

    using SharedMappers.DomIds;

    using Skyline.DataMiner.Net.Messages.SLDataGateway;
    using Skyline.DataMiner.SDM;
    using Skyline.DataMiner.SDM.AssetManagement.Common.Exceptions;
    using Skyline.DataMiner.SDM.AssetManagement.Models;
    using Skyline.DataMiner.SDM.FacilityManagement.Models;
    using Skyline.DataMiner.SDM.InfraOps.Core.ApiReferences;
    using Skyline.DataMiner.Solutions.PeopleAndOrganizations.API;
    using Skyline.DataMiner.Utils.InfraOps.Common.Fields;

    using State = SharedMappers.DomIds.SlcAsset_Management.Behaviors.Asset_Behavior.StatusesEnum;

    [TestClass]
    public class AssetInTransitExitTests
    {
        private ITestApiHelper _helper = null!;
        private AssetClass _assetClass = null!;

        private IAssetRepository Repo => _helper.AssetManagement.Assets;

        [TestInitialize]
        public void Initialize()
        {
            _helper = RepositoryInitialize.Initialize();
            _helper.PopulateWithDemoData(upTo: DemoDataLayer.DeviceTypes);

            var deviceType = _helper.TestData.RackMountableDeviceType();
            _assetClass = _helper.AssetManagement.AssetClasses.Create(new AssetClass
            {
                Manufacturer = PeopleApiMock.NewManufacturer(),
                Name = "InTransit asset class " + Guid.NewGuid(),
                DeviceTypeId = new SdmObjectReference<DeviceType>(deviceType.Identifier),
                State = SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum.Active,
                Height = 1,
                Width = 1,
                Depth = 1,
                HeightU = 1,
                Weight = 1,
            });
        }

        private Asset CreateInTransit(string destinationRoom, string locationRoom = null)
        {
            var asset = new Asset
            {
                Name = "InTransit asset " + Guid.NewGuid(),
                AssetID = Guid.NewGuid().ToString(),
                AssetClassId = new SdmObjectReference<AssetClass>(_assetClass.Identifier),
                State = State.InTransit,
                InstallationUserId = new PnoObjectReference<Person>(Guid.NewGuid()),
                InstallationDate = DateTime.UtcNow,
            };

            if (destinationRoom != null)
            {
                asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(destinationRoom);
            }

            // Raw repository when no destination: the validated one refuses to create such an In Transit asset.
            var created = destinationRoom != null
                ? Repo.Create(asset)
                : new AssetDomRepository(_helper.Connection).Create(asset);

            if (locationRoom != null)
            {
                // Raw repository: Location cannot be edited while In Transit, this seeds the "origin" location.
                created.Location.RoomId = new SdmObjectReference<Room>(locationRoom);
                new AssetDomRepository(_helper.Connection).Update(new[] { created });
                created = Read(created.Identifier);
            }

            return created;
        }

        private Asset Read(string identifier)
        {
            return Repo.Read(AssetExposers.Identifier.Equal(identifier)).Single();
        }

        private string NewRoom()
        {
            var facility = _helper.FacilityManagement;
            return facility.Rooms.Create(facility.AttachFloor(new Room
            {
                Identifier = Guid.NewGuid().ToString(),
                RoomId = $"ROOM-{Guid.NewGuid()}",
                Name = "Room",
            })).Identifier;
        }

        private Asset CreateAvailable()
        {
            return Repo.Create(new Asset
            {
                Name = "Entry asset " + Guid.NewGuid(),
                AssetID = Guid.NewGuid().ToString(),
                AssetClassId = new SdmObjectReference<AssetClass>(_assetClass.Identifier),
                State = State.Available,
            });
        }

        [TestMethod]
        public void Entry_ValidDestination_IsSavedWithoutOtherPendingEdits()
        {
            var asset = CreateAvailable();
            var origin = NewRoom();
            asset.Location.RoomId = new SdmObjectReference<Room>(origin);
            asset = Repo.Update(asset);
            var originalName = asset.Name;
            var room = NewRoom();
            asset.Name = "unsaved name";
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(room);

            var result = Repo.TransitionTo(asset, State.InTransit);

            result.State.Should().Be(State.InTransit);
            result.DestinationLocation.RoomId.Identifier.Should().Be(room);
            result.Name.Should().Be("unsaved name");
            result.GetChanges().Should().Contain(c => c.FieldName == "Name");
            result.DestinationLocation.Changed.Should().BeFalse();
            result.SaveFlags.Should().Be(AssetSaveFlags.None);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.DestinationLocation.RoomId.Identifier.Should().Be(room);
            persisted.Location.RoomId.Identifier.Should().Be(origin);
            persisted.Name.Should().Be(originalName);
        }

        [TestMethod]
        public void Entry_EmptyDestination_FailsBeforeTransition()
        {
            var asset = CreateAvailable();
            Action act = () => Repo.TransitionTo(asset, State.InTransit);

            var error = act.Should().Throw<AssetTransitionValidationException>().Which;
            error.ValidationResult.GetFailReason(Skyline.DataMiner.SDM.AssetManagement.Common.Validation.AssetValidationHandler.AssetValidationField.DestinationLocation)
                .Should().NotBeNullOrEmpty();
            Read(asset.Identifier).State.Should().Be(State.Available);
        }

        [TestMethod]
        public void Entry_InvalidDestination_FailsBeforeTransitionAndPreservesEdits()
        {
            var asset = CreateAvailable();
            var missing = Guid.NewGuid().ToString();
            AssetDomRepositoryExtensions.MarkStateChange(asset, State.NotAvailable);
            asset.Name = "unsaved name";
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(missing);
            var destination = asset.DestinationLocation;
            var stateIsSet = asset.StateField.IsSet;
            var rackIsSet = asset.DestinationLocation.RackIdField.IsSet;
            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();

            var repo = Intercept(
                new Fault("TransitionToInternal", _ => true),
                new Fault("Update", _ => true));
            Action act = () => repo.TransitionTo(asset, State.InTransit);

            act.Should().Throw<AssetTransitionValidationException>().WithMessage("*does not exist*");
            asset.State.Should().Be(State.Available);
            asset.StateField.IsSet.Should().Be(stateIsSet);
            asset.StateField.Changed.Should().BeTrue();
            asset.Name.Should().Be("unsaved name");
            asset.DestinationLocation.Should().BeSameAs(destination);
            asset.DestinationLocation.RoomId.Identifier.Should().Be(missing);
            asset.DestinationLocation.RackIdField.IsSet.Should().Be(rackIsSet);
            asset.SaveFlags.Should().Be(AssetSaveFlags.None);
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            Read(asset.Identifier).State.Should().Be(State.Available);
        }

        [TestMethod]
        public void Entry_IncompleteRackDestination_FailsBeforeTransition()
        {
            var asset = CreateAvailable();
            asset.DestinationLocation.RackId = new SdmObjectReference<Rack>(Guid.NewGuid().ToString());

            Action act = () => Repo.TransitionTo(asset, State.InTransit);

            act.Should().Throw<AssetTransitionValidationException>().WithMessage("*Rack Position must be set*");
            Read(asset.Identifier).State.Should().Be(State.Available);
        }

        [TestMethod]
        public void Entry_TransitionAndUpdate_SavesOtherPendingEdits()
        {
            var asset = CreateAvailable();
            asset.Name = "updated name";
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(NewRoom());

            var result = Repo.TransitionAndUpdate(asset, State.InTransit);

            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.Name.Should().Be("updated name");
            persisted.DestinationLocation.RoomId.Should().Be(result.DestinationLocation.RoomId);
        }

        [TestMethod]
        public void Entry_UpdateAndTransitionTo_SavesOtherEditsBeforeTransition()
        {
            var asset = CreateAvailable();
            var origin = NewRoom();
            var destination = NewRoom();
            asset.Name = "updated name";
            asset.Location.RoomId = new SdmObjectReference<Room>(origin);
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(destination);

            var result = Repo.UpdateAndTransitionTo(asset, State.InTransit);

            result.State.Should().Be(State.InTransit);
            result.GetChanges().Should().Contain(c => c.FieldName == nameof(Asset.State));
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.Name.Should().Be("updated name");
            persisted.Location.RoomId.Identifier.Should().Be(origin);
            persisted.DestinationLocation.RoomId.Identifier.Should().Be(destination);
        }

        [TestMethod]
        public void Entry_UpdateAndTransitionTo_FromNotAvailable_SavesDestination()
        {
            var asset = Repo.TransitionTo(CreateAvailable(), State.NotAvailable);
            var destination = NewRoom();
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(destination);

            var result = Repo.UpdateAndTransitionTo(asset, State.InTransit);

            result.State.Should().Be(State.InTransit);
            Read(asset.Identifier).DestinationLocation.RoomId.Identifier.Should().Be(destination);
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void Entry_UpdateAndTransitionTo_InvalidDestination_LeavesOtherUpdatePersisted(bool missingReference)
        {
            var asset = CreateAvailable();
            var destination = missingReference ? Guid.NewGuid().ToString() : null;
            asset.Name = "updated name";
            if (destination != null)
            {
                asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(destination);
            }

            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();
            var rackIsSet = asset.DestinationLocation.RackIdField.IsSet;
            Action act = () => Repo.UpdateAndTransitionTo(asset, State.InTransit);

            act.Should().Throw<AssetTransitionValidationException>();
            asset.DestinationLocation.RackIdField.IsSet.Should().Be(rackIsSet);
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.Available);
            persisted.Name.Should().Be("updated name");
            persisted.DestinationLocation.IsEmpty.Should().BeTrue();
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void Entry_UpdateAndTransitionTo_UpdateFailure_RestoresDestinationTracking(bool afterCommit)
        {
            var asset = CreateAvailable();
            var originalName = asset.Name;
            asset.Name = "unsaved name";
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(NewRoom());
            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();
            var destination = asset.DestinationLocation;
            var rackIsSet = destination.RackIdField.IsSet;
            var repo = Intercept(new Fault("Update", a => a.State == State.Available, afterCommit));

            Action act = () => repo.UpdateAndTransitionTo(asset, State.InTransit);

            act.Should().Throw<InvalidOperationException>().WithMessage("*Injected failure*");
            asset.DestinationLocation.Should().BeSameAs(destination);
            destination.RackIdField.IsSet.Should().Be(rackIsSet);
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.Available);
            persisted.Name.Should().Be(afterCommit ? "unsaved name" : originalName);
        }

        [TestMethod]
        public void Entry_UpdateAndTransitionTo_BlockedTransition_DoesNotUpdate()
        {
            var asset = CreateAvailable();
            var originalName = asset.Name;
            asset.Name = "unsaved name";
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(NewRoom());
            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();
            var repo = Intercept(new Fault("EnsureTransitionAllowedInternal", _ => true));

            Action act = () => repo.UpdateAndTransitionTo(asset, State.InTransit);

            act.Should().Throw<InvalidOperationException>().WithMessage("*Injected failure*");
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.Available);
            persisted.Name.Should().Be(originalName);
        }

        [TestMethod]
        public void Entry_UpdateAndTransitionTo_TransitionFailure_LeavesOtherUpdatePersisted()
        {
            var asset = CreateAvailable();
            asset.Name = "updated name";
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(NewRoom());
            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();
            var repo = Intercept(new Fault("TransitionToInternal", _ => true));

            Action act = () => repo.UpdateAndTransitionTo(asset, State.InTransit);

            act.Should().Throw<InvalidOperationException>().WithMessage("*Injected failure*");
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.Available);
            persisted.Name.Should().Be("updated name");
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void Entry_UpdateAndTransitionTo_DestinationSaveFailure_ReportsUncertainOutcome(bool afterCommit)
        {
            var asset = CreateAvailable();
            var destination = NewRoom();
            asset.Name = "updated name";
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(destination);
            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();
            var repo = Intercept(new Fault("Update", a => a.State == State.InTransit, afterCommit));

            Action act = () => repo.UpdateAndTransitionTo(asset, State.InTransit);

            act.Should().Throw<InvalidOperationException>().WithMessage("*could not be confirmed*");
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.Name.Should().Be("updated name");
            if (afterCommit)
            {
                persisted.DestinationLocation.RoomId.Identifier.Should().Be(destination);
            }
        }

        [TestMethod]
        public void Entry_DestinationSaveFailure_ReportsPersistedTransition()
        {
            var asset = CreateAvailable();
            var room = NewRoom();
            asset.Name = "unsaved name";
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(room);
            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();
            var repo = Intercept(new Fault("Update", a => a.State == State.InTransit));

            Action act = () => repo.TransitionTo(asset, State.InTransit);

            act.Should().Throw<InvalidOperationException>().WithMessage("*entered 'In Transit'*saving*could not be confirmed*");
            asset.State.Should().Be(State.Available);
            asset.Name.Should().Be("unsaved name");
            asset.DestinationLocation.RoomId.Identifier.Should().Be(room);
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            Read(asset.Identifier).State.Should().Be(State.InTransit);
        }

        [TestMethod]
        public void Entry_SaveThrowsAfterCommit_ReportsUncertainDestination()
        {
            var asset = CreateAvailable();
            var room = NewRoom();
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(room);
            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();
            var repo = Intercept(new Fault("Update", a => a.State == State.InTransit, afterProceeding: true));

            Action act = () => repo.TransitionTo(asset, State.InTransit);

            act.Should().Throw<InvalidOperationException>().WithMessage("*could not be confirmed*");
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.DestinationLocation.RoomId.Identifier.Should().Be(room);
        }

        [TestMethod]
        public void Entry_TransitionFailure_PreservesPendingDestination()
        {
            var asset = CreateAvailable();
            var room = NewRoom();
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(room);
            var repo = Intercept(new Fault("TransitionToInternal", _ => true));

            Action act = () => repo.TransitionTo(asset, State.InTransit);

            act.Should().Throw<InvalidOperationException>().WithMessage("*Injected failure*");
            asset.State.Should().Be(State.Available);
            asset.DestinationLocation.RoomId.Identifier.Should().Be(room);
            asset.DestinationLocation.Changed.Should().BeTrue();
            Read(asset.Identifier).State.Should().Be(State.Available);
        }

        [DataTestMethod]
        [DataRow(State.Available)]
        [DataRow(State.BuildPlanReady)]
        [DataRow(State.Installed)]
        [DataRow(State.InPlanning)]
        [DataRow(State.InRepair)]
        [DataRow(State.InService)]
        public void Exit_MovesDestinationIntoLocation(State target)
        {
            var destination = NewRoom();
            var asset = CreateInTransit(destination, NewRoom());

            var result = Repo.TransitionTo(asset, target);

            foreach (var persisted in new[] { result, Read(asset.Identifier) })
            {
                persisted.State.Should().Be(target);
                persisted.Location.RoomId.Identifier.Should().Be(destination);
                persisted.DestinationLocation.IsEmpty.Should().BeTrue();
            }

            result.SaveFlags.Should().Be(AssetSaveFlags.None);
        }

        [DataTestMethod]
        [DataRow(State.Available)]
        [DataRow(State.Installed)]
        [DataRow(State.Disposed)]
        public void Exit_PreflightValidatesFinalStateWithUnchangedDestinationAsLocation(State target)
        {
            var destination = NewRoom();
            var asset = CreateInTransit(destination, destination);
            var validatedState = State.InTransit;
            string validatedRoom = null;
            var locationChanged = false;
            var destinationEmpty = false;
            var validationFlags = AssetSaveFlags.None;
            var repo = Intercept(new Fault("EnsureAssetUpdateValidInternal", candidate =>
            {
                validatedState = candidate.State;
                validatedRoom = candidate.Location.RoomId.Identifier;
                locationChanged = candidate.Location.RoomIdField.Changed;
                destinationEmpty = candidate.DestinationLocation.IsEmpty;
                validationFlags = candidate.SaveFlags;
                return false;
            }));

            var result = repo.TransitionTo(asset, target);

            validatedState.Should().Be(target);
            validatedRoom.Should().Be(destination);
            locationChanged.Should().BeFalse();
            destinationEmpty.Should().BeTrue();
            validationFlags.Should().Be(AssetSaveFlags.SkipLocationEditGuard | AssetSaveFlags.ForceActualLocationValidation);
            result.State.Should().Be(target);
        }

        [TestMethod]
        public void Exit_ToNotAvailable_WipesLocationAndDestination()
        {
            var asset = CreateInTransit(NewRoom(), NewRoom());

            var result = Repo.TransitionTo(asset, State.NotAvailable);

            var persisted = Read(asset.Identifier);
            result.State.Should().Be(State.NotAvailable);
            persisted.State.Should().Be(State.NotAvailable);
            persisted.Location.IsEmpty.Should().BeTrue();
            persisted.DestinationLocation.IsEmpty.Should().BeTrue();
        }

        [TestMethod]
        public void Exit_ToDisposed_SavesLocationBeforeTransition()
        {
            var destination = NewRoom();
            var asset = CreateInTransit(destination, NewRoom());

            Repo.TransitionTo(asset, State.Disposed);

            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.Disposed);
            persisted.Location.RoomId.Identifier.Should().Be(destination);
            persisted.DestinationLocation.IsEmpty.Should().BeTrue();
        }

        [TestMethod]
        public void Exit_WithoutDestination_ToNonNotAvailable_ThrowsAndWritesNothing()
        {
            var asset = CreateInTransit(destinationRoom: null);
            asset.DestinationLocation.IsEmpty.Should().BeTrue();

            Action act = () => Repo.TransitionTo(asset, State.Available);

            act.Should().Throw<AssetTransitionValidationException>();
            Read(asset.Identifier).State.Should().Be(State.InTransit);
        }

        [DataTestMethod]
        [DataRow(State.Available)]
        [DataRow(State.Installed)]
        [DataRow(State.Disposed)]
        [DataRow(State.NotAvailable)]
        public void Exit_WithPendingLocationEdits_UsesDestinationAndDiscardsLocation(State target)
        {
            var asset = CreateInTransit(NewRoom(), NewRoom());
            var originalName = asset.Name;
            var destination = NewRoom();
            asset.Location.RoomId = new SdmObjectReference<Room>(NewRoom());
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(destination);
            asset.Name = "unsaved name";

            var result = Repo.TransitionTo(asset, target);

            result.State.Should().Be(target);
            result.Name.Should().Be("unsaved name");
            result.GetChanges().Should().Contain(c => c.FieldName == "Name");
            result.Location.Changed.Should().BeFalse();
            result.DestinationLocation.Changed.Should().BeFalse();
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(target);
            persisted.Name.Should().Be(originalName);
            persisted.DestinationLocation.IsEmpty.Should().BeTrue();
            if (target == State.NotAvailable)
            {
                result.Location.IsEmpty.Should().BeTrue();
                persisted.Location.IsEmpty.Should().BeTrue();
            }
            else
            {
                result.Location.RoomId.Identifier.Should().Be(destination);
                persisted.Location.RoomId.Identifier.Should().Be(destination);
            }
        }

        [TestMethod]
        public void Exit_WithOnlyPendingLocationEdit_UsesSavedDestination()
        {
            var destination = NewRoom();
            var asset = CreateInTransit(destination, NewRoom());
            asset.Location.RoomId = new SdmObjectReference<Room>(NewRoom());

            var result = Repo.TransitionTo(asset, State.Available);

            result.Location.RoomId.Identifier.Should().Be(destination);
            result.Location.Changed.Should().BeFalse();
            result.DestinationLocation.IsEmpty.Should().BeTrue();
        }

        [TestMethod]
        public void Exit_WithPendingDestinationCleared_FailsAndPreservesEdits()
        {
            var destination = NewRoom();
            var asset = CreateInTransit(destination, NewRoom());
            asset.DestinationLocation.RoomId = default;
            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();

            Action act = () => Repo.TransitionTo(asset, State.Available);

            act.Should().Throw<AssetTransitionValidationException>();
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.DestinationLocation.RoomId.Identifier.Should().Be(destination);
        }

        [TestMethod]
        public void Exit_ToNotAvailable_DiscardsInvalidPendingDestination()
        {
            var asset = CreateInTransit(NewRoom(), NewRoom());
            asset.Location.RoomId = new SdmObjectReference<Room>(NewRoom());
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(Guid.NewGuid().ToString());

            var result = Repo.TransitionTo(asset, State.NotAvailable);

            result.Location.IsEmpty.Should().BeTrue();
            result.DestinationLocation.IsEmpty.Should().BeTrue();
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.NotAvailable);
            persisted.Location.IsEmpty.Should().BeTrue();
            persisted.DestinationLocation.IsEmpty.Should().BeTrue();
        }

        [TestMethod]
        public void Exit_WithInvalidPendingDestination_PreservesAllPendingEdits()
        {
            var origin = NewRoom();
            var destination = NewRoom();
            var asset = CreateInTransit(destination, origin);
            AssetDomRepositoryExtensions.MarkStateChange(asset, State.Available);
            asset.Location.RoomId = new SdmObjectReference<Room>(NewRoom());
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(Guid.NewGuid().ToString());
            asset.Name = "unsaved name";
            var stateIsSet = asset.StateField.IsSet;
            var locationRackIsSet = asset.Location.RackIdField.IsSet;
            var destinationRackIsSet = asset.DestinationLocation.RackIdField.IsSet;
            var location = asset.Location;
            var destinationLocation = asset.DestinationLocation;
            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();
            var repo = Intercept(
                new Fault("TransitionToInternal", _ => true),
                new Fault("Update", _ => true));

            Action act = () => repo.TransitionTo(asset, State.Available);

            act.Should().Throw<AssetTransitionValidationException>();
            asset.State.Should().Be(State.InTransit);
            asset.StateField.IsSet.Should().Be(stateIsSet);
            asset.StateField.Changed.Should().BeTrue();
            asset.Location.Should().BeSameAs(location);
            asset.DestinationLocation.Should().BeSameAs(destinationLocation);
            asset.Location.RackIdField.IsSet.Should().Be(locationRackIsSet);
            asset.DestinationLocation.RackIdField.IsSet.Should().Be(destinationRackIsSet);
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.Location.RoomId.Identifier.Should().Be(origin);
            persisted.DestinationLocation.RoomId.Identifier.Should().Be(destination);
        }

        [TestMethod]
        public void Exit_WithUnchangedInvalidDestination_FailsBeforeAnyWrite()
        {
            var missingRoom = Guid.NewGuid().ToString();
            var asset = new Asset
            {
                Name = "InTransit asset with missing destination",
                AssetID = Guid.NewGuid().ToString(),
                AssetClassId = new SdmObjectReference<AssetClass>(_assetClass.Identifier),
                State = State.InTransit,
                DestinationLocation = { RoomId = new SdmObjectReference<Room>(missingRoom) },
            };
            asset = new AssetDomRepository(_helper.Connection).Create(asset);
            asset.DestinationLocation.Changed.Should().BeFalse();
            var repo = Intercept(
                new Fault("TransitionToInternal", _ => true),
                new Fault("Update", _ => true));

            Action act = () => repo.TransitionTo(asset, State.Available);

            act.Should().Throw<AssetTransitionValidationException>().WithMessage("*does not exist*");
            asset.DestinationLocation.RoomId.Identifier.Should().Be(missingRoom);
            asset.DestinationLocation.Changed.Should().BeFalse();
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.DestinationLocation.RoomId.Identifier.Should().Be(missingRoom);
        }

        [TestMethod]
        public void Exit_ToInstalled_RechecksActualLocationReferenceDuringSave()
        {
            var destination = NewRoom();
            var room = _helper.FacilityManagement.Rooms.Read(RoomExposers.Identifier.Equal(destination)).Single();
            var asset = CreateInTransit(destination, NewRoom());
            var deleted = false;
            var repo = Intercept(new Fault("Update", _ =>
            {
                if (!deleted)
                {
                    deleted = true;
                    _helper.FacilityManagement.Rooms.Delete(room);
                }

                return false;
            }));

            Action act = () => repo.TransitionTo(asset, State.Installed);

            act.Should().Throw<Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Exceptions.ValidationException>()
                .WithMessage("*does not exist*");
            Read(asset.Identifier).State.Should().Be(State.InTransit);
        }

        [TestMethod]
        public void Exit_WithPendingLocations_WhenTransitionFails_RestoresOriginalLocationsAndEdits()
        {
            var origin = NewRoom();
            var savedDestination = NewRoom();
            var asset = CreateInTransit(savedDestination, origin);
            asset.Location.RoomId = new SdmObjectReference<Room>(NewRoom());
            var proposedDestination = NewRoom();
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(proposedDestination);
            asset.Name = "unsaved name";
            var locationRackIsSet = asset.Location.RackIdField.IsSet;
            var destinationRackIsSet = asset.DestinationLocation.RackIdField.IsSet;
            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();
            var repo = Intercept(new Fault("TransitionToInternal", a => a.State == State.InTransit && a.Location.RoomId.Identifier == proposedDestination));

            Action act = () => repo.TransitionTo(asset, State.Disposed);

            act.Should().Throw<InvalidOperationException>().WithMessage("*restored to 'InTransit'*");
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            asset.Location.RackIdField.IsSet.Should().Be(locationRackIsSet);
            asset.DestinationLocation.RackIdField.IsSet.Should().Be(destinationRackIsSet);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.Location.RoomId.Identifier.Should().Be(origin);
            persisted.DestinationLocation.RoomId.Identifier.Should().Be(savedDestination);
        }

        [TestMethod]
        public void TransitionAndUpdate_FromInTransit_SavesOtherEditsAndDiscardsPendingLocation()
        {
            var asset = CreateInTransit(NewRoom(), NewRoom());
            var destination = NewRoom();
            asset.Location.RoomId = new SdmObjectReference<Room>(NewRoom());
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(destination);
            asset.Name = "updated name";

            var result = Repo.TransitionAndUpdate(asset, State.Available);

            result.Location.RoomId.Identifier.Should().Be(destination);
            var persisted = Read(asset.Identifier);
            persisted.Name.Should().Be("updated name");
            persisted.Location.RoomId.Identifier.Should().Be(destination);
            persisted.DestinationLocation.IsEmpty.Should().BeTrue();
        }

        [TestMethod]
        public void Exit_DoesNotLeakGuardBypass_PlainLocationUpdateStillRejected()
        {
            var asset = CreateInTransit(NewRoom());
            var installed = Repo.TransitionTo(asset, State.Installed);
            installed.Location.RoomId = new SdmObjectReference<Room>(NewRoom());

            Action act = () => Repo.Update(installed);

            act.Should().Throw<Exception>().WithMessage("*Cannot change Location*");
        }

        [TestMethod]
        public void UpdateAndTransitionTo_FromInTransit_UsesTheUpdatedDestination()
        {
            var asset = CreateInTransit(NewRoom(), NewRoom());
            var newDestination = NewRoom();
            asset.Location.RoomId = new SdmObjectReference<Room>(NewRoom());
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(newDestination);
            asset.Name = "updated name";

            var result = Repo.UpdateAndTransitionTo(asset, State.Available);

            result.State.Should().Be(State.Available);
            var persisted = Read(asset.Identifier);
            persisted.Name.Should().Be("updated name");
            persisted.Location.RoomId.Identifier.Should().Be(newDestination);
            persisted.DestinationLocation.IsEmpty.Should().BeTrue();
        }

        [TestMethod]
        public void UpdateAndTransitionTo_FromInTransit_RechecksTransitionAfterUpdate()
        {
            var asset = CreateInTransit(NewRoom(), NewRoom());
            var newDestination = NewRoom();
            asset.Location.RoomId = new SdmObjectReference<Room>(NewRoom());
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(newDestination);
            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();
            var checks = 0;
            var repo = Intercept(new Fault("EnsureTransitionAllowedInternal", _ => ++checks == 2));

            Action act = () => repo.UpdateAndTransitionTo(asset, State.Available);

            act.Should().Throw<InvalidOperationException>().WithMessage("*Injected failure*");
            checks.Should().Be(2);
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.DestinationLocation.RoomId.Identifier.Should().Be(newDestination);
        }

        [TestMethod]
        public void UpdateAndTransitionTo_UpdateFailure_PreservesPendingEdits()
        {
            var origin = NewRoom();
            var savedDestination = NewRoom();
            var asset = CreateInTransit(savedDestination, origin);
            asset.Location.RoomId = new SdmObjectReference<Room>(NewRoom());
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(NewRoom());
            asset.Name = "unsaved name";
            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();
            var repo = Intercept(new Fault("Update", _ => true));

            Action act = () => repo.UpdateAndTransitionTo(asset, State.Available);

            act.Should().Throw<InvalidOperationException>().WithMessage("*Injected failure*");
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.Location.RoomId.Identifier.Should().Be(origin);
            persisted.DestinationLocation.RoomId.Identifier.Should().Be(savedDestination);
        }

        [TestMethod]
        public void UpdateAndTransitionTo_NotAvailable_StillValidatesDestinationBeforeExit()
        {
            var destination = NewRoom();
            var asset = CreateInTransit(destination, NewRoom());
            asset.Location.RoomId = new SdmObjectReference<Room>(NewRoom());
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(Guid.NewGuid().ToString());
            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();

            Action act = () => Repo.UpdateAndTransitionTo(asset, State.NotAvailable);

            act.Should().Throw<Exception>().WithMessage("*does not exist*");
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.DestinationLocation.RoomId.Identifier.Should().Be(destination);
        }

        [TestMethod]
        public void UpdateAndTransitionTo_ExitFailure_RestoresPendingLocationAndUpdatedDestination()
        {
            var origin = NewRoom();
            var asset = CreateInTransit(NewRoom(), origin);
            var newDestination = NewRoom();
            asset.Location.RoomId = new SdmObjectReference<Room>(NewRoom());
            asset.DestinationLocation.RoomId = new SdmObjectReference<Room>(newDestination);
            var changes = SdmChangeTracking.GetFieldChanges(asset).ToArray();
            var repo = Intercept(new Fault("TransitionToInternal", a => a.State == State.InTransit && a.Location.RoomId.Identifier == newDestination));

            Action act = () => repo.UpdateAndTransitionTo(asset, State.Disposed);

            act.Should().Throw<InvalidOperationException>().WithMessage("*restored to 'InTransit'*");
            SdmChangeTracking.GetFieldChanges(asset).Should().BeEquivalentTo(changes);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.Location.RoomId.Identifier.Should().Be(origin);
            persisted.DestinationLocation.RoomId.Identifier.Should().Be(newDestination);
        }

        [TestMethod]
        public void SaveFlags_SkipLocationEditGuard_OnlyAffectsTheLocationGuard()
        {
            var asset = CreateInTransit(NewRoom());
            asset.Location.RoomId = new SdmObjectReference<Room>(NewRoom());

            Action withoutFlag = () => Repo.EnsureAssetUpdateValidInternal(asset);
            withoutFlag.Should().Throw<AssetTransitionValidationException>().WithMessage("*Cannot change Location*");

            asset.SaveFlags = AssetSaveFlags.SkipLocationEditGuard;
            Action withFlag = () => Repo.EnsureAssetUpdateValidInternal(asset);
            withFlag.Should().NotThrow();

            // Destination is still required unless its own flag is set.
            var noDestination = new Asset
            {
                Name = "No destination",
                AssetID = Guid.NewGuid().ToString(),
                AssetClassId = new SdmObjectReference<AssetClass>(_assetClass.Identifier),
                State = State.InTransit,
            };
            Action withoutDestination = () => Repo.EnsureAssetUpdateValidInternal(noDestination);
            withoutDestination.Should().Throw<AssetTransitionValidationException>();
            noDestination.SaveFlags = AssetSaveFlags.SkipDestinationRequired;
            withoutDestination.Should().NotThrow();
        }

        [TestMethod]
        public void Exit_ToDisposed_WhenTransitionFails_RestoresLocationSnapshot()
        {
            var origin = NewRoom();
            var destination = NewRoom();
            var asset = CreateInTransit(destination, origin);
            var repo = Intercept(new Fault("TransitionToInternal", a => a.State == State.InTransit && a.Location.RoomId.Identifier == destination));

            Action act = () => repo.TransitionTo(asset, State.Disposed);

            act.Should().Throw<InvalidOperationException>().WithMessage("*restored to 'InTransit'*");
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.Location.RoomId.Identifier.Should().Be(origin);
            persisted.DestinationLocation.RoomId.Identifier.Should().Be(destination);
        }

        [DataTestMethod]
        [DataRow(State.Installed)]
        [DataRow(State.InService)]
        [DataRow(State.Disposed)]
        public void Exit_ToLocationLockedState_SavesLocationBeforeTransitionAndOnlyOnce(State target)
        {
            var destination = NewRoom();
            var asset = CreateInTransit(destination, NewRoom());
            var calls = new List<string>();
            var repo = Intercept(
                new Fault("Update", a => Record(calls, "Update", a)),
                new Fault("TransitionToInternal", a => Record(calls, "Transition", a)));

            repo.TransitionTo(asset, target);

            calls[0].Should().Be($"Update:{State.InTransit}:{destination}:{AssetSaveFlags.SkipLocationEditGuard | AssetSaveFlags.SkipDestinationRequired | AssetSaveFlags.ForceActualLocationValidation}");
            calls[1].Should().StartWith("Transition:" + State.InTransit);
            calls.Count(c => c.StartsWith("Update")).Should().Be(1);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(target);
            persisted.Location.RoomId.Identifier.Should().Be(destination);
            persisted.DestinationLocation.IsEmpty.Should().BeTrue();
        }

        private static bool Record(List<string> calls, string method, Asset asset)
        {
            calls.Add($"{method}:{asset.State}:{asset.Location.RoomId.Identifier}:{asset.SaveFlags}");
            return false;
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void Exit_WhenLocationSaveFails_RestoresOriginalLocations(bool afterCommit)
        {
            var origin = NewRoom();
            var destination = NewRoom();
            var asset = CreateInTransit(destination, origin);
            var transitionAttempts = 0;
            var repo = Intercept(
                new Fault("Update", a => a.State == State.InTransit
                    && a.DestinationLocation.IsEmpty
                    && a.SaveFlags.HasFlag(AssetSaveFlags.SkipDestinationRequired), afterProceeding: afterCommit),
                new Fault("TransitionToInternal", _ =>
                {
                    transitionAttempts++;
                    return false;
                }));

            Action act = () => repo.TransitionTo(asset, State.Available);

            act.Should().Throw<InvalidOperationException>().WithMessage(afterCommit
                ? "*restored to 'InTransit'*"
                : "Injected failure in Update");
            transitionAttempts.Should().Be(0);
            asset.Location.RoomId.Identifier.Should().Be(origin);
            asset.DestinationLocation.RoomId.Identifier.Should().Be(destination);
            asset.SaveFlags.Should().Be(AssetSaveFlags.None);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.Location.RoomId.Identifier.Should().Be(origin);
            persisted.DestinationLocation.RoomId.Identifier.Should().Be(destination);
        }

        [TestMethod]
        public void Exit_WhenMultiHopFailsAfterCommit_CompensatesBackToInTransit()
        {
            var destination = NewRoom();
            var origin = NewRoom();
            var asset = CreateInTransit(destination, origin);
            var repo = Intercept(new Fault("TransitionToInternal", a => a.State == State.InTransit, afterProceeding: true));

            Action act = () => repo.TransitionTo(asset, State.InService);

            act.Should().Throw<InvalidOperationException>().WithMessage("*restored to 'InTransit'*");
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.InTransit);
            persisted.Location.RoomId.Identifier.Should().Be(origin);
            persisted.DestinationLocation.RoomId.Identifier.Should().Be(destination);
        }

        [TestMethod]
        public void Exit_WhenCompensationAlsoFails_ThrowsAggregateNamingReachedState()
        {
            var origin = NewRoom();
            var destination = NewRoom();
            var asset = CreateInTransit(destination, origin);
            var repo = Intercept(
                new Fault("TransitionToInternal", a => a.State == State.InTransit, afterProceeding: true),
                new Fault("TransitionToInternal", a => a.State == State.Available));

            Action act = () => repo.TransitionTo(asset, State.Available);

            var exception = act.Should().Throw<AggregateException>().Which;
            exception.Message.Should().Contain("'Available'");
            exception.InnerExceptions.Should().HaveCount(2);
            asset.Location.RoomId.Identifier.Should().Be(origin);
            asset.DestinationLocation.RoomId.Identifier.Should().Be(destination);
            asset.SaveFlags.Should().Be(AssetSaveFlags.None);
            var persisted = Read(asset.Identifier);
            persisted.State.Should().Be(State.Available);
            persisted.Location.RoomId.Identifier.Should().Be(destination);
            persisted.DestinationLocation.IsEmpty.Should().BeTrue();
        }

        private sealed class Fault
        {
            public Fault(string method, Func<Asset, bool> when, bool afterProceeding = false)
            {
                Method = method;
                When = when;
                AfterProceeding = afterProceeding;
            }

            public string Method { get; }

            public Func<Asset, bool> When { get; }

            public bool AfterProceeding { get; }
        }

        private sealed class FaultInterceptor : IInterceptor
        {
            private readonly List<Fault> _faults;

            public FaultInterceptor(IEnumerable<Fault> faults)
            {
                _faults = faults.ToList();
            }

            public void Intercept(IInvocation invocation)
            {
                var asset = invocation.Arguments.OfType<Asset>().FirstOrDefault()
                    ?? (invocation.Arguments.FirstOrDefault() as IEnumerable<Asset>)?.FirstOrDefault();

                var fault = asset == null
                    ? null
                    : _faults.FirstOrDefault(f => f.Method == invocation.Method.Name && f.When(asset));

                if (fault == null)
                {
                    invocation.Proceed();
                    return;
                }

                if (fault.AfterProceeding)
                {
                    invocation.Proceed();
                }

                throw new InvalidOperationException("Injected failure in " + fault.Method);
            }
        }

        private IAssetRepository Intercept(params Fault[] faults)
        {
            return new ProxyGenerator().CreateInterfaceProxyWithTarget(Repo, new FaultInterceptor(faults));
        }
    }
}
