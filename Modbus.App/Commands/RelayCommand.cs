using System;
using System.Windows.Input;

namespace Modbus.App.Commands
{
    /// <summary>
    /// RelayCommand: the "command" class that binds buttons to code in the MVVM pattern.
    ///
    /// What is MVVM? (Model - View - ViewModel)
    ///  - View       : the screen (XAML). The visual part.
    ///  - ViewModel  : the "brain" of the screen. Holds the data and what the buttons do.
    ///  - Model      : the raw data (such as ModbusDevice).
    /// The goal: keep the visuals (XAML) and the logic (C#) separate.
    ///
    /// How does a button call code? WPF buttons bind to a property named "Command". That
    /// Command must be an object implementing ICommand. RelayCommand provides exactly that:
    /// we tell it "when executed, call this function".
    /// </summary>
    public class RelayCommand : ICommand
    {
        // The actual work (function) to run when the button is clicked.
        private readonly Action _execute;

        // Optional check that decides whether the button is clickable.
        private readonly Func<bool>? _canExecute;

        /// <param name="execute">The work to perform when the command runs.</param>
        /// <param name="canExecute">Optional check telling whether the button is enabled.</param>
        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            // Throw if execute is null. A command must have something to do.
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        /// <summary>
        /// WPF calls this to ask "can this button be clicked right now?".
        /// If canExecute was not provided, it always returns true (clickable).
        /// </summary>
        public bool CanExecute(object? parameter) => _canExecute == null || _canExecute();

        /// <summary>When the button is clicked, WPF calls this and we run the actual work.</summary>
        public void Execute(object? parameter) => _execute();

        /// <summary>
        /// The "clickability changed" event. WPF listens to it and re-queries CanExecute when
        /// needed. Wiring it to CommandManager is the standard approach.
        /// </summary>
        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }
    }
}
