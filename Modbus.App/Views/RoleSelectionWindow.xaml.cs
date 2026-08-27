using System.Windows;

namespace Modbus.App.Views
{
    /// <summary>
    /// Startup screen. The user chooses whether to run as Master or Slave.
    /// The choice is returned in SelectedRole; App opens the matching working window.
    /// </summary>
    public partial class RoleSelectionWindow : Window
    {
        public string? SelectedRole { get; private set; }

        public RoleSelectionWindow()
        {
            InitializeComponent();
        }

        private void OnMasterClick(object sender, RoutedEventArgs e)
        {
            SelectedRole = "Master";
            DialogResult = true;
        }

        private void OnSlaveClick(object sender, RoutedEventArgs e)
        {
            SelectedRole = "Slave";
            DialogResult = true;
        }

        private void OnExitClick(object sender, RoutedEventArgs e)
        {
            SelectedRole = null;
            DialogResult = false;
        }
    }
}
