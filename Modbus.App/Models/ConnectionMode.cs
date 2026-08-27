namespace Modbus.App.Models
{
    /// <summary>
    /// Which role the application is running in.
    /// Client = the requesting side (Master). Server = the responding side (Slave).
    /// </summary>
    public enum ConnectionMode
    {
        Client, // Master: sorar
        Server  // Slave: cevaplar
    }
}
