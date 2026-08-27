namespace Modbus.App.Models
{
    /// <summary>
    /// The on-screen representation of a SINGLE byte in a raw Modbus packet.
    ///
    /// This is the most concrete answer to "what is happening on the wire?": it shows every
    /// byte in order, together with its hex, binary and meaning.
    /// </summary>
    public sealed class FrameByteItem
    {
        /// <summary>Index of the byte in the packet (starts at 0).</summary>
        public int Offset { get; init; }

        /// <summary>Hex representation of the byte. Example: 0x03</summary>
        public string Hex { get; init; } = string.Empty;

        /// <summary>Decimal representation of the byte. Example: 3</summary>
        public int Decimal { get; init; }

        /// <summary>8-bit binary representation of the byte. Example: 0000 0011</summary>
        public string Binary { get; init; } = string.Empty;

        /// <summary>The role of this byte in the Modbus protocol.</summary>
        public string Meaning { get; init; } = string.Empty;
    }
}
