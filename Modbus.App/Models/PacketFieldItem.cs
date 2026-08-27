using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Modbus.App.Models
{
    /// <summary>A human-readable representation of a single field inside a packet.</summary>
    public sealed class PacketFieldItem
    {
        public string Field { get; init; } = string.Empty;
        public string Value { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
    }
}