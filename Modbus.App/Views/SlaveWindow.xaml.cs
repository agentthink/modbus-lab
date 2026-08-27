using System;
using System.IO;
using System.Linq;
using System.Windows;

using Microsoft.Win32;

using Modbus.App.Models;
using Modbus.App.ViewModels;

namespace Modbus.App.Views
{
    /// <summary>
    /// SLAVE / SERVER working window. The Add/Edit/Delete dialogs are opened here; the
    /// actual register logic lives in RegisterMemoryService (the single source of truth).
    /// </summary>
    public partial class SlaveWindow : Window
    {
        public SlaveWindow()
        {
            InitializeComponent();
        }

        private SlaveViewModel Vm => (SlaveViewModel)DataContext;

        private int AddressBase => Vm.SelectedProfile?.AddressBase ?? 40000;

        private void OnAddRegister(object sender, RoutedEventArgs e)
        {
            int nextLogical = Vm.Memory.Registers.Count > 0
                ? Vm.Memory.Registers.Max(r => r.LogicalAddress) + 1
                : AddressBase + 1;

            var dialogVm = new AddEditRegisterViewModel(AddressBase)
            {
                PlcAddress = nextLogical.ToString()
            };

            var dlg = new AddEditRegisterWindow(dialogVm) { Owner = this };
            if (dlg.ShowDialog() == true && dlg.Result != null)
            {
                if (!Vm.Memory.TryAdd(dlg.Result, out string error))
                    MessageBox.Show(this, error, "Could not add", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OnEditRegister(object sender, RoutedEventArgs e)
        {
            if (Vm.SelectedRegister is not DeviceRegisterDefinition target)
            {
                MessageBox.Show(this, "Select a register to edit first.", "No selection",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialogVm = new AddEditRegisterViewModel(AddressBase, target);
            var dlg = new AddEditRegisterWindow(dialogVm) { Owner = this };

            if (dlg.ShowDialog() == true && dlg.Result != null)
            {
                if (!Vm.Memory.TryUpdate(target, dlg.Result, out string error))
                    MessageBox.Show(this, error, "Could not update", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OnDeleteRegister(object sender, RoutedEventArgs e)
        {
            if (Vm.SelectedRegister is not DeviceRegisterDefinition target)
            {
                MessageBox.Show(this, "Select a register to delete first.", "No selection",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string warn = target.IsProfileRegister
                ? $"{target.LogicalAddress} {target.Name} is a PROFILE register. Delete it anyway?"
                : $"Are you sure you want to delete register {target.LogicalAddress} {target.Name}?";

            if (MessageBox.Show(this, warn, "Confirm delete", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                Vm.Memory.Remove(target);
        }

        private const string MapFilter = "Register map (*.json)|*.json|All files (*.*)|*.*";

        private void OnSaveMap(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = MapFilter,
                FileName = "register-map.json",
                AddExtension = true,
                DefaultExt = ".json"
            };

            if (dlg.ShowDialog(this) != true) return;

            try
            {
                File.WriteAllText(dlg.FileName, Vm.SerializeRegisters());
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Could not save", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OnLoadMap(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = MapFilter, CheckFileExists = true };
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                string json = File.ReadAllText(dlg.FileName);
                if (!Vm.LoadRegisters(json, out string error))
                    MessageBox.Show(this, error, "Could not load", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Could not load", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
