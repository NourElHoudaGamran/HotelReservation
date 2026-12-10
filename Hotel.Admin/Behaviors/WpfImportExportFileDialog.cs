using System.Windows;
using Hotel.Admin.ViewModels;
using Microsoft.Win32;

namespace Hotel.Admin.Behaviors;

public sealed class WpfImportExportFileDialog : IImportExportFileDialog
{
    public string? ChooseExportPath(string fileName, bool excel)
    {
        var dialog = new SaveFileDialog
        {
            FileName = fileName,
            Filter = excel ? "Classeur Excel|*.xlsx" : "Fichier CSV|*.csv"
        };
        return dialog.ShowDialog(Application.Current.MainWindow) == true ? dialog.FileName : null;
    }

    public string? ChooseImportPath()
    {
        var dialog = new OpenFileDialog { Filter = "CSV ou Excel|*.csv;*.xlsx" };
        return dialog.ShowDialog(Application.Current.MainWindow) == true ? dialog.FileName : null;
    }
}
