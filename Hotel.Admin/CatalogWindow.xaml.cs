using System.Windows;
using Hotel.Admin.Behaviors;
using Hotel.Admin.ViewModels;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin;

public partial class CatalogWindow : Window
{
    public CatalogWindow(CatalogManagementService catalog, ILogger<CatalogViewModel> logger, AsyncRequestQueue queue)
    {
        InitializeComponent();
        var viewModel = new CatalogViewModel(catalog, new WpfImageFilePicker(),
            new WpfCatalogManagementInteraction(), logger, queue);
        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.InitializeAsync();
    }
}

