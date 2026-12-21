namespace Skyline.DataMiner.SDM.NetworkDiscovery.Middleware
{
    using System;
    using System.Collections.Generic;

    using Skyline.DataMiner.SDM.NetworkDiscovery.Models;
    using Skyline.DataMiner.SDM.NetworkDiscovery.Validation;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Middleware;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Validations;

    internal class DiscoveredDeviceValidationMiddleware : ValidationMiddleware<DiscoveredDevice>
    {
        internal DiscoveredDeviceValidationMiddleware(DiscoveredDeviceValidator validator)
            : base(validator)
        {
        }

        protected override Exception BuildBulkValidationException(List<DiscoveredDevice> entities, List<ValidationResult> results)
            => new BulkValidationException<DiscoveredDevice>(
                entities,
                results,
                d => $"DiscoveredDevice '{d.Identifier}'");
    }
}
