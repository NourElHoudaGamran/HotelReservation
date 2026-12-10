using System.ComponentModel;
using System.Runtime.CompilerServices;
using Hotel.Data.Models.Enums;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin.ViewModels;

public sealed class LoginViewModel : INotifyPropertyChanged
{
    private readonly AuthenticationService _authentication;
    private readonly ILogger<LoginViewModel> _logger;
    private readonly AsyncRequestQueue _queue;
    private string _email = string.Empty;
    private string _password = string.Empty;
    private string _errorText = string.Empty;

    public LoginViewModel(AuthenticationService authentication, ILogger<LoginViewModel> logger, AsyncRequestQueue queue)
    {
        _authentication = authentication;
        _logger = logger;
        _queue = queue;
        LoginCommand = new AsyncRelayCommand(LoginAsync);
    }

    public AsyncRelayCommand LoginCommand { get; }
    public string Email { get => _email; set => Set(ref _email, value); }
    public string Password { get => _password; set => Set(ref _password, value); }
    public string ErrorText { get => _errorText; private set => Set(ref _errorText, value); }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<AuthenticationResult>? Authenticated;

    private async Task LoginAsync()
    {
        ErrorText = string.Empty;
        try
        {
            var result = await _queue.EnqueueAsync(() => _authentication.AuthenticateAsync(Email, Password, RoleUtilisateur.Admin));
            if (!result.IsAuthenticated)
            {
                ErrorText = "Email ou mot de passe incorrect, ou compte sans accès administrateur.";
                return;
            }
            Authenticated?.Invoke(result);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Erreur technique pendant la connexion au back-office.");
            ErrorText = "Connexion impossible. Vérifie que MySQL est démarré et que la configuration est correcte.";
        }
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}



