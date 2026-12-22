namespace Skyline.DataMiner.SDM.NetworkDiscovery.Models
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using Newtonsoft.Json;

    using SharedMappers.DomIds;

    using Skyline.DataMiner.SDM;
    using Skyline.DataMiner.SDM.InfraOps.Core.Models;
    using Skyline.DataMiner.Utils.InfraOps.Common.Fields;

    /// <summary>A host found by a network discovery scan (DiscoveredDevice DOM definition).</summary>
    public sealed class DiscoveredDevice : SdmObjectBase<DiscoveredDevice>, IEquatable<DiscoveredDevice>, IEntityTracking, IReadOnlyModuleIdReferencer
    {
        [JsonIgnore]
        private ChangeTrackingFieldHandler _fieldHandler;
        [JsonIgnore]
        private bool _isNew = true;

        public DiscoveredDevice()
        {
            _fieldHandler = new ChangeTrackingFieldHandler();
        }

        public string ModuleId => InfraopsNetworkDiscovery.ModuleId;

        [JsonIgnore]
        [SdmIgnore]
        internal ChangeTrackingFieldHandler FieldHandler
        {
            get
            {
                if (_fieldHandler == null)
                {
                    _fieldHandler = new ChangeTrackingFieldHandler();
                }

                return _fieldHandler;
            }
        }

        [JsonIgnore]
        [SdmIgnore]
        public bool IsNew => _isNew;

        [JsonIgnore]
        [SdmIgnore]
        internal bool IsNewInternal
        {
            get => _isNew;
            set => _isNew = value;
        }

        [JsonIgnore]
        [SdmIgnore]
        public bool Changed => FieldHandler.HasChanges;

        /// <summary>Gets or sets the <see cref="SdmObjectBase{T}.Identifier"/> as a GUID; <see cref="Guid.Empty"/> when unset.</summary>
        [JsonIgnore]
        [SdmIgnore]
        public Guid Id
        {
            get => Guid.TryParse(Identifier, out var id) ? id : Guid.Empty;
            set => Identifier = value == Guid.Empty ? null : value.ToString();
        }

        #region DeviceIdentity

        public Guid ScanId
        {
            get => ScanIdField.Value;
            set => ScanIdField.Value = value;
        }

        public string Ip
        {
            get => IpField.Value;
            set => IpField.Value = value;
        }

        public long IpSortKey
        {
            get => IpSortKeyField.Value;
            set => IpSortKeyField.Value = value;
        }

        public string Hostname
        {
            get => HostnameField.Value;
            set => HostnameField.Value = value;
        }

        public string Vendor
        {
            get => VendorField.Value;
            set => VendorField.Value = value;
        }

        public string Model
        {
            get => ModelField.Value;
            set => ModelField.Value = value;
        }

        public string Serial
        {
            get => SerialField.Value;
            set => SerialField.Value = value;
        }

        public string Firmware
        {
            get => FirmwareField.Value;
            set => FirmwareField.Value = value;
        }

        public string SysDescr
        {
            get => SysDescrField.Value;
            set => SysDescrField.Value = value;
        }

        public string SysObjectId
        {
            get => SysObjectIdField.Value;
            set => SysObjectIdField.Value = value;
        }

        public string AliveBy
        {
            get => AliveByField.Value;
            set => AliveByField.Value = value;
        }

        public string OpenPorts
        {
            get => OpenPortsField.Value;
            set => OpenPortsField.Value = value;
        }

        public string Services
        {
            get => ServicesField.Value;
            set => ServicesField.Value = value;
        }

        #endregion

        #region DeviceReview

        public string ReviewState
        {
            get => ReviewStateField.Value;
            set => ReviewStateField.Value = value;
        }

        public string MatchedElementId
        {
            get => MatchedElementIdField.Value;
            set => MatchedElementIdField.Value = value;
        }

        public string MatchedAssetId
        {
            get => MatchedAssetIdField.Value;
            set => MatchedAssetIdField.Value = value;
        }

        public string MatchReason
        {
            get => MatchReasonField.Value;
            set => MatchReasonField.Value = value;
        }

        public string ImportedElementId
        {
            get => ImportedElementIdField.Value;
            set => ImportedElementIdField.Value = value;
        }

        public string ImportedAssetId
        {
            get => ImportedAssetIdField.Value;
            set => ImportedAssetIdField.Value = value;
        }

        public string ReviewedBy
        {
            get => ReviewedByField.Value;
            set => ReviewedByField.Value = value;
        }

        public DateTime? ReviewedAt
        {
            get => ReviewedAtField.Value;
            set => ReviewedAtField.Value = value;
        }

        public string Evidence
        {
            get => EvidenceField.Value;
            set => EvidenceField.Value = value;
        }

        #endregion

        #region Section Tracking

        [JsonIgnore]
        [SdmIgnore]
        internal Guid? DeviceIdentitySectionId { get; set; }

        [JsonIgnore]
        [SdmIgnore]
        internal Guid? DeviceReviewSectionId { get; set; }

        #endregion

        #region Tracking Fields

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<Guid> ScanIdField => FieldHandler.GetOrCreateField(
            nameof(ScanId),
            () => new ChangeTrackingField<Guid>(default));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> IpField => FieldHandler.GetOrCreateField(
            nameof(Ip),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<long> IpSortKeyField => FieldHandler.GetOrCreateField(
            nameof(IpSortKey),
            () => new ChangeTrackingField<long>(default));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> HostnameField => FieldHandler.GetOrCreateField(
            nameof(Hostname),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> VendorField => FieldHandler.GetOrCreateField(
            nameof(Vendor),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> ModelField => FieldHandler.GetOrCreateField(
            nameof(Model),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> SerialField => FieldHandler.GetOrCreateField(
            nameof(Serial),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> FirmwareField => FieldHandler.GetOrCreateField(
            nameof(Firmware),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> SysDescrField => FieldHandler.GetOrCreateField(
            nameof(SysDescr),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> SysObjectIdField => FieldHandler.GetOrCreateField(
            nameof(SysObjectId),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> AliveByField => FieldHandler.GetOrCreateField(
            nameof(AliveBy),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> OpenPortsField => FieldHandler.GetOrCreateField(
            nameof(OpenPorts),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> ServicesField => FieldHandler.GetOrCreateField(
            nameof(Services),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> ReviewStateField => FieldHandler.GetOrCreateField(
            nameof(ReviewState),
            () => new ChangeTrackingStringField(InfraopsNetworkDiscovery.Enums.ReviewState.New));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> MatchedElementIdField => FieldHandler.GetOrCreateField(
            nameof(MatchedElementId),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> MatchedAssetIdField => FieldHandler.GetOrCreateField(
            nameof(MatchedAssetId),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> MatchReasonField => FieldHandler.GetOrCreateField(
            nameof(MatchReason),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> ImportedElementIdField => FieldHandler.GetOrCreateField(
            nameof(ImportedElementId),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> ImportedAssetIdField => FieldHandler.GetOrCreateField(
            nameof(ImportedAssetId),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> ReviewedByField => FieldHandler.GetOrCreateField(
            nameof(ReviewedBy),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<DateTime?> ReviewedAtField => FieldHandler.GetOrCreateField(
            nameof(ReviewedAt),
            () => new ChangeTrackingField<DateTime?>(default));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> EvidenceField => FieldHandler.GetOrCreateField(
            nameof(Evidence),
            () => new ChangeTrackingStringField(null));

        #endregion

        public IEnumerable<TrackingFieldValueDifference> GetChanges()
        {
            return FieldHandler.GetChanges()
                .Select(kvp => new TrackingFieldValueDifference
                {
                    FieldName = kvp.Key,
                    OldValue = kvp.Value.prevVal,
                    NewValue = kvp.Value.newVal,
                });
        }

        public void ResetChangeTracking()
        {
            FieldHandler?.ApplyChanges();
        }

        #region Equality

        public static bool operator ==(DiscoveredDevice left, DiscoveredDevice right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }

            if (left is null || right is null)
            {
                return false;
            }

            return left.Equals(right);
        }

        public static bool operator !=(DiscoveredDevice left, DiscoveredDevice right)
        {
            return !(left == right);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as DiscoveredDevice);
        }

        public bool Equals(DiscoveredDevice other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return
                ScanId.Equals(other.ScanId) &&
                string.Equals(Ip, other.Ip, StringComparison.Ordinal) &&
                IpSortKey.Equals(other.IpSortKey) &&
                string.Equals(Hostname, other.Hostname, StringComparison.Ordinal) &&
                string.Equals(Vendor, other.Vendor, StringComparison.Ordinal) &&
                string.Equals(Model, other.Model, StringComparison.Ordinal) &&
                string.Equals(Serial, other.Serial, StringComparison.Ordinal) &&
                string.Equals(Firmware, other.Firmware, StringComparison.Ordinal) &&
                string.Equals(SysDescr, other.SysDescr, StringComparison.Ordinal) &&
                string.Equals(SysObjectId, other.SysObjectId, StringComparison.Ordinal) &&
                string.Equals(AliveBy, other.AliveBy, StringComparison.Ordinal) &&
                string.Equals(OpenPorts, other.OpenPorts, StringComparison.Ordinal) &&
                string.Equals(Services, other.Services, StringComparison.Ordinal) &&
                string.Equals(ReviewState, other.ReviewState, StringComparison.Ordinal) &&
                string.Equals(MatchedElementId, other.MatchedElementId, StringComparison.Ordinal) &&
                string.Equals(MatchedAssetId, other.MatchedAssetId, StringComparison.Ordinal) &&
                string.Equals(MatchReason, other.MatchReason, StringComparison.Ordinal) &&
                string.Equals(ImportedElementId, other.ImportedElementId, StringComparison.Ordinal) &&
                string.Equals(ImportedAssetId, other.ImportedAssetId, StringComparison.Ordinal) &&
                string.Equals(ReviewedBy, other.ReviewedBy, StringComparison.Ordinal) &&
                ReviewedAt.Equals(other.ReviewedAt) &&
                string.Equals(Evidence, other.Evidence, StringComparison.Ordinal);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = (hash * 23) + ScanId.GetHashCode();
                hash = (hash * 23) + (Ip != null ? StringComparer.Ordinal.GetHashCode(Ip) : 0);
                hash = (hash * 23) + IpSortKey.GetHashCode();
                hash = (hash * 23) + (Hostname != null ? StringComparer.Ordinal.GetHashCode(Hostname) : 0);
                hash = (hash * 23) + (Vendor != null ? StringComparer.Ordinal.GetHashCode(Vendor) : 0);
                hash = (hash * 23) + (Model != null ? StringComparer.Ordinal.GetHashCode(Model) : 0);
                hash = (hash * 23) + (Serial != null ? StringComparer.Ordinal.GetHashCode(Serial) : 0);
                hash = (hash * 23) + (Firmware != null ? StringComparer.Ordinal.GetHashCode(Firmware) : 0);
                hash = (hash * 23) + (SysDescr != null ? StringComparer.Ordinal.GetHashCode(SysDescr) : 0);
                hash = (hash * 23) + (SysObjectId != null ? StringComparer.Ordinal.GetHashCode(SysObjectId) : 0);
                hash = (hash * 23) + (AliveBy != null ? StringComparer.Ordinal.GetHashCode(AliveBy) : 0);
                hash = (hash * 23) + (OpenPorts != null ? StringComparer.Ordinal.GetHashCode(OpenPorts) : 0);
                hash = (hash * 23) + (Services != null ? StringComparer.Ordinal.GetHashCode(Services) : 0);
                hash = (hash * 23) + (ReviewState != null ? StringComparer.Ordinal.GetHashCode(ReviewState) : 0);
                hash = (hash * 23) + (MatchedElementId != null ? StringComparer.Ordinal.GetHashCode(MatchedElementId) : 0);
                hash = (hash * 23) + (MatchedAssetId != null ? StringComparer.Ordinal.GetHashCode(MatchedAssetId) : 0);
                hash = (hash * 23) + (MatchReason != null ? StringComparer.Ordinal.GetHashCode(MatchReason) : 0);
                hash = (hash * 23) + (ImportedElementId != null ? StringComparer.Ordinal.GetHashCode(ImportedElementId) : 0);
                hash = (hash * 23) + (ImportedAssetId != null ? StringComparer.Ordinal.GetHashCode(ImportedAssetId) : 0);
                hash = (hash * 23) + (ReviewedBy != null ? StringComparer.Ordinal.GetHashCode(ReviewedBy) : 0);
                hash = (hash * 23) + ReviewedAt.GetHashCode();
                hash = (hash * 23) + (Evidence != null ? StringComparer.Ordinal.GetHashCode(Evidence) : 0);
                return hash;
            }
        }

        #endregion
    }
}
