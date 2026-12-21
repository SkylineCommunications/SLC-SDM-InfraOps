namespace Skyline.DataMiner.SDM.NetworkDiscovery.Common.Mock
{
    using System;
    using System.Collections.Generic;

    using SharedMappers.DomIds;

    using Skyline.DataMiner.Net.Apps.DataMinerObjectModel;
    using Skyline.DataMiner.Net.Apps.Sections.SectionDefinitions;
    using Skyline.DataMiner.Net.Sections;
    using Skyline.DataMiner.Utils.DOM.Builders;
    using Skyline.DataMiner.Utils.DOM.UnitTesting;

    using DeviceIdentity = SharedMappers.DomIds.InfraopsNetworkDiscovery.Sections.DeviceIdentity;
    using DeviceReview = SharedMappers.DomIds.InfraopsNetworkDiscovery.Sections.DeviceReview;
    using ScanInfo = SharedMappers.DomIds.InfraopsNetworkDiscovery.Sections.ScanInfo;

    public static class NetworkDiscoveryMockMessageHandler
    {
        public static void AddNetworkDiscoveryModule(this DomSLNetMessageHandler messageHandler)
        {
            var sections = new List<SectionDefinition>
            {
                BuildSection(ScanInfo.Id, "Scan Info", new List<(FieldDescriptorID, Type, string)>
                {
                    (ScanInfo.Name, typeof(string), "Name"),
                    (ScanInfo.Range, typeof(string), "Range"),
                    (ScanInfo.TCPPorts, typeof(string), "TCP Ports"),
                    (ScanInfo.SNMPCredentialReference, typeof(string), "SNMP Credential Reference"),
                    (ScanInfo.State, typeof(string), "State"),
                    (ScanInfo.StartedAt, typeof(DateTime), "Started At"),
                    (ScanInfo.FinishedAt, typeof(DateTime), "Finished At"),
                    (ScanInfo.RequestedCount, typeof(long), "Requested Count"),
                    (ScanInfo.ScannedCount, typeof(long), "Scanned Count"),
                    (ScanInfo.RespondingCount, typeof(long), "Responding Count"),
                    (ScanInfo.NewCount, typeof(long), "New Count"),
                    (ScanInfo.KnownCount, typeof(long), "Known Count"),
                    (ScanInfo.LastProgressAt, typeof(DateTime), "Last Progress At"),
                    (ScanInfo.BatchClaimedAt, typeof(DateTime), "Batch Claimed At"),
                    (ScanInfo.ResumeCursor, typeof(string), "Resume Cursor"),
                    (ScanInfo.Error, typeof(string), "Error"),
                }),
                BuildSection(DeviceIdentity.Id, "Device Identity", new List<(FieldDescriptorID, Type, string)>
                {
                    (DeviceIdentity.Scan, typeof(Guid), "Scan"),
                    (DeviceIdentity.IP, typeof(string), "IP"),
                    (DeviceIdentity.IPSortKey, typeof(long), "IP Sort Key"),
                    (DeviceIdentity.Hostname, typeof(string), "Hostname"),
                    (DeviceIdentity.Vendor, typeof(string), "Vendor"),
                    (DeviceIdentity.Model, typeof(string), "Model"),
                    (DeviceIdentity.Serial, typeof(string), "Serial"),
                    (DeviceIdentity.Firmware, typeof(string), "Firmware"),
                    (DeviceIdentity.SysDescr, typeof(string), "Sys Descr"),
                    (DeviceIdentity.SysObjectID, typeof(string), "Sys Object ID"),
                    (DeviceIdentity.AliveBy, typeof(string), "Alive By"),
                    (DeviceIdentity.OpenPorts, typeof(string), "Open Ports"),
                    (DeviceIdentity.Services, typeof(string), "Services"),
                }),
                BuildSection(DeviceReview.Id, "Device Review", new List<(FieldDescriptorID, Type, string)>
                {
                    (DeviceReview.ReviewState, typeof(string), "Review State"),
                    (DeviceReview.MatchedElementID, typeof(string), "Matched Element ID"),
                    (DeviceReview.MatchedAssetID, typeof(string), "Matched Asset ID"),
                    (DeviceReview.MatchReason, typeof(string), "Match Reason"),
                    (DeviceReview.ImportedElementID, typeof(string), "Imported Element ID"),
                    (DeviceReview.ImportedAssetID, typeof(string), "Imported Asset ID"),
                    (DeviceReview.ReviewedBy, typeof(string), "Reviewed By"),
                    (DeviceReview.ReviewedAt, typeof(DateTime), "Reviewed At"),
                    (DeviceReview.Evidence, typeof(string), "Evidence"),
                }),
            };

            var definitions = new List<DomDefinition>
            {
                BuildDefinition(InfraopsNetworkDiscovery.Definitions.DiscoveryScan, "DiscoveryScan", ScanInfo.Id),
                BuildDefinition(InfraopsNetworkDiscovery.Definitions.DiscoveredDevice, "DiscoveredDevice", DeviceIdentity.Id, DeviceReview.Id),
            };

            messageHandler.SetSectionDefinitions(InfraopsNetworkDiscovery.ModuleId, sections);
            messageHandler.SetDefinitions(InfraopsNetworkDiscovery.ModuleId, definitions);
            messageHandler.SetBehaviorDefinitions(InfraopsNetworkDiscovery.ModuleId, new List<DomBehaviorDefinition>());
        }

        private static SectionDefinition BuildSection(SectionDefinitionID sectionId, string name, List<(FieldDescriptorID id, Type type, string name)> fields)
        {
            var builder = new SectionDefinitionBuilder().WithID(sectionId).WithName(name);
            foreach (var field in fields)
            {
                builder.AddFieldDescriptor(new FieldDescriptorBuilder().WithID(field.id).WithType(field.type).WithName(field.name).Build());
            }

            return builder.Build();
        }

        private static DomDefinition BuildDefinition(DomDefinitionId id, string name, params SectionDefinitionID[] sections)
        {
            var builder = new DomDefinitionBuilder().WithID(id.Id).WithName(name);
            foreach (var section in sections)
            {
                builder.AddSectionDefinitionLink(new SectionDefinitionLink(section));
            }

            return builder.Build();
        }
    }
}
