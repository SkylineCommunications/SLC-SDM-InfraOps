namespace Skyline.DataMiner.SDM.NetworkDiscovery.Models
{
    using System;
    using System.Linq;

    using Skyline.DataMiner.Net.Sections;

    /// <summary>Lenient field reads used by the network discovery repositories; keeps the read rules of the former script-side store.</summary>
    internal static class DomFieldValues
    {
        /// <summary>The string value, or <c>null</c> when missing or whitespace.</summary>
        internal static string GetString(Section section, FieldDescriptorID id)
        {
            string text = Raw(section, id) as string;
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }

        /// <summary>The long value (an int is widened), or 0 when missing.</summary>
        internal static long GetLong(Section section, FieldDescriptorID id)
        {
            object value = Raw(section, id);
            if (value is long l)
            {
                return l;
            }

            return value is int i ? i : 0;
        }

        /// <summary>The value as UTC, or <c>null</c> when missing.</summary>
        internal static DateTime? GetDate(Section section, FieldDescriptorID id)
        {
            return Raw(section, id) is DateTime date ? DateTime.SpecifyKind(date, DateTimeKind.Utc) : (DateTime?)null;
        }

        /// <summary>The GUID value, or <see cref="Guid.Empty"/> when missing.</summary>
        internal static Guid GetGuid(Section section, FieldDescriptorID id)
        {
            return Raw(section, id) is Guid g ? g : Guid.Empty;
        }

        private static object Raw(Section section, FieldDescriptorID id)
        {
            return section.FieldValues.FirstOrDefault(v => v.FieldDescriptorID.Id == id.Id)?.Value?.Value;
        }
    }
}
