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

    /// <summary>Validates <see cref="DiscoveredDevice"/> writes. Rules need no database access.</summary>
    public class DiscoveredDeviceValidator : ValidatorBase<DiscoveredDevice>
    {
        public DiscoveredDeviceValidator(INetworkDiscoveryApiHelper helper)
        {
            if (helper == null)
            {
                throw new ArgumentNullException(nameof(helper));
            }
        }

        protected override ValidationResult CreateNullEntityResult()
        {
            var result = new ValidationResult();
            result.AddFailReason(H.NetworkDiscoveryValidationField.DiscoveredDevice, "DiscoveredDevice cannot be null.");
            return result;
        }

        protected override List<ValidationResult> ValidateBulkNoDatabaseBusinessRules(List<DiscoveredDevice> entities)
        {
            return entities.Select(device =>
            {
                var result = new ValidationResult();
                if (device.ShouldValidate(device.ScanIdField) && !H.IsScanIdValid(device, out var scan))
                {
                    result.AddFailuresFrom(scan);
                }

                if (device.ShouldValidate(device.ReviewStateField) && !H.IsReviewStateValid(device, out var review))
                {
                    result.AddFailuresFrom(review);
                }

                if (device.ShouldValidate(device.EvidenceField) && !H.IsEvidenceValid(device, out var evidence))
                {
                    result.AddFailuresFrom(evidence);
                }

                return result;
            }).ToList();
        }

        protected override List<ValidationResult> ValidateBulkNoDatabaseBatchConflicts(List<DiscoveredDevice> entities)
        {
            return entities.Select(e => new ValidationResult()).ToList();
        }

        protected override List<ValidationResult> ValidateBulkWithDatabase(List<DiscoveredDevice> entities)
        {
            return entities.Select(e => new ValidationResult()).ToList();
        }
    }
}
