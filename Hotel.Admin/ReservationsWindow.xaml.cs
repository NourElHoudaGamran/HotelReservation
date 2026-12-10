using System.Windows;
using Hotel.Admin.Behaviors;
using Hotel.Admin.ViewModels;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin;

public partial class ReservationsWindow : Window
{
    public ReservationsWindow(ReservationManagementService reservations, ReservationDocumentService documents,
        SmtpEmailSender emailSender, ClientManagementService clients, CatalogManagementService catalog,
        AuthenticationResult admin, ILoggerFactory loggerFactory, AsyncRequestQueue queue)
    {
        InitializeComponent();
        var adminUserId = admin.UserId ?? throw new InvalidOperationException("Compte administrateur invalide.");
        var viewModel = new ReservationsViewModel(reservations, documents, emailSender,
            new WpfReservationInteraction(), loggerFactory.CreateLogger<ReservationsViewModel>(), adminUserId, queue);
        DataContext = viewModel;
        viewModel.CreateReservationRequested += async () =>
        {
            try
            {
                await queue.DrainAsync();
                var window = new CreateReservationWindow(reservations, documents, emailSender, clients, admin, loggerFactory, queue) { Owner = this };
                if (window.ShowDialog() == true) { await queue.DrainAsync(); await viewModel.RefreshAsync(); }
            }
            catch (Exception exception)
            {
                loggerFactory.CreateLogger<ReservationsWindow>()
                    .LogError(exception, "Impossible d’ouvrir le formulaire de réservation.");
                MessageBox.Show(this, "Impossible d’ouvrir le formulaire de réservation.", "Réservation",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };
        Loaded += async (_, _) => await viewModel.InitializeAsync();
    }
}


