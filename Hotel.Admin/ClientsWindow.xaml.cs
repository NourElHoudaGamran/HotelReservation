using System.Windows;
using Hotel.Admin.Behaviors;
using Hotel.Admin.ViewModels;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin;

public partial class ClientsWindow : Window
{
    public ClientsWindow(ClientManagementService clients, ILogger<ClientsViewModel> logger, AsyncRequestQueue queue)
    {
        InitializeComponent();
        var viewModel = new ClientsViewModel(clients, new WpfClientManagementInteraction(), logger, queue);
        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.InitializeAsync();
    }
}

