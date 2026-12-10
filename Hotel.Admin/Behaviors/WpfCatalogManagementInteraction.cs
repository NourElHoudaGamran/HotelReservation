using System.Windows;
using Hotel.Admin.ViewModels;

namespace Hotel.Admin.Behaviors;

public sealed class WpfCatalogManagementInteraction : ICatalogManagementInteraction
{
    public bool ConfirmTypeDeletion(string typeName) => MessageBox.Show(Application.Current.MainWindow,
        $"Supprimer le type « {typeName} » et ses images ? La suppression sera refusée s’il possède encore des chambres.",
        "Confirmer la suppression", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;

    public bool ConfirmRoomRemoval(string roomNumber) => MessageBox.Show(Application.Current.MainWindow,
        $"Supprimer la chambre {roomNumber} ? Si elle possède un historique, elle sera conservée et placée en maintenance.",
        "Confirmer la suppression", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
}
