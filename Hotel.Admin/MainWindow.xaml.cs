using System.Windows;
using Hotel.Admin.ViewModels;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin;

public partial class MainWindow : Window
{
    public MainWindow(AuthenticationService authenticationService, ILoggerFactory loggerFactory,
        AsyncRequestQueue queue, Action<AuthenticationResult> openDashboard)
    {
        InitializeComponent();
        var viewModel = new LoginViewModel(authenticationService, loggerFactory.CreateLogger<LoginViewModel>(), queue);
        DataContext = viewModel;
        viewModel.Authenticated += result =>
        {
            openDashboard(result);
            Close();
        };
    }
}
