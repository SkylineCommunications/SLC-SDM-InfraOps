namespace SharedMappers.DomIds
{
	using System;

	using Skyline.DataMiner.Net.Apps.DataMinerObjectModel;
	using Skyline.DataMiner.Net.Sections;

	/// <summary>Stable IDs for the (infraops)network_discovery module. Generated once; never regenerate or reuse.</summary>
	/// <remarks>Retired before release, never reuse: MAC, Started By, Enabled Checks, the DiscoverySettings definition and section (ITM-087).</remarks>
	public static class InfraopsNetworkDiscovery
	{
		public const string ModuleId = "(infraops)network_discovery";

		public const int MaxEvidenceChars = 4 * 1024;

		public static class Enums
		{
			public static class ScanState
			{
				public const string Queued = "Queued";
				public const string Running = "Running";
				public const string Completed = "Completed";
				public const string Failed = "Failed";
				public const string Cancelled = "Cancelled";
			}

			public static class ReviewState
			{
				public const string New = "New";
				public const string Ignored = "Ignored";
				public const string Imported = "Imported";
				public const string AlreadyKnown = "AlreadyKnown";
			}
		}

		public static class Sections
		{
			public static class ScanInfo
			{
				public static SectionDefinitionID Id { get; } = new SectionDefinitionID(new Guid("ae6a13d6-2910-48e8-b8d8-c8ffaa83cbf0")) { ModuleId = InfraopsNetworkDiscovery.ModuleId };

				public static FieldDescriptorID Name { get; } = new FieldDescriptorID(new Guid("819d7131-a468-46a7-a76e-3da8faff5caf"));
				public static FieldDescriptorID Range { get; } = new FieldDescriptorID(new Guid("0a1446a3-db6f-4c7f-9355-053cddcf8b67"));
				public static FieldDescriptorID TCPPorts { get; } = new FieldDescriptorID(new Guid("9956b2b6-7f5c-4980-87a6-1d9979e34d90"));
				public static FieldDescriptorID SNMPCredentialReference { get; } = new FieldDescriptorID(new Guid("2d670f28-35b0-4dd2-9093-afcb3430831e"));
				public static FieldDescriptorID State { get; } = new FieldDescriptorID(new Guid("67c02c39-d63c-427a-b705-295f19774c78"));
				public static FieldDescriptorID StartedAt { get; } = new FieldDescriptorID(new Guid("1bcfebd5-c946-4edb-83ec-1f5a4cb23544"));
				public static FieldDescriptorID FinishedAt { get; } = new FieldDescriptorID(new Guid("4144d6bc-7f84-4fe5-9d04-a63c08a5b261"));
				public static FieldDescriptorID RequestedCount { get; } = new FieldDescriptorID(new Guid("b9e9314c-9f84-4c7f-9157-e7cd5b0cea72"));
				public static FieldDescriptorID ScannedCount { get; } = new FieldDescriptorID(new Guid("c5f5b6eb-498a-41a5-a0fb-a6b85cd71440"));
				public static FieldDescriptorID RespondingCount { get; } = new FieldDescriptorID(new Guid("292ab5a0-0661-4a7b-9328-13f8dec0884b"));
				public static FieldDescriptorID NewCount { get; } = new FieldDescriptorID(new Guid("e6fcd49c-5319-443a-b08d-978fc6ccbccb"));
				public static FieldDescriptorID KnownCount { get; } = new FieldDescriptorID(new Guid("7b1ab612-88b0-4c2b-9301-237554d0e4c3"));
				public static FieldDescriptorID LastProgressAt { get; } = new FieldDescriptorID(new Guid("d3c14510-5336-4ccd-b2eb-7912ecc45862"));
				public static FieldDescriptorID BatchClaimedAt { get; } = new FieldDescriptorID(new Guid("5b0e7c1a-3f42-4d86-9a15-c2e8d7f60b94"));
				public static FieldDescriptorID ResumeCursor { get; } = new FieldDescriptorID(new Guid("7cd8f04e-ae3a-47ce-8e53-1e9d31aa2a0a"));
				public static FieldDescriptorID Error { get; } = new FieldDescriptorID(new Guid("8dce5f89-403a-4279-85ad-d11274b4acd3"));
			}

			public static class DeviceIdentity
			{
				public static SectionDefinitionID Id { get; } = new SectionDefinitionID(new Guid("8747efef-6694-499c-8b6b-56d93a1ddc8b")) { ModuleId = InfraopsNetworkDiscovery.ModuleId };

				public static FieldDescriptorID Scan { get; } = new FieldDescriptorID(new Guid("20beb503-531e-487d-b806-8fd106394ca0"));
				public static FieldDescriptorID IP { get; } = new FieldDescriptorID(new Guid("469d83ae-a09f-46e3-bf57-cbc2857dae2b"));
				public static FieldDescriptorID IPSortKey { get; } = new FieldDescriptorID(new Guid("0d377fb2-287d-45a2-b933-ae6d3e5adb67"));
				public static FieldDescriptorID Hostname { get; } = new FieldDescriptorID(new Guid("9445b201-e7c8-442b-8687-b6374049428c"));
				public static FieldDescriptorID Vendor { get; } = new FieldDescriptorID(new Guid("4b9a1e59-6fa0-495e-8ae8-5d1a3119bca7"));
				public static FieldDescriptorID Model { get; } = new FieldDescriptorID(new Guid("f5dd8783-de4d-40ad-b22a-b8d5ac5815b5"));
				public static FieldDescriptorID Serial { get; } = new FieldDescriptorID(new Guid("3f82d958-c821-4f32-a03a-ff57fc46b57c"));
				public static FieldDescriptorID Firmware { get; } = new FieldDescriptorID(new Guid("f2dccc38-e1dc-43a2-9973-12392ecfc60a"));
				public static FieldDescriptorID SysDescr { get; } = new FieldDescriptorID(new Guid("4c803e19-3cf8-403a-9a7c-501dca80d61c"));
				public static FieldDescriptorID SysObjectID { get; } = new FieldDescriptorID(new Guid("a390e2b1-8e77-4381-8cd6-1bd1f3560de2"));
				public static FieldDescriptorID AliveBy { get; } = new FieldDescriptorID(new Guid("28e79b29-195d-4d2c-95ef-62dad9890993"));
				public static FieldDescriptorID OpenPorts { get; } = new FieldDescriptorID(new Guid("9dc6a9d9-3145-4940-9e07-c9c04e8c2dda"));
				public static FieldDescriptorID Services { get; } = new FieldDescriptorID(new Guid("17f176d1-0ced-45fe-8558-c5d97a17d4fe"));
			}

			public static class DeviceReview
			{
				public static SectionDefinitionID Id { get; } = new SectionDefinitionID(new Guid("e55a218f-2843-4467-8115-2eab4521ed54")) { ModuleId = InfraopsNetworkDiscovery.ModuleId };

				public static FieldDescriptorID ReviewState { get; } = new FieldDescriptorID(new Guid("fc0cdb07-800c-4734-8634-4c66311d0388"));
				public static FieldDescriptorID MatchedElementID { get; } = new FieldDescriptorID(new Guid("56f2b500-b661-48ae-b1ad-13be5a8f7a7f"));
				public static FieldDescriptorID MatchedAssetID { get; } = new FieldDescriptorID(new Guid("4fc9d72d-20bf-495a-adc2-9c42c3efe8c3"));
				public static FieldDescriptorID MatchReason { get; } = new FieldDescriptorID(new Guid("0db6c55d-ed03-4515-b584-e4728bd767b0"));
				public static FieldDescriptorID ImportedElementID { get; } = new FieldDescriptorID(new Guid("82ca4768-08e1-4a76-9823-046c4d2ef7cf"));
				public static FieldDescriptorID ImportedAssetID { get; } = new FieldDescriptorID(new Guid("3159f920-058f-4f38-aa1e-d3eeecd7e933"));
				public static FieldDescriptorID ReviewedBy { get; } = new FieldDescriptorID(new Guid("57f43f11-f8c5-4da1-a703-63304cefcd72"));
				public static FieldDescriptorID ReviewedAt { get; } = new FieldDescriptorID(new Guid("6c213796-1254-47a0-8690-d11d12825edb"));
				public static FieldDescriptorID Evidence { get; } = new FieldDescriptorID(new Guid("d756d1b8-79e2-483d-bf41-cf0e22a4ad0e"));
			}
		}

		public static class Definitions
		{
			public static DomDefinitionId DiscoveryScan { get; } = new DomDefinitionId(new Guid("258fb8a0-e8cd-44f0-9cdf-6ba41be40b02")) { ModuleId = InfraopsNetworkDiscovery.ModuleId };
			public static DomDefinitionId DiscoveredDevice { get; } = new DomDefinitionId(new Guid("a4661525-7be8-405c-8629-b688ee6645ec")) { ModuleId = InfraopsNetworkDiscovery.ModuleId };
		}
	}
}
