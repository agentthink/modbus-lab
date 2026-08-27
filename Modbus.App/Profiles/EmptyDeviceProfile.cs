using System;
using System.Collections.Generic;

using Modbus.App.Models;

namespace Modbus.App.Profiles
{
    /// <summary>
    /// Empty / custom device profile. Ships with no predefined registers; the user builds
    /// their own device from scratch with "Add Register". It exposes no status word.
    /// </summary>
    public sealed class EmptyDeviceProfile : IDeviceProfile
    {
        public string Name => "Empty / Custom Device";
        public string Description => "Starts empty. Define your own registers with Add Register.";
        public int AddressBase => 40000;

        public IEnumerable<DeviceRegisterDefinition> CreateRegisters()
            => Array.Empty<DeviceRegisterDefinition>();

        public bool HasStatus => false;
        public IReadOnlyList<StatusBitDefinition> StatusBits { get; } = Array.Empty<StatusBitDefinition>();
        public int[] StatusRegisterPduAddresses { get; } = Array.Empty<int>();
        public ulong CombineStatus(IReadOnlyList<ushort> statusRegisters) => 0;
    }
}
