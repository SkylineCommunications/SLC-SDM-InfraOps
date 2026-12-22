namespace Skyline.DataMiner.SDM.NetworkDiscovery.Middleware
{
    using System;
    using System.Collections.Generic;

    using Skyline.DataMiner.SDM.NetworkDiscovery.Models;
    using Skyline.DataMiner.SDM.NetworkDiscovery.Validation;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Middleware;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Validations;

    internal class DiscoveryScanValidationMiddleware : ValidationMiddleware<DiscoveryScan>
    {
        internal DiscoveryScanValidationMiddleware(DiscoveryScanValidator validator)
            : base(validator)
        {
        }

        protected override Exception BuildBulkValidationException(List<DiscoveryScan> entities, List<ValidationResult> results)
            => new BulkValidationException<DiscoveryScan>(
                entities,
                results,
                s => $"DiscoveryScan '{s.Identifier}'");
    }
}
