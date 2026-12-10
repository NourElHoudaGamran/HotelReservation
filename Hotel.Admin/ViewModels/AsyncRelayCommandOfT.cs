using System.Windows.Input;

namespace Hotel.Admin.ViewModels;

public sealed class AsyncRelayCommand<T>(Func<T, Task> execute, Func<T, bool>? canExecute = null) : ICommand
    where T : class
{
    private bool _isExecuting;
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => !_isExecuting && parameter is T value && (canExecute?.Invoke(value) ?? true);
    public async void Execute(object? parameter)
    {
        if (parameter is not T value || !CanExecute(value)) return;
        _isExecuting = true;
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        try { await execute(value); }
        finally { _isExecuting = false; CanExecuteChanged?.Invoke(this, EventArgs.Empty); }
    }
}
