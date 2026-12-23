namespace Skyline.DataMiner.SDM.AssetManagement.Models
{
    using System;

    /// <summary>
    /// Library-internal switches that enable special paths through the Asset save validation.
    /// Bitwise: several paths can be followed at the same time.
    /// </summary>
    [Flags]
    internal enum AssetSaveFlags
    {
        None = 0,

        /// <summary>Skips only the "cannot change Location in this state" guard (leaving In Transit).</summary>
        SkipLocationEditGuard = 1 << 0,

        /// <summary>Allows an empty DestinationLocation while the asset is still In Transit.</summary>
        SkipDestinationRequired = 1 << 1,

        /// <summary>Validates the actual location even when its fields are unchanged.</summary>
        ForceActualLocationValidation = 1 << 2,

        /// <summary>Validates the destination location even when its fields are unchanged.</summary>
        ForceDestinationLocationValidation = 1 << 3,
    }
}
