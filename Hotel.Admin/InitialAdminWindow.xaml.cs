using System.Windows;
using Hotel.Admin.ViewModels;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin;

public partial class InitialAdminWindow : Window
{
    public InitialAdminWindow(UserManagementService users, ILogger<InitialAdminViewModel> logger, AsyncRequestQueue queue)
    {
        InitializeComponent();
        var viewModel = new InitialAdminViewModel(users, logger, queue);
        DataContext = viewModel;
        viewModel.AdministratorCreated += () => DialogResult = true;
    }
}

