using System;
using System.Collections.Generic;

using Modbus.Protocol.Helpers;
using Modbus.Protocol.Packets;

namespace Modbus.Protocol.Parsers
{
    /// <summary>
    /// Turns the raw response bytes from the other device into something "meaningful".
    ///
    /// We sent a request and the device returned a byte array. But those bytes do not mean
    /// anything on their own. Here we parse them:
    ///  - is there an error? (exception response)
    ///  - what are the register values that were read?
    /// </summary>
    public class ResponseParser
    {
        /// <summary>
        /// Parses a TCP response. A TCP response also starts with an MBAP header:
        /// [TxId Hi][Lo][Proto Hi][Lo][Len Hi][Lo][UnitId][FunctionCode][Data...]
        /// So the first 6 bytes are the header, byte 7 is the UnitId, byte 8 is the function code.
        /// </summary>
        public ModbusPacket ParseTcpResponse(byte[] response)
        {
            // Must be at least 8 bytes (7 MBAP + at least 1 function code). Otherwise it is malformed.
            if (response == null || response.Length < 8)
                throw new Exception("The TCP response is too short / malformed.");

            ModbusPacket packet = new();
            packet.RawData = response;

            packet.TransactionId = (ushort)((response[0] << 8) | response[1]);
            packet.ProtocolId = (ushort)((response[2] << 8) | response[3]);
            packet.Length = (ushort)((response[4] << 8) | response[5]);

            if (packet.ProtocolId != 0)
                throw new Exception("Invalid Modbus TCP Protocol ID.");

            if (packet.Length != response.Length - 6)
                throw new Exception("The Modbus TCP Length field does not match the actual packet length.");

            // In MBAP the UnitId is byte 7 (index 6).
            packet.SlaveId = response[6];

            // The function code is byte 8 (index 7).
            packet.FunctionCode = response[7];

            // Everything after byte 8 is the "data" part. Copy it into a separate array.
            int dataLength = response.Length - 8;
            packet.Data = new byte[dataLength];
            Array.Copy(response, 8, packet.Data, 0, dataLength);

            return packet;
        }

        /// <summary>
        /// Parses an RTU response. An RTU response is:
        /// [SlaveId][FunctionCode][Data...][CRC-Low][CRC-High]
        /// The first byte is the address, the second the function, the last 2 bytes the CRC.
        /// </summary>
        public ModbusPacket ParseRtuResponse(byte[] response)
        {
            // The shortest valid Modbus RTU exception response is 5 bytes:
            // [Unit][Function|0x80][Exception][CRC Low][CRC High]
            if (response == null || response.Length < 5)
                throw new Exception("The RTU response is too short / malformed.");

            int payloadLength = response.Length - 2;
            byte[] withoutCrc = new byte[payloadLength];
            Array.Copy(response, withoutCrc, payloadLength);

            ushort calculatedCrc = CRC16.Calculate(withoutCrc);
            ushort receivedCrc = (ushort)(response[^2] | (response[^1] << 8));

            if (calculatedCrc != receivedCrc)
            {
                throw new Exception(
                    $"RTU CRC error. Calculated: 0x{calculatedCrc:X4}, " +
                    $"received: 0x{receivedCrc:X4}.");
            }

            ModbusPacket packet = new();
            packet.RawData = response;
            packet.SlaveId = response[0];
            packet.FunctionCode = response[1];

            // Data = the frame minus the first 2 bytes (address+function) and the last 2 (CRC).
            int dataLength = response.Length - 4;
            packet.Data = new byte[dataLength];
            Array.Copy(response, 2, packet.Data, 0, dataLength);

            return packet;
        }

        /// <summary>
        /// Returns the register values from a "Read Holding/Input Register" response.
        ///
        /// The "Data" part of this response is structured as:
        ///   [ByteCount][Reg1 Hi][Reg1 Lo][Reg2 Hi][Reg2 Lo]...
        /// The first byte says how many data bytes follow; then each register is 2 bytes.
        /// </summary>
        public ushort[] ReadRegisterValues(ModbusPacket packet)
        {
            // Nothing to read if the data is empty.
            if (packet.Data.Length < 1)
                return Array.Empty<ushort>();

            // First byte: the total number of data bytes.
            int byteCount = packet.Data[0];

            if (byteCount == 0 || byteCount % 2 != 0)
                throw new Exception("Invalid Byte Count in the register response.");

            if (packet.Data.Length != byteCount + 1)
            {
                throw new Exception(
                    $"The register response has too little or too much data. " +
                    $"Byte Count: {byteCount}, actual data: {packet.Data.Length - 1} bytes.");
            }

            // Each register is 2 bytes, so the register count = byteCount / 2.
            int registerCount = byteCount / 2;
            ushort[] values = new ushort[registerCount];

            for (int i = 0; i < registerCount; i++)
            {
                // Since Data[0] is the byteCount, the actual data starts at index 1.
                int hiIndex = 1 + (i * 2);     // high byte
                int loIndex = hiIndex + 1;     // low byte

                // Combine the two bytes into a single 16-bit value (Big-Endian):
                // shift the high byte 8 bits left, then add the low byte.
                values[i] = (ushort)((packet.Data[hiIndex] << 8) | packet.Data[loIndex]);
            }

            return values;
        }

        /// <summary>
        /// Converts an FC01/FC02 bit-read response into a bool array.
        /// Per the Modbus rule, the bits are ordered within each byte from the low bit to the high bit.
        /// </summary>
        public bool[] ReadBitValues(ModbusPacket packet, int requestedQuantity)
        {
            if (requestedQuantity < 1 || requestedQuantity > 2000)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(requestedQuantity),
                    "The bit-read quantity must be between 1 and 2000.");
            }

            if (packet.Data.Length < 1)
                throw new Exception("The bit-read response has no Byte Count field.");

            int byteCount = packet.Data[0];
            int expectedByteCount = (requestedQuantity + 7) / 8;

            if (byteCount != expectedByteCount)
            {
                throw new Exception(
                    $"Invalid Byte Count in the bit response. " +
                    $"Expected: {expectedByteCount}, received: {byteCount}.");
            }

            if (packet.Data.Length != byteCount + 1)
            {
                throw new Exception(
                    $"The bit response has too little or too much data. " +
                    $"Byte Count: {byteCount}, actual data: {packet.Data.Length - 1} bytes.");
            }

            bool[] values = new bool[requestedQuantity];

            for (int i = 0; i < requestedQuantity; i++)
            {
                int byteIndex = 1 + (i / 8);
                int bitIndex = i % 8;
                values[i] = (packet.Data[byteIndex] & (1 << bitIndex)) != 0;
            }

            return values;
        }

        /// <summary>
        /// Validates the address and value in FC05/FC06 responses.
        /// </summary>
        public (ushort Address, ushort Value) ReadWriteSingleConfirmation(ModbusPacket packet)
        {
            if (packet.Data.Length != 4)
                throw new Exception("The single-write acknowledgement data length must be 4 bytes.");

            ushort address = (ushort)((packet.Data[0] << 8) | packet.Data[1]);
            ushort value = (ushort)((packet.Data[2] << 8) | packet.Data[3]);
            return (address, value);
        }

        /// <summary>
        /// Returns the start address and the number of written registers from an FC16 response.
        /// </summary>
        public (ushort StartAddress, ushort Quantity) ReadWriteMultipleConfirmation(
            ModbusPacket packet)
        {
            if (packet.Data.Length != 4)
                throw new Exception("The FC16 acknowledgement data length must be 4 bytes.");

            ushort startAddress = (ushort)((packet.Data[0] << 8) | packet.Data[1]);
            ushort quantity = (ushort)((packet.Data[2] << 8) | packet.Data[3]);
            return (startAddress, quantity);
        }

        /// <summary>
        /// Tells whether the response is an ERROR (exception) response.
        /// On an error, the device sets the most-significant bit of the function code, i.e.
        /// 0x80 is added to the original code (e.g. 0x03 -> 0x83).
        /// </summary>
        public bool IsErrorResponse(ModbusPacket packet)
        {
            // 0x80 = 1000 0000. If this bit is set, there is an error.
            return (packet.FunctionCode & 0x80) != 0;
        }
    }
}
