using System;
using System.Collections.Generic;

using Modbus.Protocol.Functions;
using Modbus.Protocol.Helpers;

namespace Modbus.Protocol.Builders
{
    /// <summary>
    /// Builds a Modbus request (turns it into a byte array).
    ///
    /// KEY CONCEPT: a Modbus packet consists of two layers.
    ///
    /// 1) PDU (Protocol Data Unit): the content. [FunctionCode][Data...]
    ///    This part is the SAME in both TCP and RTU.
    ///
    /// 2) ADU (Application Data Unit): the wrapped form of the PDU. The envelope.
    ///    This part DIFFERS between TCP and RTU:
    ///      - RTU: [SlaveId][PDU][CRC-Low][CRC-High]   (serial line / cable)
    ///      - TCP: [MBAP Header][UnitId][PDU]          (Ethernet / IP)
    ///
    /// Modbus TCP has no CRC; it uses an "MBAP Header" instead. This class separates the
    /// two correctly.
    /// </summary>
    public class PacketBuilder
    {
        // ================================================================
        // STEP 1: helpers that build the PDU (content)
        // ================================================================

        /// <summary>
        /// Builds the PDU for "read" requests (Read Coils / Read Holding Registers, etc.).
        /// Structure: [FunctionCode][StartAddress Hi][Lo][Quantity Hi][Lo]
        /// </summary>
        /// <param name="function">Which read function (01, 02, 03, 04).</param>
        /// <param name="startAddress">First register/coil address.</param>
        /// <param name="quantity">How many to read.</param>
        public byte[] BuildReadPdu(ModbusFunctionCode function, ushort startAddress, ushort quantity)
        {
            // A List<byte> makes it easy to add bytes one at a time.
            List<byte> pdu = new();

            // Byte 1: function code (cast the enum to a byte).
            pdu.Add((byte)function);

            // Bytes 2-3: start address. Split the 16-bit value into two bytes.
            // ">> 8" takes the high 8 bits (high byte). Modbus is Big-Endian:
            // the high byte comes first, then the low byte.
            pdu.Add((byte)(startAddress >> 8)); // High byte
            pdu.Add((byte)(startAddress));      // Low byte (only the low 8 bits remain after the cast)

            // Bytes 4-5: quantity (how many to read), again high + low.
            pdu.Add((byte)(quantity >> 8));
            pdu.Add((byte)(quantity));

            return pdu.ToArray();
        }

        /// <summary>
        /// Builds the PDU for "write single value" requests (Write Single Register / Write Single Coil).
        /// Structure: [FunctionCode][Address Hi][Lo][Value Hi][Lo]
        /// (For writes the last two bytes are the "value to write", not a "quantity". Same
        /// structure, different meaning.)
        /// </summary>
        public byte[] BuildWriteSinglePdu(ModbusFunctionCode function, ushort address, ushort value)
        {
            List<byte> pdu = new();
            pdu.Add((byte)function);
            pdu.Add((byte)(address >> 8));
            pdu.Add((byte)(address));
            pdu.Add((byte)(value >> 8));
            pdu.Add((byte)(value));
            return pdu.ToArray();
        }

        /// <summary>
        /// Builds the PDU for an FC16 Write Multiple Registers request.
        /// Structure:
        /// [0x10][Start Hi][Lo][Quantity Hi][Lo][Byte Count][Value1 Hi][Lo]...
        /// </summary>
        public byte[] BuildWriteMultipleRegistersPdu(
            ushort startAddress,
            IReadOnlyList<ushort> values)
        {
            if (values == null)
                throw new ArgumentNullException(nameof(values));

            if (values.Count < 1 || values.Count > 123)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(values),
                    "FC16 can write between 1 and 123 registers in a single request.");
            }

            List<byte> pdu = new();
            pdu.Add((byte)ModbusFunctionCode.WriteMultipleRegisters);
            pdu.Add((byte)(startAddress >> 8));
            pdu.Add((byte)startAddress);

            ushort quantity = (ushort)values.Count;
            pdu.Add((byte)(quantity >> 8));
            pdu.Add((byte)quantity);
            pdu.Add((byte)(quantity * 2));

            foreach (ushort value in values)
            {
                pdu.Add((byte)(value >> 8));
                pdu.Add((byte)value);
            }

            return pdu.ToArray();
        }

        /// <summary>
        /// Builds the PDU for an FC15 Write Multiple Coils request.
        /// Structure:
        /// [0x0F][Start Hi][Lo][Quantity Hi][Lo][Byte Count][CoilByte1]...
        /// The coils are packed low bit first inside each byte.
        /// </summary>
        public byte[] BuildWriteMultipleCoilsPdu(
            ushort startAddress,
            IReadOnlyList<bool> coils)
        {
            if (coils == null)
                throw new ArgumentNullException(nameof(coils));

            if (coils.Count < 1 || coils.Count > 1968)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(coils),
                    "FC15 can write between 1 and 1968 coils in a single request.");
            }

            int byteCount = (coils.Count + 7) / 8;
            byte[] coilBytes = new byte[byteCount];
            for (int i = 0; i < coils.Count; i++)
            {
                if (coils[i])
                    coilBytes[i / 8] |= (byte)(1 << (i % 8));
            }

            List<byte> pdu = new();
            pdu.Add((byte)ModbusFunctionCode.WriteMultipleCoils);
            pdu.Add((byte)(startAddress >> 8));
            pdu.Add((byte)startAddress);

            ushort quantity = (ushort)coils.Count;
            pdu.Add((byte)(quantity >> 8));
            pdu.Add((byte)quantity);
            pdu.Add((byte)byteCount);
            pdu.AddRange(coilBytes);

            return pdu.ToArray();
        }

        // ================================================================
        // STEP 2: wrap the PDU in an envelope (RTU or TCP)
        // ================================================================

        /// <summary>
        /// Wraps the PDU in an RTU frame: [SlaveId][PDU][CRC-Low][CRC-High]
        /// Used for serial-port (COM / RS485) communication.
        /// </summary>
        public byte[] WrapRtu(byte slaveId, byte[] pdu)
        {
            List<byte> frame = new();

            // Put the device address first.
            frame.Add(slaveId);

            // Then the PDU (content).
            frame.AddRange(pdu);

            // Compute the CRC over ALL the bytes added so far.
            ushort crc = CRC16.Calculate(frame.ToArray());

            // Modbus RTU sends the CRC low byte first, then high byte (Little-Endian!).
            // Note: the address is Big-Endian but the CRC is Little-Endian. That is the standard.
            frame.Add((byte)(crc & 0xFF)); // Low byte
            frame.Add((byte)(crc >> 8));   // High byte

            return frame.ToArray();
        }

        /// <summary>
        /// Wraps the PDU in a TCP (MBAP) frame.
        /// MBAP Header = Modbus Application Protocol header, 7 bytes:
        ///   [Transaction Id Hi][Lo]  -> request/response matching number
        ///   [Protocol Id Hi][Lo]     -> always 0 for Modbus
        ///   [Length Hi][Lo]          -> number of bytes that FOLLOW (UnitId + PDU)
        ///   [Unit Id]                -> device address (the equivalent of the RTU SlaveId)
        /// The PDU follows. TCP has NO CRC (TCP does its own verification).
        /// </summary>
        public byte[] WrapTcp(ushort transactionId, byte unitId, byte[] pdu)
        {
            List<byte> frame = new();

            // Transaction Id (2 bytes): lets us know which request a response belongs to.
            frame.Add((byte)(transactionId >> 8));
            frame.Add((byte)(transactionId));

            // Protocol Id (2 bytes): fixed 0x0000 for Modbus.
            frame.Add(0x00);
            frame.Add(0x00);

            // Length (2 bytes): number of bytes AFTER this field = 1 (UnitId) + PDU length.
            ushort length = (ushort)(1 + pdu.Length);
            frame.Add((byte)(length >> 8));
            frame.Add((byte)(length));

            // Unit Id (1 byte): the target device.
            frame.Add(unitId);

            // Finally the content (PDU).
            frame.AddRange(pdu);

            return frame.ToArray();
        }
    }
}
