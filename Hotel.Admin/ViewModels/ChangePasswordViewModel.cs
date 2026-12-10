using System.ComponentModel;
using System.Runtime.CompilerServices;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin.ViewModels;

public sealed class ChangePasswordViewModel : INotifyPropertyChanged
{
    private readonly AuthenticationService _authentication;
    private readonly AuthenticationResult _currentAdmin;
    private readonly ILogger<ChangePasswordViewModel> _logger;
    private readonly AsyncRequestQueue _queue;
    private string _currentPassword = string.Empty;
    private string _newPassword = string.Empty;
    private string _confirmationPassword = string.Empty;
    private string _statusText = string.Empty;
    private string _closeButtonText = "Annuler";
    private bool _completed;

    public ChangePasswordViewModel(AuthenticationService authentication, AuthenticationResult currentAdmin,
        ILogger<ChangePasswordViewModel> logger, AsyncRequestQueue queue)
    {
        _authentication = authentication;
        _currentAdmin = currentAdmin;
        _logger = logger;
        _queue = queue;
        ChangeCommand = new AsyncRelayCommand(ChangeAsync, () => !_completed);
        CancelCommand = new RelayCommand(Cancel);
    }

    public string CurrentPassword { get => _currentPassword; set => Set(ref _currentPassword, value); }
    public string NewPassword { get => _newPassword; set => Set(ref _newPassword, value); }
    public string ConfirmationPassword { get => _confirmationPassword; set => Set(ref _confirmationPassword, value); }
    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }
    public string CloseButtonText { get => _closeButtonText; private set => Set(ref _closeButtonText, value); }
    public bool IsCompleted { get => _completed; private set => Set(ref _completed, value); }
    public AsyncRelayCommand ChangeCommand { get; }
    public RelayCommand CancelCommand { get; }
    public event EventHandler? CloseRequested;
    public event PropertyChangedEventHandler? PropertyChanged;

    private async Task ChangeAsync()
    {
        StatusText = string.Empty;
        if (string.IsNullOrEmpty(CurrentPassword))
        {
            Fail("Saisis le mot de passe actuel.");
            return;
        }
        if (string.IsNullOrEmpty(NewPassword) || NewPassword.Length < 10 ||
            !NewPassword.Any(char.IsLetter) || !NewPassword.Any(char.IsDigit))
        {
            Fail("Le nouveau mot de passe doit contenir au moins 10 caractères, une lettre et un chiffre.");
            return;
        }
        if (!string.Equals(NewPassword, ConfirmationPassword, StringComparison.Ordinal))
        {
            Fail("La confirmation ne correspond pas au nouveau mot de passe.");
            return;
        }
        if (string.Equals(CurrentPassword, NewPassword, StringComparison.Ordinal))
        {
            Fail("Le nouveau mot de passe doit être différent du mot de passe actuel.");
            return;
        }

        try
        {
            var result = await _queue.EnqueueAsync(() => _authentication.ChangeOwnAdministratorPasswordAsync(
                _currentAdmin, CurrentPassword, NewPassword, ConfirmationPassword));
            if (!result.IsSuccessful)
            {
                StatusText = result.Failure switch
                {
                    OwnPasswordChangeFailure.CurrentPasswordIncorrect => "Le mot de passe actuel est incorrect.",
                    OwnPasswordChangeFailure.NewPasswordInvalid => "Le nouveau mot de passe ne respecte pas la règle de sécurité.",
                    OwnPasswordChangeFailure.ConfirmationMismatch => "La confirmation ne correspond pas au nouveau mot de passe.",
                    OwnPasswordChangeFailure.SamePassword => "Le nouveau mot de passe doit être différent du mot de passe actuel.",
                    _ => "La session administrateur n’est plus valide. Reconnecte-toi."
                };
                ClearSensitiveInput();
                return;
            }

            IsCompleted = true;
            CloseButtonText = "Fermer";
            ClearSensitiveInput();
            StatusText = "Mot de passe modifié avec succès.";
            ChangeCommand.NotifyCanExecuteChanged();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec du changement de mot de passe de l’administrateur {AdminUserId}.",
                _currentAdmin.UserId);
            Fail("Le changement a échoué. Réessaie ou reconnecte-toi.");
        }
    }

    private void Fail(string message)
    {
        ClearSensitiveInput();
        StatusText = message;
    }

    private void Cancel()
    {
        ClearSensitiveInput();
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    public void ClearSensitiveInput()
    {
        CurrentPassword = string.Empty;
        NewPassword = string.Empty;
        ConfirmationPassword = string.Empty;
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}