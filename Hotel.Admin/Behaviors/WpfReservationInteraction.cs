using System.Windows;
using Hotel.Admin.ViewModels;
using Microsoft.Win32;

namespace Hotel.Admin.Behaviors;

public sealed class WpfReservationInteraction : IReservationInteraction
{
    public bool ConfirmCancellation() => MessageBox.Show(Application.Current.MainWindow,
        "Annuler cette réservation ?", "Confirmation", MessageBoxButton.YesNo,
        MessageBoxImage.Warning) == MessageBoxResult.Yes;

    public string? ChoosePdfPath(string fileName)
    {
        var dialog = new SaveFileDialog { FileName = fileName, Filter = "Document PDF|*.pdf" };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
