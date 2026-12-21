namespace Skyline.DataMiner.SDM.NetworkDiscovery.Validation
{
    using System;
    using System.Linq;

    using SharedMappers.DomIds;

    using Skyline.DataMiner.SDM.NetworkDiscovery.Models;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Validations;

    /// <summary>Pure business rules for network discovery records.</summary>
    public static class NetworkDiscoveryValidationHandler
    {
        private static readonly string[] ScanStates =
        {
            InfraopsNetworkDiscovery.Enums.ScanState.Queued,
            InfraopsNetworkDiscovery.Enums.ScanState.Running,
            InfraopsNetworkDiscovery.Enums.ScanState.Completed,
            InfraopsNetworkDiscovery.Enums.ScanState.Failed,
            InfraopsNetworkDiscovery.Enums.ScanState.Cancelled,
        };

        private static readonly string[] ReviewStates =
        {
            InfraopsNetworkDiscovery.Enums.ReviewState.New,
            InfraopsNetworkDiscovery.Enums.ReviewState.Ignored,
            InfraopsNetworkDiscovery.Enums.ReviewState.Imported,
            InfraopsNetworkDiscovery.Enums.ReviewState.AlreadyKnown,
        };

        public enum NetworkDiscoveryValidationField
        {
            DiscoveryScan,
            State,
            Counts,
            DiscoveredDevice,
            ScanId,
            ReviewState,
            Evidence,
        }

        public static bool IsStateValid(DiscoveryScan scan, out ValidationResult result)
        {
            result = new ValidationResult();
            if (!ScanStates.Contains(scan.State, StringComparer.Ordinal))
            {
                result.AddFailReason(NetworkDiscoveryValidationField.State, $"DiscoveryScan State '{scan.State}' is not a known scan state.");
            }

            return result.IsValid;
        }

        public static bool AreCountsValid(DiscoveryScan scan, out ValidationResult result)
        {
            result = new ValidationResult();
            if (scan.Requested < 0 || scan.Scanned < 0 || scan.Responding < 0 || scan.New < 0 || scan.Known < 0)
            {
                result.AddFailReason(NetworkDiscoveryValidationField.Counts, "DiscoveryScan counts cannot be negative.");
            }

            return result.IsValid;
        }

        public static bool IsScanIdValid(DiscoveredDevice device, out ValidationResult result)
        {
            result = new ValidationResult();
            if (device.ScanId == Guid.Empty)
            {
                result.AddFailReason(NetworkDiscoveryValidationField.ScanId, "DiscoveredDevice Scan cannot be empty.");
            }

            return result.IsValid;
        }

        public static bool IsReviewStateValid(DiscoveredDevice device, out ValidationResult result)
        {
            result = new ValidationResult();
            if (!ReviewStates.Contains(device.ReviewState, StringComparer.Ordinal))
            {
                result.AddFailReason(NetworkDiscoveryValidationField.ReviewState, $"DiscoveredDevice Review State '{device.ReviewState}' is not a known review state.");
            }

            return result.IsValid;
        }

        public static bool IsEvidenceValid(DiscoveredDevice device, out ValidationResult result)
        {
            result = new ValidationResult();
            if (device.Evidence != null && device.Evidence.Length > InfraopsNetworkDiscovery.MaxEvidenceChars)
            {
                result.AddFailReason(NetworkDiscoveryValidationField.Evidence, $"DiscoveredDevice Evidence cannot exceed {InfraopsNetworkDiscovery.MaxEvidenceChars} characters.");
            }

            return result.IsValid;
        }
    }
}
