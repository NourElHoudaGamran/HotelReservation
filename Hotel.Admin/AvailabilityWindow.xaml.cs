using System.Windows;
using Hotel.Data.Services;
using Hotel.Admin.ViewModels;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin;

public partial class AvailabilityWindow : Window
{
    public AvailabilityWindow(ReservationManagementService reservations, CatalogManagementService catalog,
        ILogger<AvailabilityViewModel> logger, AsyncRequestQueue queue)
    {
        InitializeComponent();
        var viewModel = new AvailabilityViewModel(reservations, catalog, logger, queue);
        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.InitializeAsync();
    }
}

