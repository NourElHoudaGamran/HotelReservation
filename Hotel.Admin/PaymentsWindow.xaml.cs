using System.Windows;
using Hotel.Admin.ViewModels;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin;

public partial class PaymentsWindow : Window
{
    public PaymentsWindow(PaymentManagementService payments, AuthenticationResult admin, ILogger<PaymentsViewModel> logger, AsyncRequestQueue queue)
    {
        InitializeComponent();
        var adminUserId = admin.UserId ?? throw new InvalidOperationException("Compte administrateur invalide.");
        var viewModel = new PaymentsViewModel(payments, logger, adminUserId, queue);
        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.InitializeAsync();
    }
}

