using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using CsvHelper.Configuration.Attributes;
using Hotel.Data.Data;
using Hotel.Data.Models;
using Hotel.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;

namespace Hotel.Data.Services;

public sealed class ImportExportService(HotelDbContext db)
{
    public async Task<byte[]> ExportClientsAsync(bool excel, CancellationToken token = default)
    {
        var rows = await db.Clients.AsNoTracking().Select(client => new ClientExportRow(
            client.Utilisateur.Nom, client.Utilisateur.Prenom, client.Utilisateur.Email,
            client.Telephone, client.NumeroPieceIdentite, client.Utilisateur.Actif)).ToListAsync(token);
        return Export(rows, excel);
    }

    public async Task<byte[]> ExportReservationsAsync(bool excel, CancellationToken token = default)
    {
        var rows = await db.Reservations.AsNoTracking().Select(item => new ReservationExportRow(
            item.Code, item.Client.Utilisateur.Nom + " " + item.Client.Utilisateur.Prenom,
            item.Chambre.Numero, item.DateArrivee, item.DateDepart, item.NombrePersonnes,
            item.PrixTotal, item.Statut.ToString())).ToListAsync(token);
        return Export(rows, excel);
    }

    public async Task<byte[]> ExportPaymentsAsync(bool excel, CancellationToken token = default)
    {
        var rows = await db.Paiements.AsNoTracking().Select(payment => new PaymentExportRow(
            payment.Reservation.Code, payment.Reservation.Client.Utilisateur.Nom + " " + payment.Reservation.Client.Utilisateur.Prenom,
            payment.Montant, payment.ModePaiement.ToString(), payment.DatePaiement)).ToListAsync(token);
        return Export(rows, excel);
    }

    public async Task<ImportReport> ImportClientsCsvAsync(TextReader input, CancellationToken token = default)
    {
        using var csv = new CsvReader(input, CreateCsvConfiguration());
        var rows = new List<(int Number, ClientImportRow Row)>();
        if (csv.Read())
        {
            csv.ReadHeader();
            while (csv.Read()) rows.Add((csv.Parser.Row, csv.GetRecord<ClientImportRow>()));
        }
        return await ImportClientsAsync(rows, token);
    }

    public async Task<ImportReport> ImportClientsExcelAsync(Stream input, CancellationToken token = default)
    {
        using var workbook = new XLWorkbook(input);
        var sheet = workbook.Worksheet(1);
        var rows = new List<(int Number, ClientImportRow Row)>();
        foreach (var row in sheet.RowsUsed().Skip(1))
            rows.Add((row.RowNumber(), new ClientImportRow
            {
                Nom = row.Cell(1).GetString(), Prenom = row.Cell(2).GetString(), Email = row.Cell(3).GetString(),
                Telephone = row.Cell(4).GetString(), NumeroPieceIdentite = row.Cell(5).GetString()
            }));
        return await ImportClientsAsync(rows, token);
    }

    public async Task<ImportReport> ImportRoomsCsvAsync(TextReader input, CancellationToken token = default)
    {
        using var csv = new CsvReader(input, CreateCsvConfiguration());
        var rows = new List<(int Number, RoomImportRow Row)>();
        if (csv.Read())
        {
            csv.ReadHeader();
            while (csv.Read()) rows.Add((csv.Parser.Row, csv.GetRecord<RoomImportRow>()));
        }
        return await ImportRoomsAsync(rows, token);
    }

    public async Task<ImportReport> ImportRoomsExcelAsync(Stream input, CancellationToken token = default)
    {
        using var workbook = new XLWorkbook(input);
        var sheet = workbook.Worksheet(1);
        var rows = new List<(int Number, RoomImportRow Row)>();
        foreach (var row in sheet.RowsUsed().Skip(1))
            rows.Add((row.RowNumber(), new RoomImportRow
            {
                Numero = row.Cell(1).GetString(), Etage = row.Cell(2).GetString(),
                TypeChambreId = row.Cell(3).GetString(), Etat = row.Cell(4).GetString()
            }));
        return await ImportRoomsAsync(rows, token);
    }

    private async Task<ImportReport> ImportClientsAsync(IEnumerable<(int Number, ClientImportRow Row)> rows, CancellationToken token)
    {
        var accepted = 0; var rejected = new List<ImportIssue>();
        var knownEmails = (await db.Utilisateurs.Select(user => user.Email).ToListAsync(token))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (number, row) in rows)
        {
            var email = (row.Email ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(row.Nom) || string.IsNullOrWhiteSpace(row.Prenom) ||
                row.Nom.Trim().Length > 100 || row.Prenom.Trim().Length > 100 ||
                (row.Telephone?.Trim().Length ?? 0) > 30 ||
                (row.NumeroPieceIdentite?.Trim().Length ?? 0) > 50 ||
                !email.Contains('@', StringComparison.Ordinal) || email.Length > 254 || !knownEmails.Add(email))
            { rejected.Add(new ImportIssue(number, "Identité ou email invalide, ou email déjà utilisé.")); continue; }

            db.Utilisateurs.Add(new Utilisateur
            {
                Nom = row.Nom.Trim(), Prenom = row.Prenom.Trim(), Email = email,
                Role = RoleUtilisateur.Client, Actif = true, MotDePasseHash = null,
                Client = new Client { Telephone = Clean(row.Telephone), NumeroPieceIdentite = Clean(row.NumeroPieceIdentite) }
            });
            accepted++;
        }
        await db.SaveChangesAsync(token);
        return new ImportReport(accepted, rejected);
    }

    private async Task<ImportReport> ImportRoomsAsync(IEnumerable<(int Number, RoomImportRow Row)> rows, CancellationToken token)
    {
        var accepted = 0; var rejected = new List<ImportIssue>();
        var knownNumbers = (await db.Chambres.Select(room => room.Numero).ToListAsync(token))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var knownTypeIds = (await db.TypesChambre.Select(type => type.Id).ToListAsync(token)).ToHashSet();
        foreach (var (number, row) in rows)
        {
            if (string.IsNullOrWhiteSpace(row.Numero) || row.Numero.Trim().Length > 10 ||
                !int.TryParse(row.Etage, out var floor) ||
                !int.TryParse(row.TypeChambreId, out var typeId) ||
                !Enum.TryParse<EtatChambre>(row.Etat, true, out var state) ||
                state is not (EtatChambre.EnService or EtatChambre.EnMaintenance) ||
                !knownTypeIds.Contains(typeId) ||
                !knownNumbers.Add(row.Numero.Trim()))
            { rejected.Add(new ImportIssue(number, "Numéro, étage, type ou état invalide, ou numéro déjà utilisé.")); continue; }

            db.Chambres.Add(new Chambre { Numero = row.Numero.Trim(), Etage = floor, TypeChambreId = typeId, Etat = state });
            accepted++;
        }
        await db.SaveChangesAsync(token);
        return new ImportReport(accepted, rejected);
    }

    private static byte[] Export<T>(IReadOnlyList<T> rows, bool excel)
    {
        if (excel)
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Export");
            sheet.Cell(1, 1).InsertTable(rows);
            sheet.Columns().AdjustToContents();
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }
        using var csvStream = new MemoryStream();
        using (var textWriter = new StreamWriter(csvStream, new UTF8Encoding(true), bufferSize: 1024, leaveOpen: true))
        using (var csv = new CsvWriter(textWriter, CreateCsvConfiguration(detectDelimiter: false)))
            csv.WriteRecords(rows);
        return csvStream.ToArray();
    }

    private static CsvConfiguration CreateCsvConfiguration(bool detectDelimiter = true) => new(CultureInfo.InvariantCulture)
    {
        HasHeaderRecord = true,
        DetectDelimiter = detectDelimiter,
        TrimOptions = TrimOptions.Trim,
        InjectionOptions = InjectionOptions.Escape,
        ExceptionMessagesContainRawData = false
    };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

}
public sealed class ClientImportRow
{
    [Name("Nom")] public string Nom { get; set; } = "";
    [Name("Prenom", "Prénom")] public string Prenom { get; set; } = "";
    [Name("Email")] public string Email { get; set; } = "";
    [Name("Telephone", "Téléphone")] public string? Telephone { get; set; }
    [Name("NumeroPieceIdentite", "NumeroPiece", "Pièce d'identité")] public string? NumeroPieceIdentite { get; set; }
}
public sealed class RoomImportRow
{
    [Name("Numero", "Numéro")] public string Numero { get; set; } = "";
    [Name("Etage", "Étage")] public string Etage { get; set; } = "";
    [Name("TypeChambreId", "TypeId")] public string TypeChambreId { get; set; } = "";
    [Name("Etat", "État")] public string Etat { get; set; } = "";
}
public sealed record ClientExportRow(string Nom, string Prenom, string Email, string? Telephone, string? NumeroPieceIdentite, bool Actif);
public sealed record ReservationExportRow(string Code, string Client, string NumeroChambre, DateOnly Arrivee, DateOnly Depart, int Personnes, decimal PrixTotal, string Statut);
public sealed record PaymentExportRow(string CodeReservation, string Client, decimal Montant, string Mode, DateTime DatePaiement);
public sealed record ImportIssue(int Line, string Reason);
public sealed record ImportReport(int AcceptedRows, IReadOnlyList<ImportIssue> RejectedRows);
