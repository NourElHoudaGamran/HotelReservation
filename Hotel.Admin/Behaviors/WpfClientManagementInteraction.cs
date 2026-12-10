using System.Windows;
using Hotel.Admin.ViewModels;

namespace Hotel.Admin.Behaviors;

public sealed class WpfClientManagementInteraction : IClientManagementInteraction
{
    public bool ConfirmDeletion(string fullName) => MessageBox.Show(Application.Current.MainWindow,
        $"Supprimer ou désactiver le compte de {fullName} ? Un client ayant un historique sera conservé et désactivé.",
        "Confirmer la suppression", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
}
