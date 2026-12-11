using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Hotel.Data.Services;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin.ViewModels;

public sealed class OverviewViewModel : INotifyPropertyChanged
{
    private static readonly CultureInfo MoroccanCulture = CultureInfo.GetCultureInfo("fr-MA");
    private readonly AdminDashboardService _dashboard;
    private readonly ILogger<OverviewViewModel> _logger;
    private readonly AsyncRequestQueue _queue;
    private string _monthLabel = string.Empty;
    private string _occupancyText = string.Empty;
    private string _revenueText = string.Empty;
    private string _statusText = string.Empty;
    private PlotModel _revenuePlot = new();

    public OverviewViewModel(AdminDashboardService dashboard, ILogger<OverviewViewModel> logger, AsyncRequestQueue queue)
    {
        _dashboard = dashboard;
        _logger = logger;
        _queue = queue;
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
    }

    public ObservableCollection<MonthlyRevenue> MonthlyRevenues { get; } = [];
    public PlotModel RevenuePlot { get => _revenuePlot; private set => Set(ref _revenuePlot, value); }
    public ObservableCollection<string> Statuses { get; } = [];
    public ObservableCollection<string> PopularTypes { get; } = [];
    public ObservableCollection<string> Arrivals { get; } = [];
    public ObservableCollection<string> Departures { get; } = [];
    public ObservableCollection<string> UnpaidReservations { get; } = [];
    public AsyncRelayCommand RefreshCommand { get; }

    public string MonthLabel { get => _monthLabel; private set => Set(ref _monthLabel, value); }
    public string OccupancyText { get => _occupancyText; private set => Set(ref _occupancyText, value); }
    public string RevenueText { get => _revenueText; private set => Set(ref _revenueText, value); }
    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }

    public event PropertyChangedEventHandler? PropertyChanged;

    public Task InitializeAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        try
        {
            var now = DateTime.Today;
            var snapshot = await _queue.EnqueueAsync(() => _dashboard.GetSnapshotAsync(now.Year, now.Month, DateOnly.FromDateTime(now)));
            var revenues = await _queue.EnqueueAsync(() => _dashboard.GetMonthlyRevenuesAsync(now.Year));

            MonthLabel = now.ToString("MMMM yyyy", MoroccanCulture);
            OccupancyText = $"{snapshot.TauxOccupation:N1}%";
            RevenueText = MoroccanMoney.Format(snapshot.Revenus);
            Replace(MonthlyRevenues, revenues);
            var revenuePlot = new PlotModel { TextColor = OxyColor.FromRgb(33, 45, 61) };
            var monthAxis = new CategoryAxis { Position = AxisPosition.Left };
            foreach (var revenue in revenues) monthAxis.Labels.Add(revenue.MoisNom);
            revenuePlot.Axes.Add(monthAxis);
            revenuePlot.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Minimum = 0,
                Title = "Montant (MAD)",
                LabelFormatter = value => MoroccanMoney.Format((decimal)value),
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromRgb(224, 228, 232)
            });
            var revenueSeries = new BarSeries { FillColor = OxyColor.FromRgb(168, 59, 85), StrokeThickness = 0 };
            foreach (var revenue in revenues) revenueSeries.Items.Add(new BarItem((double)revenue.Montant));
            revenuePlot.Series.Add(revenueSeries);
            RevenuePlot = revenuePlot;
            Replace(Statuses, snapshot.Statuts.Select(item => $"{item.Statut} : {item.Nombre}"));
            Replace(PopularTypes, snapshot.TypesDemandes.Select(item => $"{item.Type} : {item.Reservations} réservation(s)"));
            Replace(Arrivals, Format(snapshot.Arrivees));
            Replace(Departures, Format(snapshot.Departs));
            Replace(UnpaidReservations, Format(snapshot.Impayes));
            StatusText = string.Empty;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de charger les indicateurs du tableau de bord.");
            StatusText = "Impossible de charger les indicateurs. Vérifie la connexion à la base.";
        }
    }

    private static IEnumerable<string> Format(IEnumerable<ReservationAlert> alerts) =>
        alerts.Select(item => $"{item.Code} · {item.Client} · chambre {item.Chambre} · reste {MoroccanMoney.Format(item.Reste)}");

    private static void Replace<T>(ObservableCollection<T> destination, IEnumerable<T> values)
    {
        destination.Clear();
        foreach (var value in values) destination.Add(value);
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}



