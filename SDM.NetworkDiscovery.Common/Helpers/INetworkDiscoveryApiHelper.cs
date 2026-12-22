namespace Skyline.DataMiner.SDM.NetworkDiscovery.Helpers
{
	using Skyline.DataMiner.Net;
	using Skyline.DataMiner.SDM.NetworkDiscovery.Models;

	public interface INetworkDiscoveryApiHelper
	{
		IConnection Connection { get; }

		IDiscoveryScanRepository DiscoveryScans { get; }

		IDiscoveredDeviceRepository DiscoveredDevices { get; }
	}
}
