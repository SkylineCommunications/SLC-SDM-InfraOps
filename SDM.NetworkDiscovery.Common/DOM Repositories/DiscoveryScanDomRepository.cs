namespace Skyline.DataMiner.SDM.NetworkDiscovery.Models
{
    /// <summary>Repository for <see cref="DiscoveryScan"/>. Store-style queries live in <c>DiscoveryScanRepositoryExtensions</c>.</summary>
    [AllowSdmMiddleware]
    public interface IDiscoveryScanRepository : IBulkRepository<DiscoveryScan>
    {
    }

    internal partial class DiscoveryScanDomRepository : IDiscoveryScanRepository
    {
    }
}
