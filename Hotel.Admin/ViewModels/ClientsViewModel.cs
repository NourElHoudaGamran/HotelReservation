using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin.ViewModels;

public sealed record ClientStatusFilterOption(bool? Value, string Label);
public sealed record ClientSortOption(string Value, string Label);
public interface IClientManagementInteraction
{
    bool ConfirmDeletion(string fullName);
}

public sealed class ClientsViewModel : INotifyPropertyChanged
{
    private const int PageSize = 10;
    private readonly ClientManagementService _clientsService;
    private readonly IClientManagementInteraction _interaction;
    private readonly ILogger<ClientsViewModel> _logger;
    private readonly AsyncRequestQueue _loadQueue;
    private int _page = 1;
    private int _pageCount = 1;
    private int _historyPage = 1;
    private int _historyPageCount = 1;
    private string _searchText = string.Empty;
    private bool? _selectedActiveFilter;
    private string _sortBy = "name";
    private string _historySortBy = "code";
    private ClientSummary? _selectedClient;
    private string _nom = string.Empty;
    private string _prenom = string.Empty;
    private string _email = string.Empty;
    private string _telephone = string.Empty;
    private string _identityNumber = string.Empty;
    private string _statusText = string.Empty;
    private string _historyText = string.Empty;
    private string _pageLabel = "Page 1 / 1";
    private string _historyPageLabel = "Page 1 / 1";

    public ClientsViewModel(ClientManagementService clientsService, IClientManagementInteraction interaction,
        ILogger<ClientsViewModel> logger, AsyncRequestQueue loadQueue)
    {
        _clientsService = clientsService;
        _interaction = interaction;
        _logger = logger;
        _loadQueue = loadQueue;
        SearchCommand = new AsyncRelayCommand(LoadAsync);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        CreateCommand = new AsyncRelayCommand(CreateAsync);
        UpdateCommand = new AsyncRelayCommand(UpdateAsync);
        ToggleCommand = new AsyncRelayCommand(ToggleAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
        HistoryCommand = new AsyncRelayCommand(ShowHistoryAsync);
        PreviousHistoryCommand = new AsyncRelayCommand(() => LoadHistoryPageAsync(_historyPage - 1), () => _historyPage > 1);
        NextHistoryCommand = new AsyncRelayCommand(() => LoadHistoryPageAsync(_historyPage + 1), () => _historyPage < _historyPageCount);
        PreviousCommand = new AsyncRelayCommand(() => LoadPageAsync(_page - 1), () => _page > 1);
        NextCommand = new AsyncRelayCommand(() => LoadPageAsync(_page + 1), () => _page < _pageCount);
        SortCommand = new AsyncRelayCommand<DataGridSortRequest>(SortAsync);
        HistorySortCommand = new AsyncRelayCommand<DataGridSortRequest>(SortHistoryAsync);
    }

    public ObservableCollection<ClientSummary> Clients { get; } = [];
    public ObservableCollection<ClientReservationSummary> History { get; } = [];
    public IReadOnlyList<ClientStatusFilterOption> StatusFilters { get; } =
    [
        new(null, "Tous les comptes"),
        new(true, "Actifs"),
        new(false, "Désactivés")
    ];
    public IReadOnlyList<ClientSortOption> SortOptions { get; } =
    [
        new("name", "Nom"),
        new("email", "Email"),
        new("reservations", "Nombre de réservations"),
        new("created", "Plus récents")
    ];
    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand CreateCommand { get; }
    public AsyncRelayCommand UpdateCommand { get; }
    public AsyncRelayCommand ToggleCommand { get; }
    public AsyncRelayCommand DeleteCommand { get; }
    public AsyncRelayCommand HistoryCommand { get; }
    public AsyncRelayCommand PreviousHistoryCommand { get; }
    public AsyncRelayCommand NextHistoryCommand { get; }
    public AsyncRelayCommand PreviousCommand { get; }
    public AsyncRelayCommand NextCommand { get; }
    public AsyncRelayCommand<DataGridSortRequest> SortCommand { get; }
    public AsyncRelayCommand<DataGridSortRequest> HistorySortCommand { get; }

    public string SearchText { get => _searchText; set => Set(ref _searchText, value); }
    public bool? SelectedActiveFilter { get => _selectedActiveFilter; set => Set(ref _selectedActiveFilter, value); }
    public string SortBy { get => _sortBy; set => Set(ref _sortBy, value); }
    public string HistorySortBy { get => _historySortBy; set => Set(ref _historySortBy, value); }
    public string Nom { get => _nom; set => Set(ref _nom, value); }
    public string Prenom { get => _prenom; set => Set(ref _prenom, value); }
    public string Email { get => _email; set => Set(ref _email, value); }
    public string Telephone { get => _telephone; set => Set(ref _telephone, value); }
    public string IdentityNumber { get => _identityNumber; set => Set(ref _identityNumber, value); }
    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }
    public string HistoryText { get => _historyText; private set => Set(ref _historyText, value); }
    public string PageLabel { get => _pageLabel; private set => Set(ref _pageLabel, value); }
    public string HistoryPageLabel { get => _historyPageLabel; private set => Set(ref _historyPageLabel, value); }

    public ClientSummary? SelectedClient
    {
        get => _selectedClient;
        set
        {
            if (!Set(ref _selectedClient, value)) return;
            HistoryText = string.Empty;
            History.Clear();
            _historyPage = _historyPageCount = 1;
            HistoryPageLabel = "Page 1 / 1";
            PreviousHistoryCommand.NotifyCanExecuteChanged();
            NextHistoryCommand.NotifyCanExecuteChanged();
            if (value is null) return;
            Nom = value.Nom;
            Prenom = value.Prenom;
            Email = value.Email;
            Telephone = value.Telephone ?? string.Empty;
            IdentityNumber = value.NumeroPieceIdentite ?? string.Empty;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public Task InitializeAsync() => LoadAsync();

    private async Task SortAsync(DataGridSortRequest request)
    {
        var previousSort = SortBy;
        SortBy = request.SortMemberPath + (request.IsDescending ? "_desc" : string.Empty);
        var succeeded = await LoadPageAsync(1);
        if (!succeeded) SortBy = previousSort;
        request.Complete(succeeded);
    }

    private async Task SortHistoryAsync(DataGridSortRequest request)
    {
        var previousSort = HistorySortBy;
        HistorySortBy = request.SortMemberPath + (request.IsDescending ? "_desc" : string.Empty);
        var succeeded = await LoadHistoryPageAsync(1);
        if (!succeeded) HistorySortBy = previousSort;
        request.Complete(succeeded);
    }

    private Task LoadAsync() => LoadPageAsync(1);

    private Task<bool> LoadPageAsync(int requestedPage) => _loadQueue.EnqueueAsync(() => LoadPageAsyncCoreAsync(requestedPage));

    private async Task<bool> LoadPageAsyncCoreAsync(int requestedPage)
    {
        try
        {
            var result = await _clientsService.SearchPageAsync(SearchText, SelectedActiveFilter,
                requestedPage, PageSize, sort: SortBy);
            _page = result.Page;
            _pageCount = result.PageCount;
            Clients.Clear();
            foreach (var client in result.Items) Clients.Add(client);
            ClearForm();
            UpdatePageStatus();
            StatusText = string.Empty;
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de charger la liste des clients.");
            StatusText = "Impossible de charger les clients. Vérifie la connexion à la base.";
            return false;
        }
    }

    private async Task CreateAsync()
    {
        var result = await _loadQueue.EnqueueAsync(() => _clientsService.CreateCounterClientAsync(Nom, Prenom, Email, Telephone, IdentityNumber));
        var message = result.Message ?? (result.IsSuccessful
            ? "Client créé. Il pourra activer son compte sur le site."
            : "Création impossible.");
        if (result.IsSuccessful)
        {
            await LoadAsync();
            ClearForm();
        }
        StatusText = message;
    }

    private async Task UpdateAsync()
    {
        if (SelectedClient is not ClientSummary client)
        {
            StatusText = "Sélectionne un client à modifier.";
            return;
        }
        var result = await _loadQueue.EnqueueAsync(() => _clientsService.UpdateAsync(client.Id, Nom, Prenom, Email, Telephone, IdentityNumber));
        if (result.IsSuccessful) await LoadAsync();
        StatusText = result.Message ?? (result.IsSuccessful ? "Fiche modifiée." : "Modification impossible.");
    }

    private async Task ToggleAsync()
    {
        if (SelectedClient is not ClientSummary client)
        {
            StatusText = "Sélectionne un client.";
            return;
        }
        var result = await _loadQueue.EnqueueAsync(() => _clientsService.SetActiveAsync(client.Id, !client.Actif));
        if (result.IsSuccessful) await LoadAsync();
        StatusText = result.Message ?? (result.IsSuccessful ? "État du compte modifié." : "Modification impossible.");
    }

    private async Task DeleteAsync()
    {
        if (SelectedClient is not ClientSummary client)
        {
            StatusText = "Sélectionne un client à supprimer.";
            return;
        }
        if (!_interaction.ConfirmDeletion($"{client.Prenom} {client.Nom}")) return;
        var result = await _loadQueue.EnqueueAsync(() => _clientsService.DeleteAsync(client.Id));
        if (result.IsSuccessful) await LoadAsync();
        StatusText = result.Message ?? (result.IsSuccessful ? "Client supprimé." : "Suppression impossible.");
    }

    private async Task ShowHistoryAsync()
    {
        if (SelectedClient is not ClientSummary client)
        {
            StatusText = "Sélectionne un client pour consulter son historique.";
            return;
        }
        await LoadHistoryPageAsync(1);
    }

    private Task<bool> LoadHistoryPageAsync(int requestedPage) => _loadQueue.EnqueueAsync(() => LoadHistoryPageAsyncCoreAsync(requestedPage));

    private async Task<bool> LoadHistoryPageAsyncCoreAsync(int requestedPage)
    {
        if (SelectedClient is not ClientSummary client) return false;
        try
        {
            var result = await _clientsService.GetHistoryPageAsync(client.Id, requestedPage, 5, sort: HistorySortBy);
            _historyPage = result.Page;
            _historyPageCount = result.PageCount;
            History.Clear();
            foreach (var reservation in result.Items) History.Add(reservation);
            HistoryText = result.TotalCount == 0 ? "Aucune réservation." : string.Empty;
            HistoryPageLabel = $"Page {_historyPage} / {_historyPageCount}";
            PreviousHistoryCommand.NotifyCanExecuteChanged();
            NextHistoryCommand.NotifyCanExecuteChanged();
            StatusText = $"Historique de {client.Prenom} {client.Nom}";
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de charger l’historique des réservations du client {ClientId}.",
                client.Id);
            StatusText = "Impossible de charger l’historique des réservations.";
            return false;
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
        SelectedClient = null;
        History.Clear();
        Nom = Prenom = Email = Telephone = IdentityNumber = string.Empty;
        HistoryText = string.Empty;
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}




