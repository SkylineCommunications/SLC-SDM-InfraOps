namespace SDM.NetworkDiscovery.Tests
{
	using FluentAssertions;

	using Microsoft.VisualStudio.TestTools.UnitTesting;

	using Skyline.DataMiner.SDM.NetworkDiscovery.Extensions;
	using Skyline.DataMiner.SDM.NetworkDiscovery.GQI;
	using Skyline.DataMiner.SDM.NetworkDiscovery.Helpers;

	using States = SharedMappers.DomIds.InfraopsNetworkDiscovery.Enums;

	[TestClass]
	public class NetworkDiscoveryGqiTests
	{
		private INetworkDiscoveryApiHelper _helper = null!;
		private Guid _scanId;

		[TestInitialize]
		public void Initialize()
		{
			_helper = ConnectionHelper.CreateHelper();
			_scanId = Guid.NewGuid();
			var devices = Enumerable.Range(1, 7).Select(i => NetworkDiscoveryRepositoryTests.Device(_scanId, i)).ToList();
			devices[2].Vendor = "Cisco";
			devices[2].ReviewState = States.ReviewState.Ignored;
			_helper.DiscoveredDevices.SaveMany(devices);
			_helper.DiscoveredDevices.SaveMany(new[] { NetworkDiscoveryRepositoryTests.Device(Guid.NewGuid(), 50) });
		}

		[TestMethod]
		public void CollectWindow_RespectsUnalignedOffsetAcrossPages()
		{
			var calls = 0;
			var page = NetworkDiscoveryGqiExtensions.CollectWindow(new[] { 10, 11, 12, 13 }, 2, 4, () =>
			{
				calls++;
				return new[] { 14, 15, 16, 17 };
			});

			page.Should().Equal(12, 13, 14, 15);
			calls.Should().Be(1);
		}

		[TestMethod]
		public void CollectWindow_DoesNotReadAnotherPageWhenFull()
		{
			var page = NetworkDiscoveryGqiExtensions.CollectWindow(new[] { 1, 2 }, 0, 2, () => throw new InvalidOperationException("Should not read the next page."));

			page.Should().Equal(1, 2);
		}

		[TestMethod]
		public void ReadWindow_SortsByIpAndPagesAcrossAnUnalignedOffset()
		{
			var filter = NetworkDiscoveryGqiExtensions.DeviceFilter(_scanId, null!, null!, null!);

			var window = _helper.DiscoveredDevices.ReadWindow(filter, null!, false, 3, 2);

			window.Select(d => d.Ip).Should().Equal("10.0.0.4", "10.0.0.5");
		}

		[TestMethod]
		public void ReadWindow_SortsDescendingByHostname()
		{
			var filter = NetworkDiscoveryGqiExtensions.DeviceFilter(_scanId, null!, null!, null!);

			var window = _helper.DiscoveredDevices.ReadWindow(filter, "Hostname", true, 0, 3);

			window.Select(d => d.Hostname).Should().Equal("host-99", "host-98", "host-97");
		}

		[TestMethod]
		public void DeviceFilter_AppliesSearchAndReviewState()
		{
			_helper.DiscoveredDevices.Count(NetworkDiscoveryGqiExtensions.DeviceFilter(_scanId, " Cisco ", null!, null!)).Should().Be(1);
			_helper.DiscoveredDevices.Count(NetworkDiscoveryGqiExtensions.DeviceFilter(_scanId, null!, States.ReviewState.New, null!)).Should().Be(6);
			_helper.DiscoveredDevices.Count(NetworkDiscoveryGqiExtensions.DeviceFilter(_scanId, null!, null!, null!)).Should().Be(7);
		}

		[TestMethod]
		public void ReadLatestScans_NewestFirst()
		{
			var t = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
			var older = NetworkDiscoveryRepositoryTests.Scan(Guid.NewGuid(), States.ScanState.Completed, t);
			var newer = NetworkDiscoveryRepositoryTests.Scan(Guid.NewGuid(), States.ScanState.Completed, t.AddDays(1));
			_helper.DiscoveryScans.Save(older);
			_helper.DiscoveryScans.Save(newer);

			_helper.DiscoveryScans.ReadLatestScans(100).Select(s => s.Id).Should().Equal(newer.Id, older.Id);
		}
	}
}
