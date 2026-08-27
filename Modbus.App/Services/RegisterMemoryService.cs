using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;

using Modbus.App.Models;
using Modbus.App.Profiles;
using Modbus.Communication.Server;

namespace Modbus.App.Services
{
    /// <summary>
    /// The SINGLE source of truth for the Slave register memory.
    ///
    /// - The Modbus wire values are held in ModbusDataStore (the server reads/writes it).
    /// - The UI rows are a DeviceRegisterDefinition collection.
    /// - The two sides are kept in sync BOTH ways:
    ///     UI value changes        -> the store is updated,
    ///     Master FC06/FC16 writes -> a store event updates the UI.
    ///   This way the "UI memory" and the "Modbus memory" never diverge.
    /// </summary>
    public sealed class RegisterMemoryService
    {
        // The real Modbus memory SHARED with the server.
        public ModbusDataStore DataStore { get; }

        public ObservableCollection<DeviceRegisterDefinition> Registers { get; } = new();

        public IDeviceProfile? ActiveProfile { get; private set; }

        private bool _applyingFromStore; // prevent write-back while applying a store->UI update

        public RegisterMemoryService()
        {
            // Wide address space so custom registers also have room (logical 40000..40999).
            DataStore = new ModbusDataStore(1000, 256);
            DataStore.HoldingRegisterChanged += OnStoreHoldingChanged;
            DataStore.InputRegisterChanged += OnStoreInputChanged;
        }

        public int Capacity => DataStore.HoldingRegisters.Length;

        // ============================================================
        // PROFILE LOAD / CLEAR
        // ============================================================

        public void LoadProfile(IDeviceProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));

            ClearAll();
            ActiveProfile = profile;

            foreach (DeviceRegisterDefinition def in profile.CreateRegisters())
                AttachAndStore(def);
        }

        /// <summary>Removes only the registers the user added (non-profile registers).</summary>
        public void ClearCustom()
        {
            foreach (DeviceRegisterDefinition def in Registers.Where(r => !r.IsProfileRegister).ToList())
                Remove(def);
        }

        public void ClearAll()
        {
            foreach (DeviceRegisterDefinition def in Registers.ToList())
                Remove(def);
        }

        // ============================================================
        // ADD / EDIT / REMOVE
        // ============================================================

        public bool TryAdd(DeviceRegisterDefinition def, out string error)
        {
            if (!Validate(def, ignore: null, out error))
                return false;

            AttachAndStore(def);
            error = string.Empty;
            return true;
        }

        public bool TryUpdate(DeviceRegisterDefinition target, DeviceRegisterDefinition edited, out string error)
        {
            if (!Validate(edited, ignore: target, out error))
                return false;

            // If the address/type changed, clear the old store cell.
            if (target.PduAddress != edited.PduAddress || target.RegisterType != edited.RegisterType)
                WriteStore(target, 0);

            target.PduAddress = edited.PduAddress;
            target.LogicalAddress = edited.LogicalAddress;
            target.RegisterType = edited.RegisterType;
            target.Name = edited.Name;
            target.DataType = edited.DataType;
            target.Scale = edited.Scale;
            target.Unit = edited.Unit;
            target.Description = edited.Description;
            target.Writable = edited.Writable;
            target.NoValueSentinel = edited.NoValueSentinel;
            target.RawValue = edited.RawValue;

            WriteStore(target, target.RawValue);
            error = string.Empty;
            return true;
        }

        public void Remove(DeviceRegisterDefinition def)
        {
            def.PropertyChanged -= OnDefinitionChanged;
            Registers.Remove(def);
            WriteStore(def, 0); // also clear it from memory
        }

        // ============================================================
        // VALIDATION
        // ============================================================

        public bool Validate(DeviceRegisterDefinition def, DeviceRegisterDefinition? ignore, out string error)
        {
            if (def.PduAddress < 0 || def.PduAddress >= Capacity)
            {
                error = $"PDU address must be between 0 and {Capacity - 1}.";
                return false;
            }

            bool duplicate = Registers.Any(r =>
                !ReferenceEquals(r, ignore) &&
                r.PduAddress == def.PduAddress &&
                r.RegisterType == def.RegisterType);

            if (duplicate)
            {
                error = $"This address already exists: {def.LogicalAddress} ({def.RegisterTypeText}). The same address cannot be added twice.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(def.Name))
                def.Name = $"Register {def.LogicalAddress}";

            error = string.Empty;
            return true;
        }

        // ============================================================
        // INTERNAL HELPERS (two-way sync)
        // ============================================================

        private void AttachAndStore(DeviceRegisterDefinition def)
        {
            def.PropertyChanged += OnDefinitionChanged;
            Registers.Add(def);
            WriteStore(def, def.RawValue);
        }

        // When the UI row's RawValue changes, write it to the store.
        private void OnDefinitionChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_applyingFromStore) return;
            if (e.PropertyName != nameof(DeviceRegisterDefinition.RawValue)) return;
            if (sender is not DeviceRegisterDefinition def) return;

            WriteStore(def, def.RawValue);
        }

        private void WriteStore(DeviceRegisterDefinition def, ushort value)
        {
            if (def.PduAddress < 0 || def.PduAddress >= Capacity) return;

            if (def.RegisterType == RegisterKind.Input)
                DataStore.SetInputRegister(def.PduAddress, value);
            else
                DataStore.SetHoldingRegister(def.PduAddress, value);
        }

        // When the Master writes (store event) -> update the UI row on the UI thread.
        private void OnStoreHoldingChanged(int address, ushort value)
            => SyncFromStore(address, value, RegisterKind.Holding);

        private void OnStoreInputChanged(int address, ushort value)
            => SyncFromStore(address, value, RegisterKind.Input);

        private void SyncFromStore(int address, ushort value, RegisterKind kind)
        {
            void Apply()
            {
                DeviceRegisterDefinition? def = Registers.FirstOrDefault(
                    r => r.PduAddress == address && r.RegisterType == kind);

                if (def == null) return;

                _applyingFromStore = true;
                def.RawValue = value;
                _applyingFromStore = false;
            }

            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
                dispatcher.Invoke(Apply);
            else
                Apply();
        }
    }
}
