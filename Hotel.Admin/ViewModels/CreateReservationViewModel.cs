using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin.ViewModels;

public sealed record CounterSortOption(string Value, string Label);

public sealed class CreateReservationViewModel : INotifyPropertyChanged
{
    private const int ClientPageSize = 10;
    private const int RoomPageSize = 10;
    private readonly ReservationManagementService _reservations;
    private readonly ReservationDocumentService _documents;
    private readonly SmtpEmailSender _emailSender;
    private readonly ILogger<CreateReservationViewModel> _logger;
    private readonly AsyncRequestQueue _loadQueue;
    private readonly int _adminUserId;
    private DateTime? _arrivalDate = DateTime.Today.AddDays(1);
    private DateTime? _departureDate = DateTime.Today.AddDays(2);
    private string _guestsText = "1";
    private string _clientSearchText = string.Empty;
    private string _clientSortBy = "name";
    private string _roomSortBy = "type";
    private int _clientPage = 1;
    private int _clientPageCount = 1;
    private int _roomPage = 1;
    private int _roomPageCount = 1;
    private string _clientPageLabel = "Page 1 / 1";
    private string _roomPageLabel = "Page 1 / 1";
    private ClientSummary? _selectedClient;
    private AvailableRoomSummary? _selectedRoom;
    private string _statusText = string.Empty;

    public CreateReservationViewModel(ReservationManagementService reservations,
        ReservationDocumentService documents, SmtpEmailSender emailSender,
        ClientManagementService clients, ILogger<CreateReservationViewModel> logger, int adminUserId, AsyncRequestQueue loadQueue)
    {
        _reservations = reservations;
        _documents = documents;
        _emailSender = emailSender;
        _logger = logger;
        _loadQueue = loadQueue;
        _clients = clients;
        _adminUserId = adminUserId;
        SearchClientsCommand = new AsyncRelayCommand(() => LoadClientsPageAsync(1));
        PreviousClientsCommand = new AsyncRelayCommand(() => LoadClientsPageAsync(_clientPage - 1), () => _clientPage > 1);
        NextClientsCommand = new AsyncRelayCommand(() => LoadClientsPageAsync(_clientPage + 1), () => _clientPage < _clientPageCount);
        RefreshAvailabilityCommand = new AsyncRelayCommand(() => LoadAvailableRoomsPageAsync(1));
        PreviousRoomsCommand = new AsyncRelayCommand(() => LoadAvailableRoomsPageAsync(_roomPage - 1), () => _roomPage > 1);
        NextRoomsCommand = new AsyncRelayCommand(() => LoadAvailableRoomsPageAsync(_roomPage + 1), () => _roomPage < _roomPageCount);
        CreateCommand = new AsyncRelayCommand(CreateAsync);
    }

    public ObservableCollection<ClientSummary> Clients { get; } = [];
    public ObservableCollection<AvailableRoomSummary> AvailableRooms { get; } = [];
    public IReadOnlyList<CounterSortOption> ClientSortOptions { get; } =
    [
        new("name", "Nom"),
        new("email", "Email"),
        new("created", "Plus récents")
    ];
    public IReadOnlyList<CounterSortOption> RoomSortOptions { get; } =
    [
        new("type", "Type"),
        new("price", "Tarif croissant"),
        new("price_desc", "Tarif décroissant"),
        new("floor", "Étage"),
        new("room", "Numéro")
    ];
    public AsyncRelayCommand SearchClientsCommand { get; }
    public AsyncRelayCommand PreviousClientsCommand { get; }
    public AsyncRelayCommand NextClientsCommand { get; }
    public AsyncRelayCommand RefreshAvailabilityCommand { get; }
    public AsyncRelayCommand PreviousRoomsCommand { get; }
    public AsyncRelayCommand NextRoomsCommand { get; }
    public AsyncRelayCommand CreateCommand { get; }
    public event Action<string>? ReservationCreated;
    public event PropertyChangedEventHandler? PropertyChanged;

    public DateTime? ArrivalDate { get => _arrivalDate; set => Set(ref _arrivalDate, value); }
    public DateTime? DepartureDate { get => _departureDate; set => Set(ref _departureDate, value); }
    public string GuestsText { get => _guestsText; set => Set(ref _guestsText, value); }
    public string ClientSearchText { get => _clientSearchText; set => Set(ref _clientSearchText, value); }
    public string ClientSortBy { get => _clientSortBy; set => Set(ref _clientSortBy, value); }
    public string RoomSortBy { get => _roomSortBy; set => Set(ref _roomSortBy, value); }
    public AvailableRoomSummary? SelectedRoom { get => _selectedRoom; set => Set(ref _selectedRoom, value); }
    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }
    public string ClientPageLabel { get => _clientPageLabel; private set => Set(ref _clientPageLabel, value); }
    public string RoomPageLabel { get => _roomPageLabel; private set => Set(ref _roomPageLabel, value); }

    public ClientSummary? SelectedClient
    {
        get => _selectedClient;
        set => Set(ref _selectedClient, value);
    }

    public async Task InitializeAsync()
    {
        try
        {
            await LoadClientsPageAsync(1);
            await LoadAvailableRoomsPageAsync(1);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec de l’initialisation du formulaire de réservation au comptoir.");
            StatusText = "Impossible de charger les clients. Vérifie la connexion à la base.";
        }
    }

    private readonly ClientManagementService _clients;

    private async Task LoadClientsPageAsync(int requestedPage)
    {
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _clients.SearchPageAsync(ClientSearchText, active: true,
                page: requestedPage, pageSize: ClientPageSize, sort: ClientSortBy));
            _clientPage = result.Page;
            _clientPageCount = result.PageCount;
            Clients.Clear();
            foreach (var client in result.Items) Clients.Add(client);
            if (SelectedClient is not null && Clients.All(client => client.Id != SelectedClient.Id))
                SelectedClient = null;
            ClientPageLabel = $"Page {_clientPage} / {_clientPageCount} · {result.TotalCount} client(s)";
            PreviousClientsCommand.NotifyCanExecuteChanged();
            NextClientsCommand.NotifyCanExecuteChanged();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de charger les clients dans le formulaire de réservation.");
            StatusText = "Impossible de charger les clients. Vérifie la connexion à la base.";
        }
    }

    private async Task LoadAvailableRoomsPageAsync(int requestedPage)
    {
        if (ArrivalDate is not DateTime arrival || DepartureDate is not DateTime departure ||
            !int.TryParse(GuestsText, out var guests) || guests <= 0 || departure <= arrival)
        {
            AvailableRooms.Clear();
            SelectedRoom = null;
            _roomPage = _roomPageCount = 1;
            UpdateRoomPageStatus();
            StatusText = "Choisis une période valide et un nombre de personnes supérieur à zéro.";
            return;
        }
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _reservations.FindAvailableRoomsPageAsync(DateOnly.FromDateTime(arrival),
                DateOnly.FromDateTime(departure), guests, page: requestedPage, pageSize: RoomPageSize,
                sort: RoomSortBy));
            _roomPage = result.Page;
            _roomPageCount = result.PageCount;
            AvailableRooms.Clear();
            foreach (var room in result.Items) AvailableRooms.Add(room);
            SelectedRoom = null;
            StatusText = result.TotalCount == 0 ? "Aucune chambre disponible pour ces critères." :
                $"{result.TotalCount} chambre(s) disponible(s) pour ces dates.";
            UpdateRoomPageStatus();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec de la recherche des chambres disponibles.");
            AvailableRooms.Clear();
            SelectedRoom = null;
            _roomPage = _roomPageCount = 1;
            UpdateRoomPageStatus();
            StatusText = "Impossible de vérifier les disponibilités. Vérifie la connexion à la base.";
        }
    }

    private void UpdateRoomPageStatus()
    {
        RoomPageLabel = $"Page {_roomPage} / {_roomPageCount}";
        PreviousRoomsCommand.NotifyCanExecuteChanged();
        NextRoomsCommand.NotifyCanExecuteChanged();
    }

    private async Task CreateAsync()
    {
        if (SelectedClient is not ClientSummary client || SelectedRoom is not AvailableRoomSummary room ||
            ArrivalDate is not DateTime arrival || DepartureDate is not DateTime departure ||
            !int.TryParse(GuestsText, out var guests))
        {
            StatusText = "Complète les informations de réservation et vérifie d’abord les disponibilités.";
            return;
        }
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _reservations.CreateForRoomAsync(client.Id, _adminUserId, room.Id,
                DateOnly.FromDateTime(arrival), DateOnly.FromDateTime(departure), guests));
            if (!result.IsSuccessful)
            {
                StatusText = result.Message ?? "Création impossible.";
                return;
            }

            var message = $"Réservation {result.Code} confirmée. Chambre {result.RoomNumber}. Total {MoroccanMoney.Format(result.Total)}.";
            try
            {
                var pdf = await _loadQueue.EnqueueAsync(() => _documents.GeneratePdfAsync(result.Code!));
                if (pdf is null || !await _emailSender.SendReservationConfirmationAsync(client.Email, result.Code!, pdf))
                    message += " L’envoi de l’email de confirmation a échoué.";
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "La réservation {ReservationCode} a été créée, mais son PDF ou email a échoué.", result.Code);
                message += " Réservation créée, mais le PDF ou l’email n’a pas pu être généré.";
            }
            StatusText = message;
            ReservationCreated?.Invoke(message);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec de création d’une réservation au comptoir pour le client {ClientId} et la chambre {RoomId}.",
                client.Id, room.Id);
            StatusText = "Impossible de créer la réservation. Vérifie les dates, la disponibilité et la connexion à la base.";
        }
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}



