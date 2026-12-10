namespace Skyline.DataMiner.SDM.AssetManagement.Common.Validation
{
    using System.Collections.Generic;

    using Skyline.DataMiner.SDM.AssetManagement.Models;

    using Skyline.DataMiner.SDM.FacilityManagement.Models;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Validations;

    using static Skyline.DataMiner.SDM.FacilityManagement.Validation.RackValidationHandler;


    internal static class RackPlacementValidation
    {
        #region Rack Space Validation - Internal Helpers

        /// <summary>
        /// Validates position and bounds are valid.
        /// Internal helper for basic position checks.
        /// </summary>
        internal static bool CheckAssetConflicts(
            SharedMappers.DomIds.SlcFacility_Management.Enums.RackpositionenumEnum rackPosition,
            long startPosition,
            long endPosition,
            Asset currentAsset,
            List<(Asset Asset, int Position, int HeightU)> occupiedAssets,
            out ValidationResult result)
        {
            result = new ValidationResult();

            if (occupiedAssets == null)
            {
                return result.IsValid;
            }

            foreach (var occupied in occupiedAssets)
            {
                if (currentAsset != null && occupied.Asset.Identifier == currentAsset.Identifier)
                {
                    continue;
                }

                var (occupiedStart, occupiedEnd) = CalculateOccupiedRange(rackPosition, occupied.Position, occupied.HeightU);

                if (DoRangesOverlap(startPosition, endPosition, occupiedStart, occupiedEnd))
                {
                    result.AddFailReason(RackValidationField.RackSpaceOccupied,
                        $"Invalid Position. Rack space is already occupied by asset '{occupied.Asset.Name}' at position {occupied.Position}.");
                    return result.IsValid;
                }
            }

            return result.IsValid;
        }

        /// <summary>
        /// Checks if a specific range conflicts with reservations.
        /// Internal helper - not meant for public use.
        /// </summary>
        internal static bool CheckReservationConflicts(
            long startPosition,
            long endPosition,
            InfraopsReservation currentReservation,
            List<(InfraopsReservation Reservation, List<(long LowerBound, long UpperBound)> Ranges)> reservations,
            out ValidationResult result)
        {
            result = new ValidationResult();

            if (reservations == null)
            {
                return result.IsValid;
            }

            foreach (var reservation in reservations)
            {
                if (currentReservation != null && reservation.Reservation.Identifier == currentReservation.Identifier)
                {
                    continue;
                }

                foreach (var range in reservation.Ranges)
                {
                    long reservedStart = range.LowerBound - 1;
                    long reservedEnd = range.UpperBound;

                    if (DoRangesOverlap(startPosition, endPosition, reservedStart, reservedEnd))
                    {
                        result.AddFailReason(RackValidationField.RackSpacePosition,
                            $"Invalid Position. Rack space is already reserved (units {range.LowerBound}-{range.UpperBound}).");
                        return result.IsValid;
                    }
                }
            }

            return result.IsValid;
        }

        /// <summary>
        /// Calculates the occupied range (start and end positions) based on rack numbering scheme.
        /// Internal helper for position calculations.
        /// </summary>
        internal static (long StartPosition, long EndPosition) CalculateOccupiedRange(
            SharedMappers.DomIds.SlcFacility_Management.Enums.RackpositionenumEnum rackPosition,
            int position,
            int heightU)
        {
            int zeroBasedPosition = position - 1;
            long startPosition;

            if (rackPosition == SharedMappers.DomIds.SlcFacility_Management.Enums.RackpositionenumEnum.Top)
            {
                startPosition = zeroBasedPosition - (heightU - 1);
            }
            else
            {
                startPosition = zeroBasedPosition;
            }

            long endPosition = startPosition + heightU;

            return (startPosition, endPosition);
        }

        /// <summary>
        /// Validates position and bounds are valid.
        /// Internal helper for basic position checks.
        /// </summary>
        internal static bool ValidatePositionAndBounds(
            Rack rack,
            int position,
            int heightU,
            out ValidationResult result)
        {
            result = new ValidationResult();

            if (position <= 0)
            {
                result.AddFailReason(RackValidationField.RackSpacePosition,
                    "Invalid Position. Position must be greater than 0.");
                return result.IsValid;
            }

            if (heightU <= 0)
            {
                result.AddFailReason(RackValidationField.RackSpacePosition,
                    "Invalid Height. Height (U) must be greater than 0.");
                return result.IsValid;
            }

            var (startPos, endPos) = CalculateOccupiedRange(rack.Position.Value, position, heightU);

            if (startPos < 0 || endPos > rack.Capacity.MaximumRackCapacity)
            {
                result.AddFailReason(RackValidationField.RackSpacePosition,
                    $"Invalid Position {position}. Extends beyond rack boundaries (Rack has {rack.Capacity.MaximumRackCapacity} units).");
                return result.IsValid;
            }

            return result.IsValid;
        }

        #endregion

        #region Rack Space Validation - Public API

        /// <summary>
        /// Validates if an asset can be placed at the specified position in the rack.
        /// Public API for asset placement validation.
        /// </summary>
        public static bool IsAssetPlacementValid(
            Rack rack,
            int assetPosition,
            int assetHeightU,
            Asset currentAsset,
            List<(Asset Asset, int Position, int HeightU)> occupiedAssets,
            List<(InfraopsReservation Reservation, List<(long LowerBound, long UpperBound)> Ranges)> reservations,
            out ValidationResult result)
        {
            result = new ValidationResult();

            // Basic position validation
            if (!ValidatePositionAndBounds(rack, assetPosition, assetHeightU, out var boundsResult))
            {
                result = boundsResult;
                return result.IsValid;
            }

            var (startPos, endPos) = CalculateOccupiedRange(rack.Position.Value, assetPosition, assetHeightU);

            // Check asset conflicts
            if (!CheckAssetConflicts(rack.Position.Value, startPos, endPos, currentAsset, occupiedAssets, out var assetConflict))
            {
                result = assetConflict;
                return result.IsValid;
            }

            // Check reservation conflicts
            if (!CheckReservationConflicts(startPos, endPos, null, reservations, out var reservationConflict))
            {
                result = reservationConflict;
                return result.IsValid;
            }

            return result.IsValid;
        }

        /// <summary>
        /// Validates if a reservation can be placed at the specified ranges in the rack.
        /// Public API for reservation placement validation.
        /// </summary>
        internal static ValidationResult ValidateReservationPlacement(
            Rack rack,
            InfraopsReservation currentReservation,
            List<(Asset Asset, int Position, int HeightU)> occupiedAssets,
            List<(InfraopsReservation Reservation, List<(long LowerBound, long UpperBound)> Ranges)> otherReservations)
        {
            var result = new ValidationResult();

            foreach (var range in currentReservation.ReservedPositions)
            {
                if (range?.LowerBound == null || range.UpperBound == null)
                {
                    result.AddFailReason(RackValidationField.RackSpacePosition,
                        "Invalid Reservation Range. A reserved position range or one of its bounds is missing.");
                    continue;
                }

                long lower = range.LowerBound.Value;
                long upper = range.UpperBound.Value;
                if (lower < 1 || upper < lower || upper > rack.Capacity.MaximumRackCapacity)
                {
                    result.AddFailReason(RackValidationField.RackSpacePosition,
                        $"Invalid Reservation Range. Both bounds must be ordered and within 1-{rack.Capacity.MaximumRackCapacity}.");
                    continue;
                }

                // Reservation endpoints are slot labels, not an asset anchor and height.
                long start = lower - 1;
                if (!CheckAssetConflicts(rack.Position.Value, start, upper, null, occupiedAssets, out var assetConflict))
                {
                    result.AddFailuresFrom(assetConflict);
                    continue;
                }

                if (!CheckReservationConflicts(start, upper, currentReservation, otherReservations, out var reservationConflict))
                {
                    result.AddFailuresFrom(reservationConflict);
                }
            }

            return result;
        }

        #endregion

        #region Range Overlap Logic

        /// <summary>
        /// Checks if two ranges overlap.
        /// ⚠️ WARNING: For asset positions, use DoAssetsOverlap() instead.
        /// This method should only be used with pre-calculated ranges (e.g., reservations).
        /// </summary>
        /// <remarks>
        /// This method expects ranges that have already been calculated.
        /// For asset positions, you MUST call CalculateOccupiedRange() first,
        /// or use DoAssetsOverlap() which handles this automatically.
        /// </remarks>
        /// <param name="start1">Start position of first range (inclusive).</param>
        /// <param name="end1">End position of first range (exclusive).</param>
        /// <param name="start2">Start position of second range (inclusive).</param>
        /// <param name="end2">End position of second range (exclusive).</param>
        /// <returns>True if ranges overlap, false otherwise.</returns>
        internal static bool DoRangesOverlap(long start1, long end1, long start2, long end2)
        {
            return start1 < end2 && end1 > start2;
        }

        /// <summary>
        /// Checks if two assets overlap in rack space.
        /// This is the PREFERRED method for checking asset overlap.
        /// Automatically handles rack position numbering (Top/Bottom).
        /// </summary>
        /// <param name="rackPosition">Rack position enum (Top or Bottom numbering).</param>
        /// <param name="position1">First asset's rack position.</param>
        /// <param name="heightU1">First asset's height in rack units.</param>
        /// <param name="position2">Second asset's rack position.</param>
        /// <param name="heightU2">Second asset's height in rack units.</param>
        /// <returns>True if assets overlap, false otherwise.</returns>
        public static bool DoAssetsOverlap(
            SharedMappers.DomIds.SlcFacility_Management.Enums.RackpositionenumEnum rackPosition,
            int position1,
            int heightU1,
            int position2,
            int heightU2)
        {
            var (start1, end1) = CalculateOccupiedRange(rackPosition, position1, heightU1);
            var (start2, end2) = CalculateOccupiedRange(rackPosition, position2, heightU2);
            return DoRangesOverlap(start1, end1, start2, end2);
        }

        #endregion
    }
}
