namespace Modbus.Communication.TCP
{
    /// <summary>
    /// Settings for a Modbus TCP connection (IP, port, timeout).
    /// This is a "settings carrier" class; it only holds data and does no work.
    /// The "= ..." values next to the properties are the DEFAULT values.
    /// </summary>
    public class TcpConnectionSettings
    {
        /// <summary>Device IP address. 127.0.0.1 = "localhost" (this computer).</summary>
        public string IpAddress { get; set; } = "127.0.0.1";

        /// <summary>TCP port. The standard port for Modbus is 502.</summary>
        public int Port { get; set; } = 502;

        /// <summary>Timeout (milliseconds). Give up if no response arrives within this time.</summary>
        public int Timeout { get; set; } = 3000;
    }
}
