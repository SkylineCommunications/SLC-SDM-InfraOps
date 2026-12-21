namespace SDM.AssetManagement.Tests.DeviceTypes
{
    using System.Collections.Generic;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using SharedMappers.DomIds;

    using Skyline.DataMiner.SDM.AssetManagement.Extensions;
    using Skyline.DataMiner.SDM.AssetManagement.Models;

    [TestClass]
    public class DeviceTypeExtensionsTests
    {
        [TestMethod]
        public void IsRackUnitConsumer_WithRackUnitConsumerTag_ReturnsTrue()
        {
            var deviceType = new DeviceType();
            deviceType.TagsInfo.Tags = new List<SlcAsset_Management.Enums.TagOption>
            {
                SlcAsset_Management.Enums.TagOption.PowerProvider,
                SlcAsset_Management.Enums.TagOption.RackUnitConsumer,
            };

            deviceType.IsRackUnitConsumer().Should().BeTrue();
        }

        [TestMethod]
        public void IsRackUnitConsumer_WithoutRackUnitConsumerTag_ReturnsFalse()
        {
            var deviceType = new DeviceType();
            deviceType.TagsInfo.Tags = new List<SlcAsset_Management.Enums.TagOption>
            {
                SlcAsset_Management.Enums.TagOption.PowerProvider,
            };

            deviceType.IsRackUnitConsumer().Should().BeFalse();
            new DeviceType().IsRackUnitConsumer().Should().BeFalse();
            DeviceTypeExtensions.IsRackUnitConsumer(null).Should().BeFalse();
        }
    }
}
