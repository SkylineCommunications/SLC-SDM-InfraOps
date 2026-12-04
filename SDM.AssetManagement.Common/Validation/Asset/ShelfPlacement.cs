namespace Skyline.DataMiner.SDM.AssetManagement.Validation
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using SharedMappers.DomIds;
    using Skyline.DataMiner.SDM.AssetManagement.Models;

    /// <summary>Placement rules and capacity for Shelf holders, which share one slot-number sequence.</summary>
    public sealed class ShelfPlacement
    {
        private readonly HashSet<long> slots;
        private readonly HashSet<long> occupied;

        public ShelfPlacement(IEnumerable<AssetHolder> holders, IEnumerable<long?> occupiedSlots)
        {
            slots = new HashSet<long>(holders.Select(holder => holder.SlotNumber));
            occupied = new HashSet<long>(occupiedSlots.Where(slot => slot.HasValue && slots.Contains(slot.Value)).Select(slot => slot.Value));
        }

        public int TotalSlots => slots.Count;

        public int OccupiedSlots => occupied.Count;

        public IEnumerable<long> AvailableSlots => slots.Except(occupied).OrderBy(slot => slot);

        public bool ContainsSlot(long? slot) => slot.HasValue && slots.Contains(slot.Value);

        public bool IsAvailable(long? slot) => ContainsSlot(slot) && !occupied.Contains(slot.Value);

        public int CountOccupiedAfterPlacement(IEnumerable<long?> remainingSlots, long? destinationSlot) =>
            remainingSlots.Append(destinationSlot).Where(ContainsSlot).Distinct().Count();

        public static bool Fits(double? shelfHeight, double? childHeight) =>
            !(shelfHeight > 0 && childHeight > 0 && childHeight > shelfHeight);

        /// <summary>Checks an immediate move, not the creation of a future destination.</summary>
        public string GetMoveProblem(long? destinationSlot, double? shelfHeight, double? childHeight, bool occupiedByOther)
        {
            if (!ContainsSlot(destinationSlot))
                return $"The destination Shelf does not have slot '{destinationSlot}'.";

            if (occupiedByOther)
                return $"Shelf slot '{destinationSlot}' is already occupied.";

            return Fits(shelfHeight, childHeight) ? null : "The asset is too tall for the destination Shelf.";
        }

        /// <summary>Reports ambiguous slot numbers, including those preserved on legacy Shelves.</summary>
        public static IEnumerable<long> DuplicateSlotNumbers(IEnumerable<AssetHolder> holders) =>
            holders.GroupBy(holder => holder.SlotNumber).Where(group => group.Count() > 1).Select(group => group.Key);

        internal static long? FindNewDuplicate(IEnumerable<AssetHolder> holders, IEnumerable<AssetHolder> originalHolders)
        {
            var original = (originalHolders ?? Array.Empty<AssetHolder>()).ToLookup(holder => holder.SlotNumber);
            foreach (var group in holders.GroupBy(holder => holder.SlotNumber).Where(group => group.Count() > 1))
            {
                var previousRoles = new HashSet<SlcAsset_Management.Enums.HierarchyRoleEnum>(
                    original[group.Key].Select(holder => holder.HierarchyRole));
                if (group.Any(holder => !previousRoles.Contains(holder.HierarchyRole)))
                {
                    return group.Key;
                }
            }

            return null;
        }
    }
}
