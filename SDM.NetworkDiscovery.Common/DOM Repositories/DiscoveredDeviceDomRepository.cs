namespace Skyline.DataMiner.SDM.NetworkDiscovery.Models
{
    /// <summary>Repository for <see cref="DiscoveredDevice"/>. Store-style queries live in <c>DiscoveredDeviceRepositoryExtensions</c>.</summary>
    [AllowSdmMiddleware]
    public interface IDiscoveredDeviceRepository : IBulkRepository<DiscoveredDevice>
    {
    }

    internal partial class DiscoveredDeviceDomRepository : IDiscoveredDeviceRepository
    {
    }
}
