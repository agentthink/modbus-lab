namespace Modbus.Protocol.Functions
{
    /// <summary>
    /// List of Modbus function codes.
    ///
    /// In Modbus every request carries a function code. This code tells the other side
    /// "what do I want to do?" — for example: read a register, write a coil, etc.
    ///
    /// ": byte" means these enum values take 1 byte in memory. That matters because the
    /// function code is exactly 1 byte in a Modbus packet.
    ///
    /// Modbus terms:
    /// - Coil            : 1-bit READ/WRITE value (e.g. relay on/off). 0 or 1.
    /// - Discrete Input  : 1-bit READ-ONLY value (e.g. a button state).
    /// - Holding Register: 16-bit READ/WRITE value (e.g. a set-point temperature).
    /// - Input Register  : 16-bit READ-ONLY value (e.g. a measured temperature).
    /// </summary>
    public enum ModbusFunctionCode : byte
    {
        ReadCoils = 1,               // 0x01: read coils (bits)
        ReadDiscreteInputs = 2,      // 0x02: read discrete inputs (bits, read-only)
        ReadHoldingRegisters = 3,    // 0x03: read holding registers (16-bit)
        ReadInputRegisters = 4,      // 0x04: read input registers (16-bit, read-only)
        WriteSingleCoil = 5,         // 0x05: write a single coil
        WriteSingleRegister = 6,     // 0x06: write a single register (16-bit)
        WriteMultipleCoils = 15,     // 0x0F: write multiple coils
        WriteMultipleRegisters = 16  // 0x10: write multiple registers
    }
}
