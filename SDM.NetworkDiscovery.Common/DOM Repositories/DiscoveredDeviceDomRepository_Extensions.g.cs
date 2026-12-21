
namespace Skyline.DataMiner.SDM
{
    using Skyline.DataMiner.SDM.Middleware;
    using Skyline.DataMiner.SDM.NetworkDiscovery.Models;
    using Skyline.DataMiner.SDM;

    public static class DiscoveredDeviceDomRepository_Extensions
    {

        public static IBulkRepository<NetworkDiscovery.Models.DiscoveredDevice> WithMiddleware(
            this IBulkRepository<NetworkDiscovery.Models.DiscoveredDevice> repository,
            IMiddlewareMarker<NetworkDiscovery.Models.DiscoveredDevice> middleware)
        {
            return new DiscoveredDeviceDomRepository_Middleware(repository, middleware);
        }
    }
}
