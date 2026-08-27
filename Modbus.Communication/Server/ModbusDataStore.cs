using System;

namespace Modbus.Communication.Server
{
    /// <summary>
    /// The server-side register, coil and discrete-input memory.
    /// The UI and the Modbus server use the same data store, so a change on one side is
    /// immediately visible on the other.
    /// </summary>
    public class ModbusDataStore
    {
        public ushort[] HoldingRegisters { get; }
        public ushort[] InputRegisters { get; }
        public bool[] Coils { get; }
        public bool[] DiscreteInputs { get; }

        public event Action<int, ushort>? HoldingRegisterChanged;
        public event Action<int, ushort>? InputRegisterChanged;
        public event Action<int, bool>? CoilChanged;
        public event Action<int, bool>? DiscreteInputChanged;

        public ModbusDataStore(int registerCount = 256, int bitCount = 100)
        {
            if (registerCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(registerCount));

            if (bitCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(bitCount));

            // All memory areas start EMPTY/zero. No preloaded demo/test values.
            //
            // What fills the content? The app-layer RegisterMemoryService, based on the
            // selected device profile. This way, when "Empty / Custom Device" is selected the
            // memory really stays empty and the backend is not tied to any specific device.
            HoldingRegisters = new ushort[registerCount];
            InputRegisters = new ushort[registerCount];
            Coils = new bool[bitCount];
            DiscreteInputs = new bool[bitCount];
        }

        public ushort GetHoldingRegister(int address)
        {
            ValidateRegisterAddress(address);
            return HoldingRegisters[address];
        }

        public void SetHoldingRegister(int address, ushort value)
        {
            ValidateRegisterAddress(address);

            if (HoldingRegisters[address] == value)
                return;

            HoldingRegisters[address] = value;
            HoldingRegisterChanged?.Invoke(address, value);
        }

        public ushort GetInputRegister(int address)
        {
            ValidateInputRegisterAddress(address);
            return InputRegisters[address];
        }

        public void SetInputRegister(int address, ushort value)
        {
            ValidateInputRegisterAddress(address);

            if (InputRegisters[address] == value)
                return;

            InputRegisters[address] = value;
            InputRegisterChanged?.Invoke(address, value);
        }

        public bool GetCoil(int address)
        {
            ValidateCoilAddress(address);
            return Coils[address];
        }

        public void SetCoil(int address, bool value)
        {
            ValidateCoilAddress(address);

            if (Coils[address] == value)
                return;

            Coils[address] = value;
            CoilChanged?.Invoke(address, value);
        }

        public bool GetDiscreteInput(int address)
        {
            ValidateDiscreteInputAddress(address);
            return DiscreteInputs[address];
        }

        /// <summary>
        /// On a real device a discrete input is read-only. This setter exists only so the
        /// emulator can mimic a sensor input.
        /// </summary>
        public void SetDiscreteInput(int address, bool value)
        {
            ValidateDiscreteInputAddress(address);

            if (DiscreteInputs[address] == value)
                return;

            DiscreteInputs[address] = value;
            DiscreteInputChanged?.Invoke(address, value);
        }

        public bool IsValidRegisterRange(int startAddress, int quantity)
        {
            return startAddress >= 0 &&
                   quantity > 0 &&
                   startAddress + quantity <= HoldingRegisters.Length;
        }

        public bool IsValidInputRegisterRange(int startAddress, int quantity)
        {
            return startAddress >= 0 &&
                   quantity > 0 &&
                   startAddress + quantity <= InputRegisters.Length;
        }

        public bool IsValidCoilRange(int startAddress, int quantity)
        {
            return startAddress >= 0 &&
                   quantity > 0 &&
                   startAddress + quantity <= Coils.Length;
        }

        public bool IsValidDiscreteInputRange(int startAddress, int quantity)
        {
            return startAddress >= 0 &&
                   quantity > 0 &&
                   startAddress + quantity <= DiscreteInputs.Length;
        }

        private void ValidateInputRegisterAddress(int address)
        {
            if (address < 0 || address >= InputRegisters.Length)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(address),
                    "Input register address is outside the data store bounds.");
            }
        }

        private void ValidateRegisterAddress(int address)
        {
            if (address < 0 || address >= HoldingRegisters.Length)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(address),
                    "Register address is outside the data store bounds.");
            }
        }

        private void ValidateCoilAddress(int address)
        {
            if (address < 0 || address >= Coils.Length)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(address),
                    "Coil address is outside the data store bounds.");
            }
        }

        private void ValidateDiscreteInputAddress(int address)
        {
            if (address < 0 || address >= DiscreteInputs.Length)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(address),
                    "Discrete input address is outside the data store bounds.");
            }
        }
    }
}
