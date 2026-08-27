using System;

namespace Modbus.Protocol.Helpers
{
    /// <summary>
    /// CRC-16 calculator used in Modbus RTU frames.
    /// CRC = "Cyclic Redundancy Check".
    /// Purpose: detect whether a packet was corrupted in transit. The sender computes the
    /// CRC and appends it to the packet; the receiver runs the same calculation and, if the
    /// result matches, the packet is intact.
    ///
    /// A "static" class: called as CRC16.Calculate(...) without creating an instance.
    /// </summary>
    public static class CRC16
    {
        /// <summary>
        /// Computes the Modbus CRC-16 value for the given byte array.
        /// </summary>
        public static ushort Calculate(byte[] data)
        {
            // The Modbus standard initializes the CRC to 0xFFFF (all bits 1).
            ushort crc = 0xFFFF;

            // Process every byte in the packet one by one.
            foreach (byte b in data)
            {
                // XOR: mix the byte into the low 8 bits of the CRC.
                crc ^= b;

                // Shift 8 bits for each byte.
                for (int i = 0; i < 8; i++)
                {
                    // Is the least-significant bit (LSB) 1? (crc & 1)
                    if ((crc & 1) != 0)
                    {
                        // If 1: shift right one bit, then XOR with the Modbus polynomial 0xA001.
                        crc >>= 1;
                        crc ^= 0xA001;
                    }
                    else
                    {
                        // If 0: just shift right one bit.
                        crc >>= 1;
                    }
                }
            }

            // The result is a 16-bit CRC. In Modbus RTU it is appended to the end of the
            // packet as low byte first, then high byte.
            return crc;
        }
    }
}
