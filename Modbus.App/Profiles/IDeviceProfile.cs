using System.Collections.Generic;

using Modbus.App.Models;

namespace Modbus.App.Profiles
{
    /// <summary>
    /// A device profile: provides a register map and, optionally, status/event definitions.
    /// The Slave screen works through this interface, so any device (an empty/custom device
    /// or a ready-made template) can be plugged in with the same infrastructure. Everything
    /// device-specific lives in the profile, never in the ViewModel.
    /// </summary>
    public interface IDeviceProfile
    {
        /// <summary>Profile name shown to the user.</summary>
        string Name { get; }

        string Description { get; }

        /// <summary>Addressing base (e.g. 40000 for holding registers; PDU = Logical - Base).</summary>
        int AddressBase { get; }

        /// <summary>Produces the profile's default register definitions (a fresh copy each call).</summary>
        IEnumerable<DeviceRegisterDefinition> CreateRegisters();

        /// <summary>Does this profile expose a status/fault bit word?</summary>
        bool HasStatus { get; }

        /// <summary>Status bit definitions, when the profile has a status word.</summary>
        IReadOnlyList<StatusBitDefinition> StatusBits { get; }

        /// <summary>PDU addresses of the registers that make up the status word.</summary>
        int[] StatusRegisterPduAddresses { get; }

        /// <summary>Combines the status registers into a single 64-bit value.</summary>
        ulong CombineStatus(IReadOnlyList<ushort> statusRegisters);
    }
}
