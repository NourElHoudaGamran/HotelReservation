using System.Windows;
using Hotel.Admin.ViewModels;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin;

public partial class ChangePasswordWindow : Window
{
    public ChangePasswordWindow(AuthenticationService authentication, AuthenticationResult currentAdmin,
        ILogger<ChangePasswordViewModel> logger, AsyncRequestQueue queue)
    {
        InitializeComponent();
        var viewModel = new ChangePasswordViewModel(authentication, currentAdmin, logger, queue);
        DataContext = viewModel;
        viewModel.CloseRequested += (_, _) => DialogResult = viewModel.IsCompleted;
        Closed += (_, _) => viewModel.ClearSensitiveInput();
    }
}