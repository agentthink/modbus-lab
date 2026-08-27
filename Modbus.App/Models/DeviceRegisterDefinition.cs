using System;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Modbus.App.Models
{
    /// <summary>Whether the register is 0x (Holding) or 3x (Input).</summary>
    public enum RegisterKind
    {
        Holding,
        Input
    }

    /// <summary>Severity of a status/event.</summary>
    public enum EventSeverity
    {
        Status,
        Warning,
        Protection,
        Fault
    }

    /// <summary>
    /// A generic, profile-independent definition of a device register. Both profile
    /// registers and registers the user adds by hand are represented by this model.
    /// It is the single row model of the Register Memory table.
    ///
    /// RawValue mirrors the Modbus memory (ModbusDataStore); RegisterMemoryService keeps
    /// the two in sync in both directions (single source of truth).
    /// </summary>
    public sealed class DeviceRegisterDefinition : INotifyPropertyChanged
    {
        /// <summary>Zero-based Modbus (PDU) address — the one used on the wire.</summary>
        public int PduAddress { get; set; }

        /// <summary>Logical address shown to the user, e.g. 40001.</summary>
        public int LogicalAddress { get; set; }

        public RegisterKind RegisterType { get; set; } = RegisterKind.Holding;

        public string Name { get; set; } = string.Empty;

        /// <summary>UInt16 / Int16 / UInt32 / Int32 / Float32 / Double64 / String.</summary>
        public string DataType { get; set; } = "UInt16";

        /// <summary>Multiplier applied to the raw value (e.g. 0.1 -> 250 = 25.0).</summary>
        public double Scale { get; set; } = 1.0;

        public string Unit { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        /// <summary>Writable via Master FC06/FC16?</summary>
        public bool Writable { get; set; } = true;

        /// <summary>Is this a profile register (not removable) or one the user added?</summary>
        public bool IsProfileRegister { get; set; }

        /// <summary>If this value is read, treat it as "not present" (e.g. 0xFFFF). Null = none.</summary>
        public ushort? NoValueSentinel { get; set; }

        private ushort _rawValue;

        /// <summary>16-bit raw value. Mirror of the Modbus memory.</summary>
        public ushort RawValue
        {
            get => _rawValue;
            set
            {
                if (_rawValue == value)
                    return;

                _rawValue = value;
                _lastUpdated = DateTime.Now;

                OnPropertyChanged();
                OnPropertyChanged(nameof(Hex));
                OnPropertyChanged(nameof(Binary));
                OnPropertyChanged(nameof(DisplayValue));
                OnPropertyChanged(nameof(LastUpdated));
            }
        }

        private DateTime _lastUpdated = DateTime.Now;
        public string LastUpdated => _lastUpdated.ToString("HH:mm:ss.fff");

        public string RegisterTypeText => RegisterType == RegisterKind.Input ? "Input Register" : "Holding Register";
        public string AccessText => Writable ? "R/W" : "R";
        public string SourceText => IsProfileRegister ? "Profile" : "Custom";
        public string Hex => $"0x{RawValue:X4}";
        public string Binary => Convert.ToString(RawValue, 2).PadLeft(16, '0');
        public string PduAddressText => PduAddress.ToString();
        public string LogicalAddressText => LogicalAddress.ToString();

        /// <summary>
        /// Converts the raw value into a user-friendly text using the data type, scale and unit.
        /// (16-bit; 32/64-bit multi-register interpretations live in the Master's Data Inspector.)
        /// </summary>
        public string DisplayValue
        {
            get
            {
                if (NoValueSentinel.HasValue && RawValue == NoValueSentinel.Value)
                    return "—";

                double numeric = DataType == "Int16" ? unchecked((short)RawValue) : RawValue;

                string text = Math.Abs(Scale - 1.0) < 1e-9
                    ? ((long)numeric).ToString(CultureInfo.InvariantCulture)
                    : (numeric * Scale).ToString("0.###", CultureInfo.InvariantCulture);

                return string.IsNullOrWhiteSpace(Unit) ? text : $"{text} {Unit}";
            }
        }

        public DeviceRegisterDefinition Clone() => (DeviceRegisterDefinition)MemberwiseClone();

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
