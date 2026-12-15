namespace Skyline.DataMiner.SDM.AssetManagement.Extensions
{
    using SharedMappers.DomIds;
    using Skyline.DataMiner.SDM.AssetManagement.Models;

    /// <summary>
    /// Extension methods for device types.
    /// </summary>
    public static class DeviceTypeExtensions
    {
        /// <summary>
        /// Determines whether the device type has the RackUnitConsumer tag.
        /// </summary>
        /// <param name="deviceType">The device type to check, or null.</param>
        /// <returns>True when the tag is present; otherwise, false.</returns>
        public static bool IsRackUnitConsumer(this DeviceType deviceType) =>
            deviceType?.TagsInfo?.Tags?.Contains(SlcAsset_Management.Enums.TagOption.RackUnitConsumer) == true;
    }
}
