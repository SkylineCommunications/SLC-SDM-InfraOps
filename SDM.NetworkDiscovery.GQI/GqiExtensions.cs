namespace Skyline.DataMiner.SDM.NetworkDiscovery.GQI
{
    using System;

    using Skyline.DataMiner.Analytics.GenericInterface;
    using Skyline.DataMiner.SDM.NetworkDiscovery.Helpers;

    /// <summary>
    /// Provides extension methods for obtaining a network discovery API helper from GQIDMS and OnInitInputArgs instances.
    /// </summary>
    public static class GqiExtensions
    {
        /// <summary>Creates a network discovery API helper over the GQI connection.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="dms"/> is <c>null</c>.</exception>
        public static INetworkDiscoveryApiHelper GetNetworkDiscoveryApiHelper(this GQIDMS dms)
        {
            if (dms is null)
            {
                throw new ArgumentNullException(nameof(dms), "dms cannot be null.");
            }

            return new NetworkDiscoveryApiHelper(dms.GetConnection());
        }

        /// <summary>Creates a network discovery API helper over the GQI connection.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="args"/> is <c>null</c>.</exception>
        public static INetworkDiscoveryApiHelper GetNetworkDiscoveryApiHelper(this OnInitInputArgs args)
        {
            if (args is null)
            {
                throw new ArgumentNullException(nameof(args), "OnInitInputArgs cannot be null.");
            }

            return GetNetworkDiscoveryApiHelper(args.DMS);
        }
    }
}
