using System.Threading.Tasks;

namespace Modbus.Core.Interfaces
{
    public interface IModbusClient
    {
        /// <summary>
        /// Connects to the Modbus device.
        /// </summary>
        Task ConnectAsync();

        /// <summary>
        /// Closes the connection.
        /// </summary>
        Task DisconnectAsync();

        /// <summary>
        /// Sends a raw Modbus packet.
        /// </summary>
        /// <param name="packet">The byte array to send.</param>
        Task<byte[]> SendAsync(byte[] packet);

        /// <summary>
        /// Connection state.
        /// </summary>
        bool IsConnected { get; }
    }
}
