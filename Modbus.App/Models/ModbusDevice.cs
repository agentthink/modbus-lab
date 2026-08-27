namespace Modbus.App.Models
{
    /// <summary>
    /// Represents a device shown in the "Devices" list. It only holds data
    /// (name, address, port, protocol). String fields default to string.Empty to
    /// satisfy nullable reference-type checks.
    /// </summary>
    public class ModbusDevice
    {
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public int Port { get; set; }
        public ProtocolType Protocol { get; set; }
    }
}
