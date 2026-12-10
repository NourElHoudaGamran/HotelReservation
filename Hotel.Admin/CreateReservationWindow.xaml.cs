using System.Windows;
using Hotel.Admin.ViewModels;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin;

public partial class CreateReservationWindow : Window
{
    public CreateReservationWindow(ReservationManagementService reservations, ReservationDocumentService documents,
        SmtpEmailSender emailSender, ClientManagementService clients, AuthenticationResult admin,
        ILoggerFactory loggerFactory, AsyncRequestQueue queue)
    {
        InitializeComponent();
        var adminUserId = admin.UserId ?? throw new InvalidOperationException("Compte administrateur invalide.");
        var viewModel = new CreateReservationViewModel(reservations, documents, emailSender, clients,
            loggerFactory.CreateLogger<CreateReservationViewModel>(), adminUserId, queue);
        DataContext = viewModel;
        viewModel.ReservationCreated += message =>
        {
            MessageBox.Show(this, message, "Réservation créée", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        };
        Loaded += async (_, _) => await viewModel.InitializeAsync();
    }
}

