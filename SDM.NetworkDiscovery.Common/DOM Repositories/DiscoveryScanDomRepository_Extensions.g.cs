
namespace Skyline.DataMiner.SDM
{
    using Skyline.DataMiner.SDM.Middleware;
    using Skyline.DataMiner.SDM.NetworkDiscovery.Models;
    using Skyline.DataMiner.SDM;

    public static class DiscoveryScanDomRepository_Extensions
    {

        public static IBulkRepository<NetworkDiscovery.Models.DiscoveryScan> WithMiddleware(
            this IBulkRepository<NetworkDiscovery.Models.DiscoveryScan> repository,
            IMiddlewareMarker<NetworkDiscovery.Models.DiscoveryScan> middleware)
        {
            return new DiscoveryScanDomRepository_Middleware(repository, middleware);
        }
    }
}
