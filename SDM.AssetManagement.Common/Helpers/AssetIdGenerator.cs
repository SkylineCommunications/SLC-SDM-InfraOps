namespace Skyline.DataMiner.SDM.AssetManagement.Helpers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using Skyline.DataMiner.Net.Messages.SLDataGateway;
    using Skyline.DataMiner.SDM;
    using Skyline.DataMiner.SDM.AssetManagement.Models;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Extensions;

    /// <summary>
    /// Sequential Asset IDs based on the Asset Manager app settings.
    /// The ID is composed as <c>{AssetClassName}-{sequence}</c>, where the sequence is zero-padded to the configured minimum digits.
    /// IDs are allocated by the Asset repository on create; consumers only preview them with <see cref="PeekNextAssetId"/>.
    /// </summary>
    public static class AssetIdGenerator
    {
        public const string Separator = "-";

        public const long DefaultNextSequence = 1;
        public const long DefaultIncrement = 1;
        public const long DefaultMinimumDigits = 4;

        private const int MaxAttempts = 10000;
        private const int MaxMinimumDigits = 18;
        private const int CandidateBatchSize = 50;

        // shortcut: per-process lock, two DMAs can pick the same ID (DB uniqueness then rejects the save); upgrade to a DOM-level compare-and-swap if multi-DMA allocation becomes common.
        private static readonly object Lock = new object();

        /// <summary>
        /// Checks if automatic Asset ID generation is enabled in the Asset Manager app settings.
        /// </summary>
        /// <exception cref="InvalidOperationException">More than one Asset Manager app settings instance exists.</exception>
        public static bool IsAutoAssetIdEnabled(this IAssetManagementApiHelper api)
        {
            if (api == null)
            {
                throw new ArgumentNullException(nameof(api));
            }

            return ReadSettings(api)?.EnableAutoAssetId ?? false;
        }

        /// <summary>
        /// Returns the Asset ID the next created asset of the given Asset Class would get, without reserving it.
        /// For display only: another create can take it first.
        /// </summary>
        /// <param name="api">The Asset Management API helper.</param>
        /// <param name="assetClassName">The name of the Asset Class used as prefix.</param>
        /// <returns>The next free Asset ID, or <see langword="null"/> if automatic generation is not enabled.</returns>
        /// <exception cref="ArgumentException">The Asset Class name is empty.</exception>
        public static string PeekNextAssetId(this IAssetManagementApiHelper api, string assetClassName)
        {
            if (api == null)
            {
                throw new ArgumentNullException(nameof(api));
            }

            var prefix = RequirePrefix(assetClassName);
            var settings = ReadSettings(api);
            if (settings == null || !settings.EnableAutoAssetId)
            {
                return null;
            }

            var sequence = new Sequence(settings);
            return sequence.NextFree(api, prefix);
        }

        /// <summary>
        /// Composes an Asset ID from the Asset Class name and a sequence number.
        /// </summary>
        public static string Compose(string assetClassName, long sequence, int minimumDigits)
        {
            return $"{SanitizePrefix(assetClassName)}{Separator}{sequence.ToString($"D{minimumDigits}")}";
        }

        /// <summary>
        /// Removes every character that is not a letter or digit, so the Asset Class name can be safely used as ID prefix.
        /// </summary>
        public static string SanitizePrefix(string assetClassName)
        {
            if (string.IsNullOrWhiteSpace(assetClassName))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(assetClassName.Length);
            foreach (char c in assetClassName)
            {
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(c);
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// Reserves one free Asset ID per Asset Class name (in order) and persists the advanced sequence once.
        /// </summary>
        /// <exception cref="InvalidOperationException">Automatic generation is disabled, or no free ID was found.</exception>
        internal static IReadOnlyList<string> AllocateAssetIds(IAssetManagementApiHelper api, IReadOnlyList<string> assetClassNames)
        {
            if (api == null)
            {
                throw new ArgumentNullException(nameof(api));
            }

            var prefixes = assetClassNames.Select(RequirePrefix).ToList();

            lock (Lock)
            {
                var settings = ReadSettings(api);
                if (settings == null || !settings.EnableAutoAssetId)
                {
                    throw new InvalidOperationException("Cannot allocate an Asset ID: automatic Asset ID generation is not enabled.");
                }

                var sequence = new Sequence(settings);
                var ids = new List<string>(prefixes.Count);
                foreach (var prefix in prefixes)
                {
                    // The counter only moves up, so IDs issued earlier in this bulk are never candidates again.
                    ids.Add(sequence.NextFree(api, prefix));
                }

                settings.AssetIdNextSequence = sequence.Next;
                api.AppSettings.Update(settings);

                return ids;
            }
        }

        private static AssetManagerAppSettings ReadSettings(IAssetManagementApiHelper api)
        {
            try
            {
                return api.AppSettings.Read(new TRUEFilterElement<AssetManagerAppSettings>()).SingleOrDefault();
            }
            catch (InvalidOperationException ex)
            {
                throw new InvalidOperationException("More than one Asset Manager app settings instance exists. Exactly one is expected.", ex);
            }
        }

        // Exact-match lookup of a batch of candidate IDs: indexed, and never returns more rows than candidates.
        private static HashSet<string> ReadUsedIds(IAssetManagementApiHelper api, IReadOnlyCollection<string> candidates)
        {
            return new HashSet<string>(
                api.Assets.ReadByBigOrFilter(candidates, id => AssetExposers.AssetId.Equal(id)).Select(asset => asset.AssetID),
                StringComparer.OrdinalIgnoreCase);
        }

        private static string RequirePrefix(string assetClassName)
        {
            var prefix = SanitizePrefix(assetClassName);
            if (string.IsNullOrWhiteSpace(prefix))
            {
                throw new ArgumentException("An Asset Class name is required to generate an Asset ID.", nameof(assetClassName));
            }

            return prefix;
        }

        private sealed class Sequence
        {
            private readonly long _increment;
            private readonly int _minimumDigits;

            internal Sequence(AssetManagerAppSettings settings)
            {
                // Values that are not set (zero or negative) fall back to the Default* constants.
                Next = settings.AssetIdNextSequence > 0 ? settings.AssetIdNextSequence : DefaultNextSequence;
                _increment = settings.AssetIdIncrement > 0 ? settings.AssetIdIncrement : DefaultIncrement;
                _minimumDigits = (int)Math.Min(settings.AssetIdMinimumDigits > 0 ? settings.AssetIdMinimumDigits : DefaultMinimumDigits, MaxMinimumDigits);
            }

            internal long Next { get; private set; }

            // First unused ID at or above the counter. Candidates are checked in batches; the counter only moves up.
            internal string NextFree(IAssetManagementApiHelper api, string prefix)
            {
                for (int checkedCount = 0; checkedCount < MaxAttempts; checkedCount += CandidateBatchSize)
                {
                    var candidates = new List<string>(CandidateBatchSize);
                    var sequence = Next;
                    for (int i = 0; i < CandidateBatchSize; i++)
                    {
                        candidates.Add(Compose(prefix, sequence, _minimumDigits));
                        sequence += _increment;
                    }

                    var used = ReadUsedIds(api, candidates);
                    foreach (var id in candidates)
                    {
                        Next += _increment;
                        if (!used.Contains(id))
                        {
                            return id;
                        }
                    }
                }

                throw new InvalidOperationException($"Could not find a free Asset ID for '{prefix}' after {MaxAttempts} attempts.");
            }
        }
    }
}
