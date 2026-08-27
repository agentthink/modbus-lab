using System.Collections.Generic;

namespace Modbus.App.Models
{
    /// <summary>
    /// Serializable form of a single register, used when saving/loading a register map to
    /// a JSON file. It is a plain data-only mirror of DeviceRegisterDefinition (no events).
    /// </summary>
    public sealed class RegisterDto
    {
        public int LogicalAddress { get; set; }
        public int PduAddress { get; set; }
        public string RegisterType { get; set; } = "Holding"; // "Holding" or "Input"
        public string Name { get; set; } = string.Empty;
        public string DataType { get; set; } = "UInt16";
        public double Scale { get; set; } = 1.0;
        public string Unit { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool Writable { get; set; } = true;
        public ushort RawValue { get; set; }
    }

    /// <summary>
    /// Root object of a saved register-map file: a format version plus the register list.
    /// </summary>
    public sealed class RegisterMapFile
    {
        public int Version { get; set; } = 1;
        public List<RegisterDto> Registers { get; set; } = new();
    }
}
