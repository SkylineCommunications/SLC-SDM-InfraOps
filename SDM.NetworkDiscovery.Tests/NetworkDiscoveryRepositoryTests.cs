namespace SDM.NetworkDiscovery.Tests
{
	using FluentAssertions;

	using Microsoft.VisualStudio.TestTools.UnitTesting;

	using SharedMappers.DomIds;

	using Skyline.DataMiner.Net.Messages.SLDataGateway;
	using Skyline.DataMiner.SDM.NetworkDiscovery.Extensions;
	using Skyline.DataMiner.SDM.NetworkDiscovery.Helpers;
	using Skyline.DataMiner.SDM.NetworkDiscovery.Models;

	using States = SharedMappers.DomIds.InfraopsNetworkDiscovery.Enums;

	[TestClass]
	public class NetworkDiscoveryRepositoryTests
	{
		private INetworkDiscoveryApiHelper _helper = null!;

		[TestInitialize]
		public void Initialize()
		{
			_helper = ConnectionHelper.CreateHelper();
		}

		internal static DiscoveryScan Scan(Guid id, string state, DateTime? startedAt = null)
		{
			return new DiscoveryScan { Id = id, Name = "scan", Range = "10.0.0.0/30", State = state, StartedAt = startedAt };
		}

		internal static DiscoveredDevice Device(Guid scanId, int last, string reviewState = States.ReviewState.New)
		{
			return new DiscoveredDevice
			{
				Id = Guid.NewGuid(),
				ScanId = scanId,
				Ip = "10.0.0." + last,
				IpSortKey = 167772160 + last,
				Hostname = "host-" + (100 - last),
				ReviewState = reviewState,
			};
		}

		[TestMethod]
		public void Scan_RoundTripsEveryField()
		{
			var started = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
			var scan = new DiscoveryScan
			{
				Id = Guid.NewGuid(),
				Name = "n",
				Range = "10.0.0.0/24",
				TcpPorts = "22,443",
				SnmpCredentialReference = "cred",
				State = States.ScanState.Running,
				StartedAt = started,
				FinishedAt = started.AddMinutes(1),
				Requested = 254,
				Scanned = 10,
				Responding = 4,
				New = 3,
				Known = 1,
				LastProgressAt = started.AddSeconds(30),
				BatchClaimedAt = started.AddSeconds(20),
				ResumeCursor = "10.0.0.11",
				Error = "e",
			};

			_helper.DiscoveryScans.Save(scan);
			var read = _helper.DiscoveryScans.Get(scan.Id);

			read.Should().BeEquivalentTo(scan, o => o
				.Including(s => s.Id).Including(s => s.Name).Including(s => s.Range).Including(s => s.TcpPorts)
				.Including(s => s.SnmpCredentialReference).Including(s => s.State).Including(s => s.StartedAt)
				.Including(s => s.FinishedAt).Including(s => s.Requested).Including(s => s.Scanned)
				.Including(s => s.Responding).Including(s => s.New).Including(s => s.Known)
				.Including(s => s.LastProgressAt).Including(s => s.BatchClaimedAt).Including(s => s.ResumeCursor)
				.Including(s => s.Error));
			read.StartedAt!.Value.Kind.Should().Be(DateTimeKind.Utc);
		}

		[TestMethod]
		public void Device_RoundTripsEveryField()
		{
			var device = new DiscoveredDevice
			{
				Id = Guid.NewGuid(),
				ScanId = Guid.NewGuid(),
				Ip = "10.0.0.5",
				IpSortKey = 167772165,
				Hostname = "h",
				Vendor = "v",
				Model = "m",
				Serial = "s",
				Firmware = "f",
				SysDescr = "d",
				SysObjectId = "1.3.6",
				AliveBy = "icmp",
				OpenPorts = "22",
				Services = "ssh",
				ReviewState = States.ReviewState.AlreadyKnown,
				MatchedElementId = "1/2",
				MatchedAssetId = "a",
				MatchReason = "serial",
				ImportedElementId = "1/3",
				ImportedAssetId = "b",
				ReviewedBy = "me",
				ReviewedAt = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
				Evidence = "{}",
			};

			_helper.DiscoveredDevices.SaveMany(new[] { device });
			var read = _helper.DiscoveredDevices.ReadById(new[] { device.Id }).Single();

			read.Should().BeEquivalentTo(device, o => o
				.Excluding(d => d.CreatedAt).Excluding(d => d.CreatedBy).Excluding(d => d.LastModified)
				.Excluding(d => d.LastModifiedBy).Excluding(d => d.IsNew).Excluding(d => d.Changed));
		}

		[TestMethod]
		public void NewModels_UseQueuedAndNewDefaults()
		{
			new DiscoveryScan().State.Should().Be(States.ScanState.Queued);
			new DiscoveredDevice().ReviewState.Should().Be(States.ReviewState.New);
		}

		[TestMethod]
		public void Reads_StaySeparatedByDefinition()
		{
			var scanId = Guid.NewGuid();
			_helper.DiscoveryScans.Save(Scan(scanId, States.ScanState.Running));
			_helper.DiscoveredDevices.SaveMany(new[] { Device(scanId, 1), Device(scanId, 2) });

			_helper.DiscoveryScans.Count(new TRUEFilterElement<DiscoveryScan>()).Should().Be(1);
			_helper.DiscoveredDevices.Count(new TRUEFilterElement<DiscoveredDevice>()).Should().Be(2);
		}

		[TestMethod]
		public void ScanStore_GetActiveLatestAndDelete()
		{
			var t = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
			var older = Scan(Guid.NewGuid(), States.ScanState.Running, t);
			var newer = Scan(Guid.NewGuid(), States.ScanState.Completed, t.AddHours(1));
			var queued = Scan(Guid.NewGuid(), States.ScanState.Queued);
			foreach (var scan in new[] { older, newer, queued })
			{
				_helper.DiscoveryScans.Save(scan);
			}

			_helper.DiscoveryScans.GetActive().Select(s => s.Id).Should().BeEquivalentTo(new[] { older.Id, queued.Id });
			_helper.DiscoveryScans.GetLatest(10).Select(s => s.Id).Should().ContainInOrder(newer.Id, older.Id, queued.Id);
			_helper.DiscoveryScans.GetLatest(0).Should().HaveCount(1);

			_helper.DiscoveryScans.Delete(older.Id);
			_helper.DiscoveryScans.Delete(Guid.NewGuid());
			_helper.DiscoveryScans.Get(older.Id).Should().BeNull();
		}

		[TestMethod]
		public void Save_SameId_UpdatesInsteadOfDuplicating()
		{
			var scan = Scan(Guid.NewGuid(), States.ScanState.Queued);
			_helper.DiscoveryScans.Save(scan);
			_helper.DiscoveryScans.Save(Scan(scan.Id, States.ScanState.Running));

			_helper.DiscoveryScans.Count(new TRUEFilterElement<DiscoveryScan>()).Should().Be(1);
			_helper.DiscoveryScans.Get(scan.Id)!.State.Should().Be(States.ScanState.Running);
		}

		[TestMethod]
		public void DeviceStore_CountReadAndDeleteAreBoundedPerScan()
		{
			var scanId = Guid.NewGuid();
			var devices = Enumerable.Range(1, 5).Select(i => Device(scanId, i, i == 1 ? States.ReviewState.Ignored : States.ReviewState.New)).ToList();
			_helper.DiscoveredDevices.SaveMany(devices);
			_helper.DiscoveredDevices.SaveMany(new[] { Device(Guid.NewGuid(), 9) });
			_helper.DiscoveredDevices.SaveMany(Array.Empty<DiscoveredDevice>());

			_helper.DiscoveredDevices.Count(scanId, null).Should().Be(5);
			_helper.DiscoveredDevices.Count(scanId, States.ReviewState.Ignored).Should().Be(1);
			_helper.DiscoveredDevices.Read(scanId, 3).Should().HaveCount(3);

			_helper.DiscoveredDevices.DeleteMany(scanId, 4).Should().Be(4);
			_helper.DiscoveredDevices.Count(scanId, null).Should().Be(1);
			_helper.DiscoveredDevices.Count(new TRUEFilterElement<DiscoveredDevice>()).Should().Be(2);
		}

		[TestMethod]
		public void ReadById_EmptyAndTooMany()
		{
			_helper.DiscoveredDevices.ReadById(Array.Empty<Guid>()).Should().BeEmpty();

			Action read = () => _helper.DiscoveredDevices.ReadById(Enumerable.Range(0, 101).Select(_ => Guid.NewGuid()).ToList());
			read.Should().Throw<ArgumentException>().WithMessage("At most 100 ids can be read at once.*");
		}

		[TestMethod]
		public void UpdateMany_WritesOnlyReviewFields()
		{
			var stored = Device(Guid.NewGuid(), 1);
			stored.Vendor = "kept";
			stored.ReviewedBy = "first";
			_helper.DiscoveredDevices.SaveMany(new[] { stored });

			var reviewedAt = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc);
			_helper.DiscoveredDevices.UpdateMany(new[]
			{
				new DiscoveredDevice { Id = stored.Id, ReviewState = States.ReviewState.Imported, ImportedElementId = "1/5", ImportedAssetId = "asset", ReviewedBy = " ", ReviewedAt = reviewedAt },
			});

			var read = _helper.DiscoveredDevices.ReadById(new[] { stored.Id }).Single();
			read.ReviewState.Should().Be(States.ReviewState.Imported);
			read.ImportedElementId.Should().Be("1/5");
			read.ImportedAssetId.Should().Be("asset");
			read.ReviewedBy.Should().Be("first");
			read.ReviewedAt.Should().Be(reviewedAt);
			read.Vendor.Should().Be("kept");
			read.Ip.Should().Be(stored.Ip);
		}

		[TestMethod]
		public void UpdateMany_MissingDeviceThrows()
		{
			var id = Guid.NewGuid();
			Action update = () => _helper.DiscoveredDevices.UpdateMany(new[] { new DiscoveredDevice { Id = id } });

			update.Should().Throw<InvalidOperationException>().WithMessage("Device " + id + " no longer exists.");
		}

		[TestMethod]
		public void InvalidRecords_AreRejectedWithTheStoreError()
		{
			var badState = Scan(Guid.NewGuid(), "Paused");
			var negative = Scan(Guid.NewGuid(), States.ScanState.Running);
			negative.Scanned = -1;
			var noScan = Device(Guid.Empty, 1);
			var badReview = Device(Guid.NewGuid(), 2, "Maybe");
			var longEvidence = Device(Guid.NewGuid(), 3);
			longEvidence.Evidence = new string('x', InfraopsNetworkDiscovery.MaxEvidenceChars + 1);

			foreach (var save in new Action[]
			{
				() => _helper.DiscoveryScans.Save(badState),
				() => _helper.DiscoveryScans.Save(negative),
				() => _helper.DiscoveredDevices.SaveMany(new[] { noScan }),
				() => _helper.DiscoveredDevices.SaveMany(new[] { badReview }),
				() => _helper.DiscoveredDevices.SaveMany(new[] { longEvidence }),
			})
			{
				save.Should().Throw<InvalidOperationException>().WithMessage("DataMiner could not save all discovery records.");
			}

			_helper.DiscoveryScans.Count(new TRUEFilterElement<DiscoveryScan>()).Should().Be(0);
			_helper.DiscoveredDevices.Count(new TRUEFilterElement<DiscoveredDevice>()).Should().Be(0);
		}
	}
}
