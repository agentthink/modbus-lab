using System;
using System.Windows;

using Modbus.App.Services;
using Modbus.App.Views;

namespace Modbus.App
{
    /// <summary>
    /// Application entry point. On every start it shows the Role Selection screen first and,
    /// based on the user's choice, opens the Master or Slave working window.
    /// </summary>
    public partial class App : Application
    {
        /// <summary>Settings service shared across the whole application.</summary>
        public static SettingsService Settings { get; } = new();

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Keep the app alive while switching from the role screen to the working window.
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            Settings.Load();

            var roleWindow = new RoleSelectionWindow();
            bool? ok = roleWindow.ShowDialog();

            if (ok != true || roleWindow.SelectedRole == null)
            {
                Shutdown();
                return;
            }

            string role = roleWindow.SelectedRole;

            Window working;
            try
            {
                working = role == "Master" ? new MasterWindow() : (Window)new SlaveWindow();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error while opening the working window:\n\n" + ex.Message,
                    "Modbus Communication Suite",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
                return;
            }

            Settings.Current.LastRole = role;
            Settings.Save();

            MainWindow = working;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            working.Show();
        }
    }
}
