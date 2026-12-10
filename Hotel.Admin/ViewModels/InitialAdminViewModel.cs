using System.ComponentModel;
using System.Runtime.CompilerServices;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin.ViewModels;

public sealed class InitialAdminViewModel : INotifyPropertyChanged
{
    private readonly UserManagementService _users;
    private readonly ILogger<InitialAdminViewModel> _logger;
    private readonly AsyncRequestQueue _queue;
    private string _nom = string.Empty;
    private string _prenom = string.Empty;
    private string _email = string.Empty;
    private string _password = string.Empty;
    private string _confirmation = string.Empty;
    private string _statusText = string.Empty;

    public InitialAdminViewModel(UserManagementService users, ILogger<InitialAdminViewModel> logger, AsyncRequestQueue queue)
    {
        _users = users;
        _logger = logger;
        _queue = queue;
        CreateCommand = new AsyncRelayCommand(CreateAsync);
    }

    public AsyncRelayCommand CreateCommand { get; }
    public string Nom { get => _nom; set => Set(ref _nom, value); }
    public string Prenom { get => _prenom; set => Set(ref _prenom, value); }
    public string Email { get => _email; set => Set(ref _email, value); }
    public string Password { get => _password; set => Set(ref _password, value); }
    public string Confirmation { get => _confirmation; set => Set(ref _confirmation, value); }
    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }
    public event Action? AdministratorCreated;
    public event PropertyChangedEventHandler? PropertyChanged;

    private async Task CreateAsync()
    {
        if (Password != Confirmation)
        {
            StatusText = "Les mots de passe ne correspondent pas.";
            return;
        }
        try
        {
            var result = await _queue.EnqueueAsync(() => _users.CreateFirstAdministratorAsync(Nom, Prenom, Email, Password));
            StatusText = result.Message ?? (result.IsSuccessful ? "Compte créé." : "Création impossible.");
            if (result.IsSuccessful) AdministratorCreated?.Invoke();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec de création du premier compte administrateur.");
            StatusText = "Impossible de créer le compte. Vérifie que MySQL est démarré et configuré.";
        }
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}



