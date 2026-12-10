using System.Windows;
using Hotel.Admin.Behaviors;
using Hotel.Admin.ViewModels;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin;

public partial class ImportExportWindow : Window
{
    public ImportExportWindow(ImportExportService service, ILogger<ImportExportViewModel> logger, AsyncRequestQueue queue)
    {
        InitializeComponent();
        DataContext = new ImportExportViewModel(service, new WpfImportExportFileDialog(), logger, queue);
    }
}

