using System.Windows;
using Hotel.Admin.ViewModels;

namespace Hotel.Admin.Behaviors;

public sealed class WpfUserManagementInteraction : IUserManagementInteraction
{
    public bool ConfirmDeletion(string fullName) => MessageBox.Show(Application.Current.MainWindow,
        $"Supprimer le compte de {fullName} ?", "Confirmer la suppression",
        MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
}
