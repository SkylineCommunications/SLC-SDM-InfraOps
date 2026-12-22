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

    /// <summary>A network discovery scan (DiscoveryScan DOM definition).</summary>
    public sealed class DiscoveryScan : SdmObjectBase<DiscoveryScan>, IEquatable<DiscoveryScan>, IEntityTracking, IReadOnlyModuleIdReferencer
    {
        [JsonIgnore]
        private ChangeTrackingFieldHandler _fieldHandler;
        [JsonIgnore]
        private bool _isNew = true;

        public DiscoveryScan()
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

        /// <summary>Gets a value indicating whether the scan reached Completed, Failed or Cancelled.</summary>
        [JsonIgnore]
        [SdmIgnore]
        public bool IsTerminal =>
            State == InfraopsNetworkDiscovery.Enums.ScanState.Completed ||
            State == InfraopsNetworkDiscovery.Enums.ScanState.Failed ||
            State == InfraopsNetworkDiscovery.Enums.ScanState.Cancelled;

        [JsonIgnore]
        [SdmIgnore]
        public bool IsActive => !IsTerminal;

        #region ScanInfo

        public string Name
        {
            get => NameField.Value;
            set => NameField.Value = value;
        }

        public string Range
        {
            get => RangeField.Value;
            set => RangeField.Value = value;
        }

        public string TcpPorts
        {
            get => TcpPortsField.Value;
            set => TcpPortsField.Value = value;
        }

        public string SnmpCredentialReference
        {
            get => SnmpCredentialReferenceField.Value;
            set => SnmpCredentialReferenceField.Value = value;
        }

        public string State
        {
            get => StateField.Value;
            set => StateField.Value = value;
        }

        public DateTime? StartedAt
        {
            get => StartedAtField.Value;
            set => StartedAtField.Value = value;
        }

        public DateTime? FinishedAt
        {
            get => FinishedAtField.Value;
            set => FinishedAtField.Value = value;
        }

        public long Requested
        {
            get => RequestedField.Value;
            set => RequestedField.Value = value;
        }

        public long Scanned
        {
            get => ScannedField.Value;
            set => ScannedField.Value = value;
        }

        public long Responding
        {
            get => RespondingField.Value;
            set => RespondingField.Value = value;
        }

        public long New
        {
            get => NewField.Value;
            set => NewField.Value = value;
        }

        public long Known
        {
            get => KnownField.Value;
            set => KnownField.Value = value;
        }

        public DateTime? LastProgressAt
        {
            get => LastProgressAtField.Value;
            set => LastProgressAtField.Value = value;
        }

        public DateTime? BatchClaimedAt
        {
            get => BatchClaimedAtField.Value;
            set => BatchClaimedAtField.Value = value;
        }

        public string ResumeCursor
        {
            get => ResumeCursorField.Value;
            set => ResumeCursorField.Value = value;
        }

        public string Error
        {
            get => ErrorField.Value;
            set => ErrorField.Value = value;
        }

        #endregion

        #region Section Tracking

        [JsonIgnore]
        [SdmIgnore]
        internal Guid? ScanInfoSectionId { get; set; }

        #endregion

        #region Tracking Fields

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> NameField => FieldHandler.GetOrCreateField(
            nameof(Name),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> RangeField => FieldHandler.GetOrCreateField(
            nameof(Range),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> TcpPortsField => FieldHandler.GetOrCreateField(
            nameof(TcpPorts),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> SnmpCredentialReferenceField => FieldHandler.GetOrCreateField(
            nameof(SnmpCredentialReference),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> StateField => FieldHandler.GetOrCreateField(
            nameof(State),
            () => new ChangeTrackingStringField(InfraopsNetworkDiscovery.Enums.ScanState.Queued));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<DateTime?> StartedAtField => FieldHandler.GetOrCreateField(
            nameof(StartedAt),
            () => new ChangeTrackingField<DateTime?>(default));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<DateTime?> FinishedAtField => FieldHandler.GetOrCreateField(
            nameof(FinishedAt),
            () => new ChangeTrackingField<DateTime?>(default));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<long> RequestedField => FieldHandler.GetOrCreateField(
            nameof(Requested),
            () => new ChangeTrackingField<long>(default));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<long> ScannedField => FieldHandler.GetOrCreateField(
            nameof(Scanned),
            () => new ChangeTrackingField<long>(default));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<long> RespondingField => FieldHandler.GetOrCreateField(
            nameof(Responding),
            () => new ChangeTrackingField<long>(default));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<long> NewField => FieldHandler.GetOrCreateField(
            nameof(New),
            () => new ChangeTrackingField<long>(default));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<long> KnownField => FieldHandler.GetOrCreateField(
            nameof(Known),
            () => new ChangeTrackingField<long>(default));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<DateTime?> LastProgressAtField => FieldHandler.GetOrCreateField(
            nameof(LastProgressAt),
            () => new ChangeTrackingField<DateTime?>(default));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<DateTime?> BatchClaimedAtField => FieldHandler.GetOrCreateField(
            nameof(BatchClaimedAt),
            () => new ChangeTrackingField<DateTime?>(default));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> ResumeCursorField => FieldHandler.GetOrCreateField(
            nameof(ResumeCursor),
            () => new ChangeTrackingStringField(null));

        [JsonIgnore]
        [SdmIgnore]
        internal IChangeTrackingField<string> ErrorField => FieldHandler.GetOrCreateField(
            nameof(Error),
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

        public static bool operator ==(DiscoveryScan left, DiscoveryScan right)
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

        public static bool operator !=(DiscoveryScan left, DiscoveryScan right)
        {
            return !(left == right);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as DiscoveryScan);
        }

        public bool Equals(DiscoveryScan other)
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
                string.Equals(Name, other.Name, StringComparison.Ordinal) &&
                string.Equals(Range, other.Range, StringComparison.Ordinal) &&
                string.Equals(TcpPorts, other.TcpPorts, StringComparison.Ordinal) &&
                string.Equals(SnmpCredentialReference, other.SnmpCredentialReference, StringComparison.Ordinal) &&
                string.Equals(State, other.State, StringComparison.Ordinal) &&
                StartedAt.Equals(other.StartedAt) &&
                FinishedAt.Equals(other.FinishedAt) &&
                Requested.Equals(other.Requested) &&
                Scanned.Equals(other.Scanned) &&
                Responding.Equals(other.Responding) &&
                New.Equals(other.New) &&
                Known.Equals(other.Known) &&
                LastProgressAt.Equals(other.LastProgressAt) &&
                BatchClaimedAt.Equals(other.BatchClaimedAt) &&
                string.Equals(ResumeCursor, other.ResumeCursor, StringComparison.Ordinal) &&
                string.Equals(Error, other.Error, StringComparison.Ordinal);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = (hash * 23) + (Name != null ? StringComparer.Ordinal.GetHashCode(Name) : 0);
                hash = (hash * 23) + (Range != null ? StringComparer.Ordinal.GetHashCode(Range) : 0);
                hash = (hash * 23) + (TcpPorts != null ? StringComparer.Ordinal.GetHashCode(TcpPorts) : 0);
                hash = (hash * 23) + (SnmpCredentialReference != null ? StringComparer.Ordinal.GetHashCode(SnmpCredentialReference) : 0);
                hash = (hash * 23) + (State != null ? StringComparer.Ordinal.GetHashCode(State) : 0);
                hash = (hash * 23) + StartedAt.GetHashCode();
                hash = (hash * 23) + FinishedAt.GetHashCode();
                hash = (hash * 23) + Requested.GetHashCode();
                hash = (hash * 23) + Scanned.GetHashCode();
                hash = (hash * 23) + Responding.GetHashCode();
                hash = (hash * 23) + New.GetHashCode();
                hash = (hash * 23) + Known.GetHashCode();
                hash = (hash * 23) + LastProgressAt.GetHashCode();
                hash = (hash * 23) + BatchClaimedAt.GetHashCode();
                hash = (hash * 23) + (ResumeCursor != null ? StringComparer.Ordinal.GetHashCode(ResumeCursor) : 0);
                hash = (hash * 23) + (Error != null ? StringComparer.Ordinal.GetHashCode(Error) : 0);
                return hash;
            }
        }

        #endregion
    }
}
