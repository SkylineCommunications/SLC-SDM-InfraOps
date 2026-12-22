namespace Skyline.DataMiner.SDM.NetworkDiscovery.GQI
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using Skyline.DataMiner.Net.Messages.SLDataGateway;
    using Skyline.DataMiner.SDM.NetworkDiscovery.Models;

    using SLDataGateway.API.Querying;
    using SLDataGateway.API.Types.Querying;

    /// <summary>Server-side filtered, sorted and windowed reads for the network discovery GQI data sources.</summary>
    public static class NetworkDiscoveryGqiExtensions
    {
        /// <summary>The largest window one GQI fetch returns.</summary>
        public const int MaxWindow = 200;

        /// <summary>
        /// Devices of the scan, optionally narrowed by exact Review State, Alive By (contains), and a search term that
        /// matches IP, Hostname, Vendor, Model or Serial (contains).
        /// </summary>
        public static FilterElement<DiscoveredDevice> DeviceFilter(Guid scanId, string search, string reviewState, string aliveBy)
        {
            FilterElement<DiscoveredDevice> filter = DiscoveredDeviceExposers.ScanId.Equal(scanId);
            if (!string.IsNullOrWhiteSpace(reviewState))
            {
                filter = filter.AND(DiscoveredDeviceExposers.ReviewState.Equal(reviewState));
            }

            if (!string.IsNullOrWhiteSpace(aliveBy))
            {
                filter = filter.AND(DiscoveredDeviceExposers.AliveBy.Contains(aliveBy));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                filter = filter.AND(new ORFilterElement<DiscoveredDevice>(
                    DiscoveredDeviceExposers.Ip.Contains(term),
                    DiscoveredDeviceExposers.Hostname.Contains(term),
                    DiscoveredDeviceExposers.Vendor.Contains(term),
                    DiscoveredDeviceExposers.Model.Contains(term),
                    DiscoveredDeviceExposers.Serial.Contains(term)));
            }

            return filter;
        }

        /// <summary>
        /// One window of matching devices, sorted by "hostname", "vendor", "model", "review state" or (default) IP.
        /// Pages before the window are skipped page by page (no full scan is loaded); the generated paging reads one page ahead.
        /// </summary>
        public static IReadOnlyList<DiscoveredDevice> ReadWindow(
            this IDiscoveredDeviceRepository repository,
            FilterElement<DiscoveredDevice> filter,
            string orderColumn,
            bool descending,
            int offset,
            int limit)
        {
            limit = Math.Min(Math.Max(limit, 1), MaxWindow);
            offset = Math.Max(offset, 0);

            var exposer = OrderExposer(orderColumn);
            var query = descending ? filter.ToQuery().OrderByDescending(exposer) : filter.ToQuery().OrderBy(exposer);

            using (var pages = repository.ReadPaged(query, limit).Skip(offset / limit).GetEnumerator())
            {
                if (!pages.MoveNext())
                {
                    return new List<DiscoveredDevice>();
                }

                return CollectWindow(pages.Current.ToList(), offset % limit, limit, () => pages.MoveNext() ? pages.Current.ToList() : null);
            }
        }

        /// <summary>Up to <paramref name="max"/> scans (clamped to 1..100), newest Started At first.</summary>
        public static IReadOnlyList<DiscoveryScan> ReadLatestScans(this IDiscoveryScanRepository repository, int max)
        {
            max = Math.Min(Math.Max(max, 1), 100);
            var query = new TRUEFilterElement<DiscoveryScan>().ToQuery().OrderByDescending(DiscoveryScanExposers.StartedAt);
            return repository.ReadPaged(query, max).Take(1).SelectMany(page => page).ToList();
        }

        /// <summary>Takes <paramref name="limit"/> items from <paramref name="first"/> after <paramref name="offset"/>, topping up from at most one following page.</summary>
        public static IReadOnlyList<T> CollectWindow<T>(IReadOnlyList<T> first, int offset, int limit, Func<IReadOnlyList<T>> next)
        {
            var result = first.Skip(offset).Take(limit).ToList();
            if (result.Count < limit)
            {
                var following = next();
                if (following != null)
                {
                    result.AddRange(following.Take(limit - result.Count));
                }
            }

            return result;
        }

        private static FieldExposer OrderExposer(string orderColumn)
        {
            switch ((orderColumn ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "hostname": return DiscoveredDeviceExposers.Hostname;
                case "vendor": return DiscoveredDeviceExposers.Vendor;
                case "model": return DiscoveredDeviceExposers.Model;
                case "review state": return DiscoveredDeviceExposers.ReviewState;
                default: return DiscoveredDeviceExposers.IpSortKey;
            }
        }
    }
}
