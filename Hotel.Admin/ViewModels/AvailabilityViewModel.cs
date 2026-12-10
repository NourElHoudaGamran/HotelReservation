using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin.ViewModels;

public sealed record AvailabilitySortOption(string Value, string Label);

public sealed class AvailabilityViewModel : INotifyPropertyChanged
{
    private const int PageSize = 10;
    private readonly ReservationManagementService _reservations;
    private readonly CatalogManagementService _catalog;
    private readonly ILogger<AvailabilityViewModel> _logger;
    private readonly AsyncRequestQueue _loadQueue;
    private int _page = 1;
    private int _pageCount = 1;
    private DateTime? _arrivalDate;
    private DateTime? _departureDate;
    private string _guestsText = "1";
    private int? _selectedRoomTypeId;
    private string _sortBy = "type";
    private string _statusText = string.Empty;
    private string _pageLabel = "Page 1 / 1";

    public AvailabilityViewModel(ReservationManagementService reservations, CatalogManagementService catalog,
        ILogger<AvailabilityViewModel> logger, AsyncRequestQueue loadQueue)
    {
        _reservations = reservations;
        _catalog = catalog;
        _logger = logger;
        _loadQueue = loadQueue;
        ArrivalDate = DateTime.Today;
        DepartureDate = DateTime.Today.AddDays(1);
        SearchCommand = new AsyncRelayCommand(SearchAsync);
        PreviousCommand = new AsyncRelayCommand(() => LoadPageAsync(_page - 1), () => _page > 1);
        NextCommand = new AsyncRelayCommand(() => LoadPageAsync(_page + 1), () => _page < _pageCount);
        SortCommand = new AsyncRelayCommand<DataGridSortRequest>(SortAsync);
    }

    public ObservableCollection<RoomTypeSummary> RoomTypes { get; } = [];
    public ObservableCollection<AvailableRoomSummary> Rooms { get; } = [];
    public IReadOnlyList<AvailabilitySortOption> SortOptions { get; } =
    [
        new("type", "Type de chambre"),
        new("price", "Tarif croissant"),
        new("price_desc", "Tarif décroissant"),
        new("floor", "Étage"),
        new("room", "Numéro de chambre")
    ];
    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand PreviousCommand { get; }
    public AsyncRelayCommand NextCommand { get; }
    public AsyncRelayCommand<DataGridSortRequest> SortCommand { get; }

    public DateTime? ArrivalDate { get => _arrivalDate; set => Set(ref _arrivalDate, value); }
    public DateTime? DepartureDate { get => _departureDate; set => Set(ref _departureDate, value); }
    public string GuestsText { get => _guestsText; set => Set(ref _guestsText, value); }
    public int? SelectedRoomTypeId { get => _selectedRoomTypeId; set => Set(ref _selectedRoomTypeId, value); }
    public string SortBy { get => _sortBy; set => Set(ref _sortBy, value); }
    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }
    public string PageLabel { get => _pageLabel; private set => Set(ref _pageLabel, value); }

    public event PropertyChangedEventHandler? PropertyChanged;

    public async Task InitializeAsync()
    {
        try
        {
            RoomTypes.Clear();
            foreach (var type in await _loadQueue.EnqueueAsync(() => _catalog.GetTypesAsync())) RoomTypes.Add(type);
            await SearchAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible d’initialiser la recherche de disponibilité.");
            StatusText = "Impossible de charger les types de chambres. Vérifie la connexion à la base.";
        }
    }

    private async Task SortAsync(DataGridSortRequest request)
    {
        var previousSort = SortBy;
        SortBy = request.SortMemberPath + (request.IsDescending ? "_desc" : string.Empty);
        var succeeded = await LoadPageAsync(1);
        if (!succeeded) SortBy = previousSort;
        request.Complete(succeeded);
    }

    private Task SearchAsync() => LoadPageAsync(1);

    private Task<bool> LoadPageAsync(int requestedPage) => _loadQueue.EnqueueAsync(() => LoadPageAsyncCoreAsync(requestedPage));

    private async Task<bool> LoadPageAsyncCoreAsync(int requestedPage)
    {
        if (ArrivalDate is not DateTime arrival || DepartureDate is not DateTime departure || departure <= arrival ||
            !int.TryParse(GuestsText, NumberStyles.Integer, CultureInfo.CurrentCulture, out var guests) || guests <= 0)
        {
            StatusText = "Choisis une période valide et indique un nombre de personnes supérieur à zéro.";
            Rooms.Clear();
            _page = _pageCount = 1;
            UpdatePageStatus();
            return false;
        }

        try
        {
            var result = await _reservations.FindAvailableRoomsPageAsync(DateOnly.FromDateTime(arrival),
                DateOnly.FromDateTime(departure), guests, SelectedRoomTypeId, requestedPage, PageSize,
                sort: SortBy);
            _page = result.Page;
            _pageCount = result.PageCount;
            Rooms.Clear();
            foreach (var room in result.Items) Rooms.Add(room);
            StatusText = result.TotalCount == 0
                ? "Aucune chambre disponible pour ces critères."
                : $"{result.TotalCount} chambre(s) disponible(s) pour la période sélectionnée.";
            UpdatePageStatus();
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de rechercher les chambres disponibles pour la période {ArrivalDate}-{DepartureDate}.",
                arrival, departure);
            Rooms.Clear();
            _page = _pageCount = 1;
            StatusText = "Impossible de charger les disponibilités. Vérifie la connexion à la base.";
            UpdatePageStatus();
            return false;
        }
    }

    private void UpdatePageStatus()
    {
        PageLabel = $"Page {_page} / {_pageCount}";
        PreviousCommand.NotifyCanExecuteChanged();
        NextCommand.NotifyCanExecuteChanged();
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}




