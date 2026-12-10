using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using Hotel.Data.Models.Enums;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin.ViewModels;

public sealed record ReservationStatusFilter(StatutReservation? Value, string Label);
public sealed record ReservationSortOption(string Value, string Label);

public sealed class ReservationsViewModel : INotifyPropertyChanged
{
    private const int PageSize = 10;
    private readonly ReservationManagementService _reservationsService;
    private readonly ReservationDocumentService _documents;
    private readonly SmtpEmailSender _emailSender;
    private readonly IReservationInteraction _interaction;
    private readonly ILogger<ReservationsViewModel> _logger;
    private readonly AsyncRequestQueue _loadQueue;
    private readonly int _adminUserId;
    private int _page = 1;
    private int _pageCount = 1;
    private string _searchText = string.Empty;
    private DateTime? _arrivalFrom;
    private DateTime? _arrivalTo;
    private StatutReservation? _selectedStatusFilter;
    private string _sortBy = "arrival";
    private AdminReservationSummary? _selectedReservation;
    private string _detailsText = string.Empty;
    private DateTime? _arrivalDate;
    private DateTime? _departureDate;
    private string _guestsText = string.Empty;
    private string _statusText = string.Empty;
    private string _pageLabel = "Page 1 / 1";

    public ReservationsViewModel(ReservationManagementService reservationsService,
        ReservationDocumentService documents, SmtpEmailSender emailSender,
        IReservationInteraction interaction, ILogger<ReservationsViewModel> logger, int adminUserId, AsyncRequestQueue loadQueue)
    {
        _reservationsService = reservationsService;
        _documents = documents;
        _emailSender = emailSender;
        _interaction = interaction;
        _logger = logger;
        _loadQueue = loadQueue;
        _adminUserId = adminUserId;
        SearchCommand = new AsyncRelayCommand(LoadAsync);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        CreateReservationCommand = new RelayCommand(() => CreateReservationRequested?.Invoke());
        UpdateDatesCommand = new AsyncRelayCommand(UpdateDatesAsync);
        CheckInCommand = new AsyncRelayCommand(() => ChangeStatusAsync(StatutReservation.EnCours));
        CheckOutCommand = new AsyncRelayCommand(() => ChangeStatusAsync(StatutReservation.Terminee));
        CancelCommand = new AsyncRelayCommand(() => ChangeStatusAsync(StatutReservation.Annulee));
        DownloadPdfCommand = new AsyncRelayCommand(DownloadPdfAsync);
        PreviousCommand = new AsyncRelayCommand(() => LoadPageAsync(_page - 1), () => _page > 1);
        NextCommand = new AsyncRelayCommand(() => LoadPageAsync(_page + 1), () => _page < _pageCount);
        SortCommand = new AsyncRelayCommand<DataGridSortRequest>(SortAsync);
    }

    public ObservableCollection<AdminReservationSummary> Reservations { get; } = [];
    public IReadOnlyList<ReservationStatusFilter> StatusFilters { get; } =
    [
        new(null, "Tous les statuts"),
        new(StatutReservation.Confirmee, "Confirmée"),
        new(StatutReservation.EnCours, "En cours"),
        new(StatutReservation.Terminee, "Terminée"),
        new(StatutReservation.Annulee, "Annulée")
    ];
    public IReadOnlyList<ReservationSortOption> SortOptions { get; } =
    [
        new("created", "Plus récentes"),
        new("arrival", "Date d’arrivée croissante"),
        new("departure", "Date de départ croissante"),
        new("price", "Prix décroissant")
    ];
    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand CreateReservationCommand { get; }
    public AsyncRelayCommand UpdateDatesCommand { get; }
    public AsyncRelayCommand CheckInCommand { get; }
    public AsyncRelayCommand CheckOutCommand { get; }
    public AsyncRelayCommand CancelCommand { get; }
    public AsyncRelayCommand DownloadPdfCommand { get; }
    public AsyncRelayCommand PreviousCommand { get; }
    public AsyncRelayCommand NextCommand { get; }
    public AsyncRelayCommand<DataGridSortRequest> SortCommand { get; }
    public event Action? CreateReservationRequested;
    public event PropertyChangedEventHandler? PropertyChanged;

    public string SearchText { get => _searchText; set => Set(ref _searchText, value); }
    public DateTime? ArrivalFrom { get => _arrivalFrom; set => Set(ref _arrivalFrom, value); }
    public DateTime? ArrivalTo { get => _arrivalTo; set => Set(ref _arrivalTo, value); }
    public StatutReservation? SelectedStatusFilter { get => _selectedStatusFilter; set => Set(ref _selectedStatusFilter, value); }
    public string SortBy { get => _sortBy; set => Set(ref _sortBy, value); }
    public string DetailsText { get => _detailsText; private set => Set(ref _detailsText, value); }
    public DateTime? ArrivalDate { get => _arrivalDate; set => Set(ref _arrivalDate, value); }
    public DateTime? DepartureDate { get => _departureDate; set => Set(ref _departureDate, value); }
    public string GuestsText { get => _guestsText; set => Set(ref _guestsText, value); }
    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }
    public string PageLabel { get => _pageLabel; private set => Set(ref _pageLabel, value); }

    public AdminReservationSummary? SelectedReservation
    {
        get => _selectedReservation;
        set
        {
            if (!Set(ref _selectedReservation, value)) return;
            if (value is null)
            {
                DetailsText = string.Empty;
                ArrivalDate = DepartureDate = null;
                GuestsText = string.Empty;
                return;
            }
            ArrivalDate = value.Arrivee.ToDateTime(TimeOnly.MinValue);
            DepartureDate = value.Depart.ToDateTime(TimeOnly.MinValue);
            GuestsText = value.Personnes.ToString();
            DetailsText = $"{value.Code}{Environment.NewLine}{value.Client}{Environment.NewLine}" +
                $"{value.TypeChambre}, chambre {value.NumeroChambre}{Environment.NewLine}" +
                $"{value.Arrivee:dd/MM/yyyy} – {value.Depart:dd/MM/yyyy}{Environment.NewLine}" +
                $"{value.Personnes} personne(s) · {MoroccanMoney.Format(value.Prix)}{Environment.NewLine}{value.Statut}";
        }
    }

    public Task InitializeAsync() => LoadAsync();
    public Task RefreshAsync() => LoadAsync();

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
        if (ArrivalFrom.HasValue && ArrivalTo.HasValue && ArrivalFrom.Value.Date > ArrivalTo.Value.Date)
        {
            StatusText = "La date de début doit être antérieure ou égale à la date de fin.";
            return false;
        }
        try
        {
            var result = await _reservationsService.GetAdminReservationsPageAsync(SearchText,
                SelectedStatusFilter, ArrivalFrom.HasValue ? DateOnly.FromDateTime(ArrivalFrom.Value) : null,
                ArrivalTo.HasValue ? DateOnly.FromDateTime(ArrivalTo.Value) : null, requestedPage, PageSize,
                sort: SortBy);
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
            _logger.LogError(exception, "Impossible de charger la liste des réservations.");
            StatusText = "Impossible de charger les réservations. Vérifie la connexion à la base.";
            return false;
        }
    }

    private async Task UpdateDatesAsync()
    {
        if (SelectedReservation is not AdminReservationSummary reservation ||
            ArrivalDate is not DateTime arrival || DepartureDate is not DateTime departure ||
            !int.TryParse(GuestsText, out var guests))
        {
            StatusText = "Sélectionne une réservation et complète les dates et le nombre de personnes.";
            return;
        }
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _reservationsService.UpdateConfirmedAsync(reservation.Id, _adminUserId,
                DateOnly.FromDateTime(arrival), DateOnly.FromDateTime(departure), guests));
            if (result.IsSuccessful) await LoadAsync();
            StatusText = result.Message ?? (result.IsSuccessful ? "Réservation modifiée." : "Modification impossible.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec de la modification de la réservation {ReservationId}.", reservation.Id);
            StatusText = "Impossible de modifier la réservation. Vérifie les dates et la connexion à la base.";
        }
    }

    private async Task ChangeStatusAsync(StatutReservation status)
    {
        if (SelectedReservation is not AdminReservationSummary reservation)
        {
            StatusText = "Sélectionne une réservation.";
            return;
        }
        if (status == StatutReservation.Annulee && !_interaction.ConfirmCancellation()) return;
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _reservationsService.SetStatusAsync(reservation.Id, _adminUserId, status));
            var message = result.Message ?? (result.IsSuccessful ? "État mis à jour." : "Mise à jour impossible.");
            if (result.IsSuccessful && status == StatutReservation.Annulee)
            {
                try
                {
                    if (!await _emailSender.SendReservationCancellationAsync(reservation.Email, reservation.Code))
                        message += " L’email d’annulation n’a pas pu être envoyé.";
                }
                catch { message += " L’envoi de l’email d’annulation a échoué."; }
            }
            if (result.IsSuccessful) await LoadAsync();
            StatusText = message;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec du changement d’état de la réservation {ReservationId} vers {Status}.",
                reservation.Id, status);
            StatusText = "Impossible de modifier l’état de la réservation.";
        }
    }

    private async Task DownloadPdfAsync()
    {
        if (SelectedReservation is not AdminReservationSummary reservation)
        {
            StatusText = "Sélectionne une réservation.";
            return;
        }
        try
        {
            var pdf = await _loadQueue.EnqueueAsync(() => _documents.GeneratePdfAsync(reservation.Code));
            if (pdf is null)
            {
                StatusText = "Bon introuvable.";
                return;
            }
            var path = _interaction.ChoosePdfPath($"Reservation-{reservation.Code}.pdf");
            if (string.IsNullOrWhiteSpace(path)) return;
            await File.WriteAllBytesAsync(path, pdf);
            StatusText = "Bon PDF enregistré.";
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible d’enregistrer le PDF de la réservation {ReservationCode}.", reservation.Code);
            StatusText = "Impossible de générer ou d’enregistrer le bon PDF.";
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




