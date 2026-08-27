namespace Modbus.App.Models
{
    /// <summary>
    /// Communication path.
    /// TCP = over Ethernet/IP (IP + port). RTU = over a serial port (COM/RS485).
    /// </summary>
    public enum ProtocolType
    {
        TCP,
        RTU
    }
}
