namespace Skyline.DataMiner.SDM.NetworkDiscovery.Extensions
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using SharedMappers.DomIds;

    using Skyline.DataMiner.Net.Messages.SLDataGateway;
    using Skyline.DataMiner.SDM.NetworkDiscovery.Models;

    using SLDataGateway.API.Querying;

    /// <summary>Bounded store operations for discovery scans. Every read is filtered and capped.</summary>
    public static class DiscoveryScanRepositoryExtensions
    {
        /// <summary>The most scans any single read returns.</summary>
        public const int MaxScansRead = 500;

        /// <summary>The scan with the given id, or <c>null</c> when missing.</summary>
        public static DiscoveryScan Get(this IDiscoveryScanRepository repository, Guid id)
        {
            return repository.Read(DiscoveryScanExposers.Identifier.Equal(id.ToString())).FirstOrDefault();
        }

        /// <summary>Creates or updates the scan.</summary>
        /// <exception cref="InvalidOperationException">DataMiner did not save the scan.</exception>
        public static void Save(this IDiscoveryScanRepository repository, DiscoveryScan scan)
        {
            SaveGuard.Run(() => repository.CreateOrUpdate(new[] { scan }));
        }

        /// <summary>Scans that are Queued or Running, at most <see cref="MaxScansRead"/>.</summary>
        public static IReadOnlyList<DiscoveryScan> GetActive(this IDiscoveryScanRepository repository)
        {
            var filter = DiscoveryScanExposers.State.Equal(InfraopsNetworkDiscovery.Enums.ScanState.Queued)
                .OR(DiscoveryScanExposers.State.Equal(InfraopsNetworkDiscovery.Enums.ScanState.Running));
            return Take(repository, filter, MaxScansRead);
        }

        /// <summary>Up to <paramref name="max"/> scans (clamped to 1..<see cref="MaxScansRead"/>), newest Started At first.</summary>
        public static IReadOnlyList<DiscoveryScan> GetLatest(this IDiscoveryScanRepository repository, int max)
        {
            return Take(repository, new TRUEFilterElement<DiscoveryScan>(), Math.Min(Math.Max(max, 1), MaxScansRead))
                .OrderByDescending(s => s.StartedAt ?? DateTime.MinValue)
                .ToList();
        }

        /// <summary>Deletes the scan; does nothing when it is missing.</summary>
        public static void Delete(this IDiscoveryScanRepository repository, Guid id)
        {
            var scan = repository.Get(id);
            if (scan != null)
            {
                repository.Delete(scan);
            }
        }

        private static List<DiscoveryScan> Take(IDiscoveryScanRepository repository, FilterElement<DiscoveryScan> filter, int max)
        {
            return repository.ReadPaged(filter).SelectMany(page => page).Take(max).ToList();
        }
    }

    /// <summary>Bounded store operations for discovered devices. Every read is filtered by scan or id and capped.</summary>
    public static class DiscoveredDeviceRepositoryExtensions
    {
        /// <summary>The most devices read, updated or deleted by id in one call.</summary>
        public const int MaxIdsPerCall = 100;

        /// <summary>Number of devices of the scan, optionally only those with the given Review State.</summary>
        public static long Count(this IDiscoveredDeviceRepository repository, Guid scanId, string reviewState)
        {
            var filter = ScanFilter(scanId);
            if (!string.IsNullOrEmpty(reviewState))
            {
                filter = filter.AND(DiscoveredDeviceExposers.ReviewState.Equal(reviewState));
            }

            return repository.Count(filter);
        }

        /// <summary>Creates or updates devices (deterministic ids); does nothing for an empty list.</summary>
        /// <exception cref="InvalidOperationException">DataMiner did not save every device.</exception>
        public static void SaveMany(this IDiscoveredDeviceRepository repository, IReadOnlyList<DiscoveredDevice> devices)
        {
            if (devices.Count > 0)
            {
                SaveGuard.Run(() => repository.CreateOrUpdate(devices));
            }
        }

        /// <summary>At most <paramref name="max"/> devices of the scan.</summary>
        public static IReadOnlyList<DiscoveredDevice> Read(this IDiscoveredDeviceRepository repository, Guid scanId, int max)
        {
            return repository.ReadPaged(ScanFilter(scanId)).SelectMany(page => page).Take(max).ToList();
        }

        /// <summary>Deletes at most <paramref name="max"/> devices of the scan, in chunks of <see cref="MaxIdsPerCall"/>, and returns how many were deleted.</summary>
        public static int DeleteMany(this IDiscoveredDeviceRepository repository, Guid scanId, int max)
        {
            var devices = repository.Read(scanId, max);
            for (int i = 0; i < devices.Count; i += MaxIdsPerCall)
            {
                repository.Delete(devices.Skip(i).Take(MaxIdsPerCall).ToList());
            }

            return devices.Count;
        }

        /// <summary>The devices with the given ids (at most <see cref="MaxIdsPerCall"/>); missing ids are absent.</summary>
        /// <exception cref="ArgumentException">More than <see cref="MaxIdsPerCall"/> ids.</exception>
        public static IReadOnlyList<DiscoveredDevice> ReadById(this IDiscoveredDeviceRepository repository, IReadOnlyCollection<Guid> ids)
        {
            if (ids.Count == 0)
            {
                return new List<DiscoveredDevice>();
            }

            if (ids.Count > MaxIdsPerCall)
            {
                throw new ArgumentException("At most " + MaxIdsPerCall + " ids can be read at once.", nameof(ids));
            }

            return ReadByIds(repository, ids);
        }

        /// <summary>
        /// Writes only the review fields (state, imported ids, reviewer, time) of the given devices (at most <see cref="MaxIdsPerCall"/>), in one write.
        /// Empty values leave the stored value unchanged.
        /// </summary>
        /// <exception cref="InvalidOperationException">A device no longer exists, or DataMiner did not save every device.</exception>
        public static void UpdateMany(this IDiscoveredDeviceRepository repository, IReadOnlyList<DiscoveredDevice> devices)
        {
            if (devices.Count == 0)
            {
                return;
            }

            var stored = ReadByIds(repository, devices.Select(d => d.Id).ToList()).ToDictionary(d => d.Id);
            var changed = new List<DiscoveredDevice>();
            foreach (var device in devices)
            {
                if (!stored.TryGetValue(device.Id, out var target))
                {
                    throw new InvalidOperationException("Device " + device.Id + " no longer exists.");
                }

                if (!string.IsNullOrWhiteSpace(device.ReviewState))
                {
                    target.ReviewState = device.ReviewState;
                }

                if (!string.IsNullOrWhiteSpace(device.ImportedElementId))
                {
                    target.ImportedElementId = device.ImportedElementId;
                }

                if (!string.IsNullOrWhiteSpace(device.ImportedAssetId))
                {
                    target.ImportedAssetId = device.ImportedAssetId;
                }

                if (!string.IsNullOrWhiteSpace(device.ReviewedBy))
                {
                    target.ReviewedBy = device.ReviewedBy;
                }

                if (device.ReviewedAt.HasValue)
                {
                    target.ReviewedAt = device.ReviewedAt;
                }

                changed.Add(target);
            }

            SaveGuard.Run(() => repository.CreateOrUpdate(changed));
        }

        private static List<DiscoveredDevice> ReadByIds(IDiscoveredDeviceRepository repository, IReadOnlyCollection<Guid> ids)
        {
            FilterElement<DiscoveredDevice>[] filters = ids.Distinct()
                .Select(id => (FilterElement<DiscoveredDevice>)DiscoveredDeviceExposers.Identifier.Equal(id.ToString()))
                .ToArray();
            return repository.Read(new ORFilterElement<DiscoveredDevice>(filters)).ToList();
        }

        private static FilterElement<DiscoveredDevice> ScanFilter(Guid scanId)
        {
            return DiscoveredDeviceExposers.ScanId.Equal(scanId);
        }
    }

    internal static class SaveGuard
    {
        /// <summary>Runs a bulk write and turns any SDM failure into the one error the discovery callers expect.</summary>
        internal static void Run(Action write)
        {
            try
            {
                write();
            }
            catch (Exception ex) when (!(ex is ArgumentException))
            {
                throw new InvalidOperationException("DataMiner could not save all discovery records.", ex);
            }
        }
    }
}
