using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin.ViewModels;

public sealed class ImportExportViewModel : INotifyPropertyChanged
{
    private readonly ImportExportService _service;
    private readonly IImportExportFileDialog _fileDialog;
    private readonly ILogger<ImportExportViewModel> _logger;
    private readonly AsyncRequestQueue _queue;
    private string _statusText = string.Empty;
    private string _reportText = string.Empty;

    public ImportExportViewModel(ImportExportService service, IImportExportFileDialog fileDialog,
        ILogger<ImportExportViewModel> logger, AsyncRequestQueue queue)
    {
        _service = service;
        _fileDialog = fileDialog;
        _logger = logger;
        _queue = queue;
        ExportClientsCsvCommand = new AsyncRelayCommand(() => ExportAsync("Clients", excel: false));
        ExportReservationsCsvCommand = new AsyncRelayCommand(() => ExportAsync("Reservations", excel: false));
        ExportPaymentsCsvCommand = new AsyncRelayCommand(() => ExportAsync("Payments", excel: false));
        ExportClientsExcelCommand = new AsyncRelayCommand(() => ExportAsync("Clients", excel: true));
        ExportReservationsExcelCommand = new AsyncRelayCommand(() => ExportAsync("Reservations", excel: true));
        ExportPaymentsExcelCommand = new AsyncRelayCommand(() => ExportAsync("Payments", excel: true));
        ImportClientsCommand = new AsyncRelayCommand(() => ImportAsync("Clients"));
        ImportRoomsCommand = new AsyncRelayCommand(() => ImportAsync("Rooms"));
    }

    public AsyncRelayCommand ExportClientsCsvCommand { get; }
    public AsyncRelayCommand ExportReservationsCsvCommand { get; }
    public AsyncRelayCommand ExportPaymentsCsvCommand { get; }
    public AsyncRelayCommand ExportClientsExcelCommand { get; }
    public AsyncRelayCommand ExportReservationsExcelCommand { get; }
    public AsyncRelayCommand ExportPaymentsExcelCommand { get; }
    public AsyncRelayCommand ImportClientsCommand { get; }
    public AsyncRelayCommand ImportRoomsCommand { get; }
    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }
    public string ReportText { get => _reportText; private set => Set(ref _reportText, value); }
    public event PropertyChangedEventHandler? PropertyChanged;

    private async Task ExportAsync(string kind, bool excel)
    {
        try
        {
            var extension = excel ? ".xlsx" : ".csv";
            var path = _fileDialog.ChooseExportPath($"{kind}-{DateTime.Now:yyyyMMdd}{extension}", excel);
            if (string.IsNullOrWhiteSpace(path)) return;
            var content = kind switch
            {
                "Clients" => await _queue.EnqueueAsync(() => _service.ExportClientsAsync(excel)),
                "Reservations" => await _queue.EnqueueAsync(() => _service.ExportReservationsAsync(excel)),
                _ => await _queue.EnqueueAsync(() => _service.ExportPaymentsAsync(excel))
            };
            await File.WriteAllBytesAsync(path, content);
            ReportText = string.Empty;
            StatusText = $"Export enregistré : {path}";
            _logger.LogInformation("Export {Kind} terminé au format {Format}.", kind, excel ? "Excel" : "CSV");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec de l’export {Kind} au format {Format}.", kind, excel ? "Excel" : "CSV");
            StatusText = "Export impossible. Vérifie la connexion à la base et les droits sur le fichier.";
        }
    }

    private async Task ImportAsync(string kind)
    {
        try
        {
            var path = _fileDialog.ChooseImportPath();
            if (string.IsNullOrWhiteSpace(path)) return;
            var isExcel = Path.GetExtension(path).Equals(".xlsx", StringComparison.OrdinalIgnoreCase);
            ImportReport report;
            if (kind == "Clients" && isExcel)
            {
                await using var stream = File.OpenRead(path);
                report = await _queue.EnqueueAsync(() => _service.ImportClientsExcelAsync(stream));
            }
            else if (kind == "Clients")
            {
                using var reader = File.OpenText(path);
                report = await _queue.EnqueueAsync(() => _service.ImportClientsCsvAsync(reader));
            }
            else if (isExcel)
            {
                await using var stream = File.OpenRead(path);
                report = await _queue.EnqueueAsync(() => _service.ImportRoomsExcelAsync(stream));
            }
            else
            {
                using var reader = File.OpenText(path);
                report = await _queue.EnqueueAsync(() => _service.ImportRoomsCsvAsync(reader));
            }

            var displayedIssues = report.RejectedRows.Take(25)
                .Select(issue => $"Ligne {issue.Line} : {issue.Reason}").ToList();
            var extraCount = report.RejectedRows.Count - displayedIssues.Count;
            if (extraCount > 0) displayedIssues.Add($"… et {extraCount} autre(s) ligne(s) refusée(s).");
            ReportText = string.Join(Environment.NewLine, displayedIssues);
            StatusText = $"Import terminé. Lignes acceptées : {report.AcceptedRows}. " +
                          $"Lignes refusées : {report.RejectedRows.Count}.";
            _logger.LogInformation("Import {Kind} terminé : {AcceptedRows} ligne(s) acceptée(s), {RejectedRows} refusée(s).",
                kind, report.AcceptedRows, report.RejectedRows.Count);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Échec de l’import {Kind}.", kind);
            ReportText = string.Empty;
            StatusText = "Import impossible. Vérifie le format du fichier, la connexion à la base et les droits d’accès.";
        }
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}



