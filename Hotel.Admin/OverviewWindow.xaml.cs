using System.Windows;
using Hotel.Admin.ViewModels;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin;

public partial class OverviewWindow : Window
{
    public OverviewWindow(AdminDashboardService dashboard, ILogger<OverviewViewModel> logger, AsyncRequestQueue queue)
    {
        InitializeComponent();
        var viewModel = new OverviewViewModel(dashboard, logger, queue);
        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.InitializeAsync();
    }
}

