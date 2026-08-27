namespace Modbus.App.Models
{
    /// <summary>
    /// Model that gathers the connection settings entered in the UI in one place.
    /// </summary>
    public class ConnectionSettings
    {
        // ---- Common ----
        /// <summary>Client or Server? (enum ConnectionMode)</summary>
        public ConnectionMode Mode { get; set; } = ConnectionMode.Client;

        /// <summary>TCP or RTU? (enum ProtocolType)</summary>
        public ProtocolType Protocol { get; set; } = ProtocolType.TCP;

        // ---- TCP ----
        public string IpAddress { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 502;

        // ---- RTU ----
        public string ComPort { get; set; } = "COM3";
        public int BaudRate { get; set; } = 9600;
    }
}
