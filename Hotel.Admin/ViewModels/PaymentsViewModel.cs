using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Hotel.Data.Models.Enums;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin.ViewModels;

public sealed record PaymentMethodOption(ModePaiement Value, string Label);
public sealed record PaymentStatusFilterOption(StatutReservation? Value, string Label);
public sealed record PaymentSortOption(string Value, string Label);

public sealed class PaymentsViewModel : INotifyPropertyChanged
{
    private const int PageSize = 10;
    private const int HistoryPageSize = 5;
    private readonly PaymentManagementService _payments;
    private readonly ILogger<PaymentsViewModel> _logger;
    private readonly AsyncRequestQueue _loadQueue;
    private readonly int _adminUserId;
    private int _page = 1;
    private int _pageCount = 1;
    private int _historyPage = 1;
    private int _historyPageCount = 1;
    private string _searchText = string.Empty;
    private DateTime? _fromDate;
    private DateTime? _toDate;
    private StatutReservation? _selectedStatusFilter;
    private string _sortBy = "code";
    private string _historySortBy = "date_desc";
    private PaymentReservationSummary? _selectedReservation;
    private string _selectedReservationText = "Sélectionne une réservation";
    private string _amountText = string.Empty;
    private ModePaiement _selectedMethod = ModePaiement.Especes;
    private string _statusText = string.Empty;
    private string _historyText = string.Empty;
    private string _pageLabel = "Page 1 / 1";
    private string _historyPageLabel = "Page 1 / 1";

    public PaymentsViewModel(PaymentManagementService payments, ILogger<PaymentsViewModel> logger, int adminUserId, AsyncRequestQueue loadQueue)
    {
        _payments = payments;
        _logger = logger;
        _loadQueue = loadQueue;
        _adminUserId = adminUserId;
        SearchCommand = new AsyncRelayCommand(LoadAsync);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        AddPaymentCommand = new AsyncRelayCommand(AddPaymentAsync);
        HistoryCommand = new AsyncRelayCommand(ShowHistoryAsync);
        PreviousHistoryCommand = new AsyncRelayCommand(() => LoadHistoryPageAsync(_historyPage - 1), () => _historyPage > 1);
        NextHistoryCommand = new AsyncRelayCommand(() => LoadHistoryPageAsync(_historyPage + 1), () => _historyPage < _historyPageCount);
        PreviousCommand = new AsyncRelayCommand(() => LoadPageAsync(_page - 1), () => _page > 1);
        NextCommand = new AsyncRelayCommand(() => LoadPageAsync(_page + 1), () => _page < _pageCount);
        SortCommand = new AsyncRelayCommand<DataGridSortRequest>(SortAsync);
        HistorySortCommand = new AsyncRelayCommand<DataGridSortRequest>(SortHistoryAsync);
    }

    public ObservableCollection<PaymentReservationSummary> Reservations { get; } = [];
    public ObservableCollection<PaymentHistoryEntry> PaymentHistory { get; } = [];
    public IReadOnlyList<PaymentStatusFilterOption> StatusFilters { get; } =
    [
        new(null, "Tous les statuts"),
        new(StatutReservation.Confirmee, "Confirmée"),
        new(StatutReservation.EnCours, "En cours"),
        new(StatutReservation.Terminee, "Terminée"),
        new(StatutReservation.Annulee, "Annulée")
    ];
    public IReadOnlyList<PaymentMethodOption> PaymentMethods { get; } =
    [
        new(ModePaiement.Especes, "Espèces"),
        new(ModePaiement.Carte, "Carte"),
        new(ModePaiement.Virement, "Virement")
    ];
    public IReadOnlyList<PaymentSortOption> SortOptions { get; } =
    [
        new("created", "Plus récentes"),
        new("due", "Reste à payer décroissant"),
        new("total", "Total décroissant"),
        new("code", "Code de réservation")
    ];

    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand AddPaymentCommand { get; }
    public AsyncRelayCommand HistoryCommand { get; }
    public AsyncRelayCommand PreviousHistoryCommand { get; }
    public AsyncRelayCommand NextHistoryCommand { get; }
    public AsyncRelayCommand PreviousCommand { get; }
    public AsyncRelayCommand NextCommand { get; }
    public AsyncRelayCommand<DataGridSortRequest> SortCommand { get; }
    public AsyncRelayCommand<DataGridSortRequest> HistorySortCommand { get; }

    public string SearchText { get => _searchText; set => Set(ref _searchText, value); }
    public DateTime? FromDate { get => _fromDate; set => Set(ref _fromDate, value); }
    public DateTime? ToDate { get => _toDate; set => Set(ref _toDate, value); }
    public StatutReservation? SelectedStatusFilter { get => _selectedStatusFilter; set => Set(ref _selectedStatusFilter, value); }
    public string SortBy { get => _sortBy; set => Set(ref _sortBy, value); }
    public string HistorySortBy { get => _historySortBy; set => Set(ref _historySortBy, value); }
    public string AmountText { get => _amountText; set => Set(ref _amountText, value); }
    public ModePaiement SelectedMethod { get => _selectedMethod; set => Set(ref _selectedMethod, value); }
    public string SelectedReservationText { get => _selectedReservationText; private set => Set(ref _selectedReservationText, value); }
    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }
    public string HistoryText { get => _historyText; private set => Set(ref _historyText, value); }
    public string PageLabel { get => _pageLabel; private set => Set(ref _pageLabel, value); }
    public string HistoryPageLabel { get => _historyPageLabel; private set => Set(ref _historyPageLabel, value); }

    public PaymentReservationSummary? SelectedReservation
    {
        get => _selectedReservation;
        set
        {
            if (!Set(ref _selectedReservation, value)) return;
            HistoryText = string.Empty;
            PaymentHistory.Clear();
            _historyPage = _historyPageCount = 1;
            HistoryPageLabel = "Page 1 / 1";
            PreviousHistoryCommand.NotifyCanExecuteChanged();
            NextHistoryCommand.NotifyCanExecuteChanged();
            SelectedReservationText = value is null
                ? "Sélectionne une réservation"
                : $"{value.Code} · {value.Client}{Environment.NewLine}Payé {MoroccanMoney.Format(value.Paid)} · Reste {MoroccanMoney.Format(value.Due)}";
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
        if (FromDate.HasValue && ToDate.HasValue && FromDate.Value.Date > ToDate.Value.Date)
        {
            StatusText = "La date de début doit précéder la date de fin.";
            return false;
        }
        try
        {
            var result = await _payments.GetReservationsPageAsync(SearchText, FromDate, ToDate,
                SelectedStatusFilter, requestedPage, PageSize, sort: SortBy);
            _page = result.Page;
            _pageCount = result.PageCount;
            Reservations.Clear();
            foreach (var reservation in result.Items) Reservations.Add(reservation);
            SelectedReservation = null;
            UpdatePageStatus();
            StatusText = string.Empty;
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de charger la liste des paiements.");
            StatusText = "Impossible de charger les paiements. Vérifie la connexion à la base.";
            return false;
        }
    }

    private async Task AddPaymentAsync()
    {
        if (SelectedReservation is not PaymentReservationSummary reservation ||
            !decimal.TryParse(AmountText, NumberStyles.Number, CultureInfo.CurrentCulture, out var amount))
        {
            StatusText = "Sélectionne une réservation et vérifie le montant.";
            return;
        }
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _payments.AddPaymentAsync(reservation.Id, _adminUserId, amount, SelectedMethod));
            var message = result.Message ?? (result.IsSuccessful
                ? $"Paiement enregistré. Reste {MoroccanMoney.Format(result.Due)}."
                : "Paiement refusé.");
            if (result.IsSuccessful)
            {
                AmountText = string.Empty;
                await LoadAsync();
            }
            StatusText = message;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec de l’enregistrement d’un paiement pour la réservation {ReservationId}.",
                reservation.Id);
            StatusText = "Impossible d’enregistrer le paiement. Vérifie la connexion à la base.";
        }
    }

    private async Task ShowHistoryAsync()
    {
        if (SelectedReservation is not PaymentReservationSummary reservation)
        {
            StatusText = "Sélectionne une réservation pour consulter son historique.";
            return;
        }
        await LoadHistoryPageAsync(1);
    }

    private Task<bool> LoadHistoryPageAsync(int requestedPage) => _loadQueue.EnqueueAsync(() => LoadHistoryPageAsyncCoreAsync(requestedPage));

    private async Task<bool> LoadHistoryPageAsyncCoreAsync(int requestedPage)
    {
        if (SelectedReservation is not PaymentReservationSummary reservation) return false;
        try
        {
            var result = await _payments.GetHistoryPageAsync(reservation.Id, requestedPage, HistoryPageSize, sort: HistorySortBy);
            _historyPage = result.Page;
            _historyPageCount = result.PageCount;
            PaymentHistory.Clear();
            foreach (var payment in result.Items) PaymentHistory.Add(payment);
            HistoryText = result.TotalCount == 0 ? "Aucun paiement enregistré." : string.Empty;
            HistoryPageLabel = $"Page {_historyPage} / {_historyPageCount}";
            PreviousHistoryCommand.NotifyCanExecuteChanged();
            NextHistoryCommand.NotifyCanExecuteChanged();
            StatusText = $"Historique de {reservation.Code}";
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de charger l’historique des paiements de la réservation {ReservationId}.",
                reservation.Id);
            StatusText = "Impossible de charger l’historique des paiements.";
            return false;
        }
    }

    private void UpdatePageStatus()
    {
        PageLabel = $"Page {_page} / {_pageCount}";
        PreviousCommand.NotifyCanExecuteChanged();
        NextCommand.NotifyCanExecuteChanged();
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}




