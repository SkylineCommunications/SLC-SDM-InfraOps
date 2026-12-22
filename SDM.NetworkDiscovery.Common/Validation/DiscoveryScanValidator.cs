namespace Skyline.DataMiner.SDM.NetworkDiscovery.Validation
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using Skyline.DataMiner.SDM.InfraOps.Common.Validation;
    using Skyline.DataMiner.SDM.NetworkDiscovery.Helpers;
    using Skyline.DataMiner.SDM.NetworkDiscovery.Models;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Validations;

    using H = NetworkDiscoveryValidationHandler;

    /// <summary>Validates <see cref="DiscoveryScan"/> writes. Rules need no database access.</summary>
    public class DiscoveryScanValidator : ValidatorBase<DiscoveryScan>
    {
        public DiscoveryScanValidator(INetworkDiscoveryApiHelper helper)
        {
            if (helper == null)
            {
                throw new ArgumentNullException(nameof(helper));
            }
        }

        protected override ValidationResult CreateNullEntityResult()
        {
            var result = new ValidationResult();
            result.AddFailReason(H.NetworkDiscoveryValidationField.DiscoveryScan, "DiscoveryScan cannot be null.");
            return result;
        }

        protected override List<ValidationResult> ValidateBulkNoDatabaseBusinessRules(List<DiscoveryScan> entities)
        {
            return entities.Select(scan =>
            {
                var result = new ValidationResult();
                if (scan.ShouldValidate(scan.StateField) && !H.IsStateValid(scan, out var state))
                {
                    result.AddFailuresFrom(state);
                }

                if (!H.AreCountsValid(scan, out var counts))
                {
                    result.AddFailuresFrom(counts);
                }

                return result;
            }).ToList();
        }

        protected override List<ValidationResult> ValidateBulkNoDatabaseBatchConflicts(List<DiscoveryScan> entities)
        {
            return entities.Select(e => new ValidationResult()).ToList();
        }

        protected override List<ValidationResult> ValidateBulkWithDatabase(List<DiscoveryScan> entities)
        {
            return entities.Select(e => new ValidationResult()).ToList();
        }
    }
}
