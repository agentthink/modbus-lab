using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Modbus.App.ViewModels
{
    /// <summary>
    /// Common base class for all ViewModels.
    ///
    /// Its job: when a property changes, notify the UI to refresh itself. This is what the
    /// INotifyPropertyChanged interface provides.
    ///
    /// Why is it needed? WPF binding is not magic. Changing a C# property does not refresh
    /// the UI on its own. Raising the PropertyChanged event lets WPF update the view.
    /// </summary>
    public class ViewModelBase : INotifyPropertyChanged
    {
        // The event WPF listens to. Raised when a property changes.
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// Notifies WPF that the given property has changed.
        /// [CallerMemberName]: when called from a property setter, the compiler fills in the
        /// property name automatically, so it does not have to be passed by hand.
        /// </summary>
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
