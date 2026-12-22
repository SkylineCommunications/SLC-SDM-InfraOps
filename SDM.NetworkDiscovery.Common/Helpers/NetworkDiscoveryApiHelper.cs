namespace Skyline.DataMiner.SDM.NetworkDiscovery.Helpers
{
	using Skyline.DataMiner.Net;
	using Skyline.DataMiner.SDM.NetworkDiscovery.Middleware;
	using Skyline.DataMiner.SDM.NetworkDiscovery.Models;
	using Skyline.DataMiner.SDM.NetworkDiscovery.Validation;
	using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Middleware;

	public class NetworkDiscoveryApiHelper : INetworkDiscoveryApiHelper
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="NetworkDiscoveryApiHelper"/> class.
		/// </summary>
		/// <param name="connection">The DataMiner connection.</param>
		public NetworkDiscoveryApiHelper(IConnection connection)
		{
			Connection = connection;

			DiscoveryScans = new DiscoveryScanDomRepository(connection)
				.WithMiddleware(new DiscoveryScanValidationMiddleware(new DiscoveryScanValidator(this)))
				.WithMiddleware(new IdentifierMiddleware<DiscoveryScan>());

			DiscoveredDevices = new DiscoveredDeviceDomRepository(connection)
				.WithMiddleware(new DiscoveredDeviceValidationMiddleware(new DiscoveredDeviceValidator(this)))
				.WithMiddleware(new IdentifierMiddleware<DiscoveredDevice>());
		}

		public IConnection Connection { get; }

		public IDiscoveryScanRepository DiscoveryScans { get; }

		public IDiscoveredDeviceRepository DiscoveredDevices { get; }
	}
}
