using System;
using System.Collections.Generic;

using Modbus.Protocol.Functions;

namespace Modbus.Communication.Server
{
    /// <summary>
    /// The "brain" of a Modbus SLAVE. It takes an incoming PDU ([FunctionCode][Data...]),
    /// performs the operation on the shared DataStore and produces the response PDU.
    ///
    /// It is transport-independent: the RTU server (serial) uses this class. The rules
    /// (function codes, range/length checks, exception codes) are identical to the TCP
    /// server, so both transports behave the same way.
    ///
    /// Note: adding/removing the envelope (RTU CRC or TCP MBAP) is the caller's job.
    /// </summary>
    public sealed class ModbusRequestHandler
    {
        private readonly ModbusDataStore _dataStore;
        private readonly Action<string>? _log;

        public ModbusRequestHandler(ModbusDataStore dataStore, Action<string>? log = null)
        {
            _dataStore = dataStore ?? throw new ArgumentNullException(nameof(dataStore));
            _log = log;
        }

        /// <summary>Processes the incoming PDU and returns the response PDU.</summary>
        public byte[] Process(byte[] pdu)
        {
            if (pdu == null || pdu.Length == 0)
                return BuildException(0, 0x03); // Illegal Data Value

            byte function = pdu[0];

            return function switch
            {
                (byte)ModbusFunctionCode.ReadHoldingRegisters => ReadHoldingRegisters(pdu, function),
                (byte)ModbusFunctionCode.ReadInputRegisters => ReadInputRegisters(pdu, function),
                (byte)ModbusFunctionCode.ReadCoils => ReadCoils(pdu, function),
                (byte)ModbusFunctionCode.ReadDiscreteInputs => ReadDiscreteInputs(pdu, function),
                (byte)ModbusFunctionCode.WriteSingleRegister => WriteSingleRegister(pdu, function),
                (byte)ModbusFunctionCode.WriteSingleCoil => WriteSingleCoil(pdu, function),
                (byte)ModbusFunctionCode.WriteMultipleCoils => WriteMultipleCoils(pdu, function),
                (byte)ModbusFunctionCode.WriteMultipleRegisters => WriteMultipleRegisters(pdu, function),
                _ => BuildException(function, 0x01) // Illegal Function
            };
        }

        private byte[] ReadHoldingRegisters(byte[] pdu, byte function)
        {
            if (pdu.Length != 5) return BuildException(function, 0x03);

            ushort startAddress = ReadUInt16(pdu, 1);
            ushort quantity = ReadUInt16(pdu, 3);

            if (quantity is < 1 or > 125) return BuildException(function, 0x03);
            if (!_dataStore.IsValidRegisterRange(startAddress, quantity)) return BuildException(function, 0x02);

            List<byte> response = new(2 + quantity * 2) { function, (byte)(quantity * 2) };
            for (int i = 0; i < quantity; i++)
            {
                ushort value = _dataStore.GetHoldingRegister(startAddress + i);
                response.Add((byte)(value >> 8));
                response.Add((byte)value);
            }

            _log?.Invoke($"[RTU Slave] FC03: read address {startAddress}, quantity {quantity}.");
            return response.ToArray();
        }

        private byte[] ReadInputRegisters(byte[] pdu, byte function)
        {
            if (pdu.Length != 5) return BuildException(function, 0x03);

            ushort startAddress = ReadUInt16(pdu, 1);
            ushort quantity = ReadUInt16(pdu, 3);

            if (quantity is < 1 or > 125) return BuildException(function, 0x03);
            if (!_dataStore.IsValidInputRegisterRange(startAddress, quantity)) return BuildException(function, 0x02);

            List<byte> response = new(2 + quantity * 2) { function, (byte)(quantity * 2) };
            for (int i = 0; i < quantity; i++)
            {
                ushort value = _dataStore.GetInputRegister(startAddress + i);
                response.Add((byte)(value >> 8));
                response.Add((byte)value);
            }

            _log?.Invoke($"[RTU Slave] FC04: read input register {startAddress}, quantity {quantity}.");
            return response.ToArray();
        }

        private byte[] ReadCoils(byte[] pdu, byte function)
        {
            if (pdu.Length != 5) return BuildException(function, 0x03);

            ushort startAddress = ReadUInt16(pdu, 1);
            ushort quantity = ReadUInt16(pdu, 3);

            if (quantity is < 1 or > 2000) return BuildException(function, 0x03);
            if (!_dataStore.IsValidCoilRange(startAddress, quantity)) return BuildException(function, 0x02);

            int byteCount = (quantity + 7) / 8;
            byte[] coilBytes = new byte[byteCount];
            for (int i = 0; i < quantity; i++)
            {
                if (_dataStore.GetCoil(startAddress + i))
                    coilBytes[i / 8] |= (byte)(1 << (i % 8));
            }

            List<byte> response = new(2 + byteCount) { function, (byte)byteCount };
            response.AddRange(coilBytes);
            _log?.Invoke($"[RTU Slave] FC01: read address {startAddress}, quantity {quantity}.");
            return response.ToArray();
        }

        private byte[] ReadDiscreteInputs(byte[] pdu, byte function)
        {
            if (pdu.Length != 5) return BuildException(function, 0x03);

            ushort startAddress = ReadUInt16(pdu, 1);
            ushort quantity = ReadUInt16(pdu, 3);

            if (quantity is < 1 or > 2000) return BuildException(function, 0x03);
            if (!_dataStore.IsValidDiscreteInputRange(startAddress, quantity)) return BuildException(function, 0x02);

            int byteCount = (quantity + 7) / 8;
            byte[] inputBytes = new byte[byteCount];
            for (int i = 0; i < quantity; i++)
            {
                if (_dataStore.GetDiscreteInput(startAddress + i))
                    inputBytes[i / 8] |= (byte)(1 << (i % 8));
            }

            List<byte> response = new(2 + byteCount) { function, (byte)byteCount };
            response.AddRange(inputBytes);
            _log?.Invoke($"[RTU Slave] FC02: read discrete input {startAddress}, quantity {quantity}.");
            return response.ToArray();
        }

        private byte[] WriteSingleRegister(byte[] pdu, byte function)
        {
            if (pdu.Length != 5) return BuildException(function, 0x03);

            ushort address = ReadUInt16(pdu, 1);
            ushort value = ReadUInt16(pdu, 3);

            if (!_dataStore.IsValidRegisterRange(address, 1)) return BuildException(function, 0x02);

            _dataStore.SetHoldingRegister(address, value);
            _log?.Invoke($"[RTU Slave] FC06: Register[{address}] = {value} written.");
            return pdu; // the write response echoes the request
        }

        private byte[] WriteSingleCoil(byte[] pdu, byte function)
        {
            if (pdu.Length != 5) return BuildException(function, 0x03);

            ushort address = ReadUInt16(pdu, 1);
            ushort rawValue = ReadUInt16(pdu, 3);

            if (rawValue != 0xFF00 && rawValue != 0x0000) return BuildException(function, 0x03);
            if (!_dataStore.IsValidCoilRange(address, 1)) return BuildException(function, 0x02);

            bool value = rawValue == 0xFF00;
            _dataStore.SetCoil(address, value);
            _log?.Invoke($"[RTU Slave] FC05: Coil[{address}] = {value} written.");
            return pdu;
        }

        private byte[] WriteMultipleCoils(byte[] pdu, byte function)
        {
            if (pdu.Length < 7) return BuildException(function, 0x03);

            ushort startAddress = ReadUInt16(pdu, 1);
            ushort quantity = ReadUInt16(pdu, 3);
            int byteCount = pdu[5];

            if (quantity is < 1 or > 1968) return BuildException(function, 0x03);
            if (byteCount != (quantity + 7) / 8) return BuildException(function, 0x03);
            if (pdu.Length != 6 + byteCount) return BuildException(function, 0x03);
            if (!_dataStore.IsValidCoilRange(startAddress, quantity)) return BuildException(function, 0x02);

            for (int i = 0; i < quantity; i++)
            {
                bool on = (pdu[6 + (i / 8)] & (1 << (i % 8))) != 0;
                _dataStore.SetCoil(startAddress + i, on);
            }

            _log?.Invoke($"[RTU Slave] FC15: wrote {quantity} coil(s) at address {startAddress}.");

            return new byte[]
            {
                function,
                (byte)(startAddress >> 8), (byte)startAddress,
                (byte)(quantity >> 8), (byte)quantity
            };
        }

        private byte[] WriteMultipleRegisters(byte[] pdu, byte function)
        {
            if (pdu.Length < 8) return BuildException(function, 0x03);

            ushort startAddress = ReadUInt16(pdu, 1);
            ushort quantity = ReadUInt16(pdu, 3);
            int byteCount = pdu[5];

            if (quantity is < 1 or > 123) return BuildException(function, 0x03);
            if (byteCount != quantity * 2) return BuildException(function, 0x03);
            if (pdu.Length != 6 + byteCount) return BuildException(function, 0x03);
            if (!_dataStore.IsValidRegisterRange(startAddress, quantity)) return BuildException(function, 0x02);

            for (int i = 0; i < quantity; i++)
            {
                ushort value = ReadUInt16(pdu, 6 + (i * 2));
                _dataStore.SetHoldingRegister(startAddress + i, value);
            }

            _log?.Invoke($"[RTU Slave] FC16: wrote {quantity} register(s) at address {startAddress}.");

            return new byte[]
            {
                function,
                (byte)(startAddress >> 8), (byte)startAddress,
                (byte)(quantity >> 8), (byte)quantity
            };
        }

        private static byte[] BuildException(byte function, byte exceptionCode)
            => new[] { (byte)(function | 0x80), exceptionCode };

        private static ushort ReadUInt16(byte[] data, int index)
            => (ushort)((data[index] << 8) | data[index + 1]);
    }
}
