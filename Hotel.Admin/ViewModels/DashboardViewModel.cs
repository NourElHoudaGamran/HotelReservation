using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Hotel.Data.Models.Enums;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin.ViewModels;

public sealed record StaffRoleOption(RoleUtilisateur Role, string Label);
public sealed record StaffRoleFilterOption(RoleUtilisateur? Value, string Label);
public sealed record StaffActiveFilterOption(bool? Value, string Label);
public sealed record StaffSortOption(string Value, string Label);

public sealed class DashboardViewModel : INotifyPropertyChanged
{
    private const int PageSize = 10;
    private readonly UserManagementService _users;
    private readonly IUserManagementInteraction _interaction;
    private readonly ILogger<DashboardViewModel> _logger;
    private readonly AsyncRequestQueue _loadQueue;
    private readonly int _currentAdminId;
    private int _page = 1;
    private int _pageCount = 1;
    private string _searchText = string.Empty;
    private RoleUtilisateur? _selectedRoleFilter;
    private bool? _selectedActiveFilter;
    private string _sortBy = "name";
    private UserAccountSummary? _selectedUser;
    private string _nom = string.Empty;
    private string _prenom = string.Empty;
    private string _email = string.Empty;
    private string _password = string.Empty;
    private RoleUtilisateur _selectedRole = RoleUtilisateur.Employe;
    private string _statusText = string.Empty;
    private string _welcomeText = string.Empty;
    private string _pageLabel = "Page 1 / 1";

    public DashboardViewModel(UserManagementService users, AuthenticationResult currentAdmin,
        IUserManagementInteraction interaction, ILogger<DashboardViewModel> logger, AsyncRequestQueue loadQueue)
    {
        _users = users;
        _interaction = interaction;
        _logger = logger;
        _loadQueue = loadQueue;
        _currentAdminId = currentAdmin.UserId ?? throw new InvalidOperationException("Compte administrateur invalide.");
        WelcomeText = $"Connecté en tant que {currentAdmin.Prenom} {currentAdmin.Nom}";
        SearchCommand = new AsyncRelayCommand(LoadAsync);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        CreateCommand = new AsyncRelayCommand(CreateAsync);
        ToggleActiveCommand = new AsyncRelayCommand(ToggleActiveAsync);
        UpdateCommand = new AsyncRelayCommand(UpdateAsync);
        ResetPasswordCommand = new AsyncRelayCommand(ResetPasswordAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
        PreviousCommand = new AsyncRelayCommand(() => LoadPageAsync(_page - 1), () => _page > 1);
        NextCommand = new AsyncRelayCommand(() => LoadPageAsync(_page + 1), () => _page < _pageCount);
        SortCommand = new AsyncRelayCommand<DataGridSortRequest>(SortAsync);
    }

    public ObservableCollection<UserAccountSummary> Users { get; } = [];
    public IReadOnlyList<StaffRoleOption> Roles { get; } =
    [
        new(RoleUtilisateur.Employe, "Employé"),
        new(RoleUtilisateur.Admin, "Administrateur")
    ];
    public IReadOnlyList<StaffRoleFilterOption> RoleFilters { get; } =
    [
        new(null, "Tous les rôles"),
        new(RoleUtilisateur.Admin, "Administrateurs"),
        new(RoleUtilisateur.Employe, "Employés")
    ];
    public IReadOnlyList<StaffActiveFilterOption> ActiveFilters { get; } =
    [
        new(null, "Tous les comptes"),
        new(true, "Actifs"),
        new(false, "Désactivés")
    ];
    public IReadOnlyList<StaffSortOption> SortOptions { get; } =
    [
        new("name", "Nom"),
        new("email", "Email"),
        new("role", "Rôle"),
        new("created", "Plus récents")
    ];
    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand CreateCommand { get; }
    public AsyncRelayCommand ToggleActiveCommand { get; }
    public AsyncRelayCommand UpdateCommand { get; }
    public AsyncRelayCommand ResetPasswordCommand { get; }
    public AsyncRelayCommand DeleteCommand { get; }
    public AsyncRelayCommand PreviousCommand { get; }
    public AsyncRelayCommand NextCommand { get; }
    public AsyncRelayCommand<DataGridSortRequest> SortCommand { get; }
    public event PropertyChangedEventHandler? PropertyChanged;

    public string SearchText { get => _searchText; set => Set(ref _searchText, value); }
    public RoleUtilisateur? SelectedRoleFilter { get => _selectedRoleFilter; set => Set(ref _selectedRoleFilter, value); }
    public bool? SelectedActiveFilter { get => _selectedActiveFilter; set => Set(ref _selectedActiveFilter, value); }
    public string SortBy { get => _sortBy; set => Set(ref _sortBy, value); }
    public string Nom { get => _nom; set => Set(ref _nom, value); }
    public string Prenom { get => _prenom; set => Set(ref _prenom, value); }
    public string Email { get => _email; set => Set(ref _email, value); }
    public string Password { get => _password; set => Set(ref _password, value); }
    public RoleUtilisateur SelectedRole { get => _selectedRole; set => Set(ref _selectedRole, value); }
    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }
    public string WelcomeText { get => _welcomeText; private set => Set(ref _welcomeText, value); }
    public string PageLabel { get => _pageLabel; private set => Set(ref _pageLabel, value); }

    public UserAccountSummary? SelectedUser
    {
        get => _selectedUser;
        set
        {
            if (!Set(ref _selectedUser, value)) return;
            if (value is null) return;
            Nom = value.Nom;
            Prenom = value.Prenom;
            Email = value.Email;
            SelectedRole = value.Role;
        }
    }

    public Task InitializeAsync() => LoadAsync();

    private async Task SortAsync(DataGridSortRequest request)
    {
        var previousSort = SortBy;
        SortBy = request.SortMemberPath + (request.IsDescending ? "_desc" : string.Empty);
        var succeeded = await LoadPageAsync(1);
        if (!succeeded) SortBy = previousSort;
        request.Complete(succeeded);
    }

    private Task LoadAsync() => LoadPageAsync(1);

    private Task<bool> LoadPageAsync(int requestedPage) => _loadQueue.EnqueueAsync(() => LoadPageAsyncCoreAsync(requestedPage));

    private async Task<bool> LoadPageAsyncCoreAsync(int requestedPage)
    {
        try
        {
            var result = await _users.GetStaffPageAsync(SearchText, SelectedRoleFilter,
                SelectedActiveFilter, requestedPage, PageSize, sort: SortBy);
            _page = result.Page;
            _pageCount = result.PageCount;
            Users.Clear();
            foreach (var user in result.Items) Users.Add(user);
            SelectedUser = null;
            ClearForm();
            UpdatePageStatus();
            StatusText = string.Empty;
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de charger les comptes du personnel.");
            StatusText = "Impossible de charger les comptes. Vérifie la connexion à la base.";
            return false;
        }
    }

    private async Task CreateAsync()
    {
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _users.CreateStaffAsync(Nom, Prenom, Email, Password, SelectedRole));
            var message = result.Message ?? (result.IsSuccessful ? "Compte créé." : "Création impossible.");
            if (result.IsSuccessful)
            {
                Password = string.Empty;
                await LoadAsync();
            }
            StatusText = message;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec de création d’un compte du personnel.");
            StatusText = "Impossible de créer le compte. Vérifie les informations et la connexion à la base.";
        }
    }

    private async Task ToggleActiveAsync()
    {
        if (SelectedUser is not UserAccountSummary user)
        {
            StatusText = "Sélectionne un compte.";
            return;
        }
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _users.SetStaffActiveAsync(user.Id, !user.Actif, _currentAdminId));
            if (result.IsSuccessful) await LoadAsync();
            StatusText = result.Message ?? (result.IsSuccessful ? "État du compte modifié." : "Modification impossible.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec du changement d’état du compte du personnel {UserId}.", user.Id);
            StatusText = "Impossible de modifier l’état du compte.";
        }
    }

    private async Task UpdateAsync()
    {
        if (SelectedUser is not UserAccountSummary user)
        {
            StatusText = "Sélectionne un compte à modifier.";
            return;
        }
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _users.UpdateStaffAsync(user.Id, Nom, Prenom, Email, SelectedRole));
            if (result.IsSuccessful) await LoadAsync();
            StatusText = result.Message ?? (result.IsSuccessful ? "Compte modifié." : "Modification impossible.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec de modification du compte du personnel {UserId}.", user.Id);
            StatusText = "Impossible de modifier le compte.";
        }
    }

    private async Task ResetPasswordAsync()
    {
        if (SelectedUser is not UserAccountSummary user)
        {
            StatusText = "Sélectionne un compte.";
            return;
        }
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _users.ResetPasswordAsync(user.Id, Password));
            if (result.IsSuccessful) Password = string.Empty;
            StatusText = result.Message ?? (result.IsSuccessful ? "Mot de passe réinitialisé." : "Réinitialisation impossible.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec de réinitialisation du mot de passe du compte {UserId}.", user.Id);
            StatusText = "Impossible de réinitialiser le mot de passe.";
        }
    }

    private async Task DeleteAsync()
    {
        if (SelectedUser is not UserAccountSummary user)
        {
            StatusText = "Sélectionne un compte.";
            return;
        }
        if (!_interaction.ConfirmDeletion($"{user.Prenom} {user.Nom}")) return;
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _users.DeleteStaffAsync(user.Id, _currentAdminId));
            if (result.IsSuccessful) await LoadAsync();
            StatusText = result.Message ?? (result.IsSuccessful ? "Compte supprimé." : "Suppression impossible.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec de suppression du compte du personnel {UserId}.", user.Id);
            StatusText = "Impossible de supprimer le compte.";
        }
    }

    private void UpdatePageStatus()
    {
        PageLabel = $"Page {_page} / {_pageCount}";
        PreviousCommand.NotifyCanExecuteChanged();
        NextCommand.NotifyCanExecuteChanged();
    }

    private void ClearForm()
    {
        Nom = Prenom = Email = Password = string.Empty;
        SelectedRole = RoleUtilisateur.Employe;
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}




