using System.Globalization;
using System.Text;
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
        var parsed = ParseCsv(input);
        var headers = parsed.FirstOrDefault() ?? [];
        var rows = parsed.Skip(1).Select((fields, index) =>
        {
            var values = headers.Select((header, i) => (header, Value: i < fields.Count ? fields[i] : string.Empty))
                .ToDictionary(item => item.header, item => item.Value, StringComparer.OrdinalIgnoreCase);
            return (Number: index + 2, Row: new ClientImportRow
            {
                Nom = Read(values, "Nom"), Prenom = Read(values, "Prenom", "Prénom"), Email = Read(values, "Email"),
                Telephone = Read(values, "Telephone", "Téléphone"),
                NumeroPieceIdentite = Read(values, "NumeroPieceIdentite", "NumeroPiece", "Pièce d'identité")
            });
        });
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
        var parsed = ParseCsv(input);
        var headers = parsed.FirstOrDefault() ?? [];
        var rows = parsed.Skip(1).Select((fields, index) =>
        {
            var values = headers.Select((header, i) => (header, Value: i < fields.Count ? fields[i] : string.Empty))
                .ToDictionary(item => item.header, item => item.Value, StringComparer.OrdinalIgnoreCase);
            return (Number: index + 2, Row: new RoomImportRow
            {
                Numero = Read(values, "Numero", "Numéro"), Etage = Read(values, "Etage", "Étage"),
                TypeChambreId = Read(values, "TypeChambreId", "TypeId"), Etat = Read(values, "Etat", "État")
            });
        });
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
        var properties = typeof(T).GetProperties();
        var output = new StringBuilder();
        output.AppendLine(string.Join(',', properties.Select(property => EscapeCsv(property.Name))));
        foreach (var row in rows)
            output.AppendLine(string.Join(',', properties.Select(property => EscapeCsv(
                Convert.ToString(property.GetValue(row), CultureInfo.InvariantCulture) ?? string.Empty,
                protectFormula: property.PropertyType == typeof(string)))));
        return new System.Text.UTF8Encoding(true).GetBytes(output.ToString());
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Read(IDictionary<string, string> fields, params string[] names)
    {
        foreach (var name in names)
        {
            var match = fields.FirstOrDefault(field => string.Equals(field.Key.Trim(), name, StringComparison.OrdinalIgnoreCase));
            if (match.Key is not null) return match.Value;
        }
        return string.Empty;
    }

    private static string EscapeCsv(string value, bool protectFormula = false)
    {
        if (protectFormula)
        {
            var firstMeaningfulCharacter = 0;
            while (firstMeaningfulCharacter < value.Length &&
                   (char.IsWhiteSpace(value[firstMeaningfulCharacter]) || char.IsControl(value[firstMeaningfulCharacter])))
                firstMeaningfulCharacter++;

            if (firstMeaningfulCharacter < value.Length && value[firstMeaningfulCharacter] is '=' or '+' or '-' or '@')
                value = "'" + value;
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private static List<List<string>> ParseCsv(TextReader reader)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        int code;
        while ((code = reader.Read()) >= 0)
        {
            var character = (char)code;
            if (quoted)
            {
                if (character == '"' && reader.Peek() == '"') { reader.Read(); field.Append('"'); }
                else if (character == '"') quoted = false;
                else field.Append(character);
            }
            else if (character == '"' && field.Length == 0) quoted = true;
            else if (character == ',') { row.Add(field.ToString()); field.Clear(); }
            else if (character is '\r' or '\n')
            {
                if (character == '\r' && reader.Peek() == '\n') reader.Read();
                row.Add(field.ToString()); field.Clear(); rows.Add(row); row = [];
            }
            else field.Append(character);
        }
        if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row); }
        return rows;
    }
}
public sealed class ClientImportRow { public string Nom { get; set; } = ""; public string Prenom { get; set; } = ""; public string Email { get; set; } = ""; public string? Telephone { get; set; } public string? NumeroPieceIdentite { get; set; } }
public sealed class RoomImportRow { public string Numero { get; set; } = ""; public string Etage { get; set; } = ""; public string TypeChambreId { get; set; } = ""; public string Etat { get; set; } = ""; }
public sealed record ClientExportRow(string Nom, string Prenom, string Email, string? Telephone, string? NumeroPieceIdentite, bool Actif);
public sealed record ReservationExportRow(string Code, string Client, string NumeroChambre, DateOnly Arrivee, DateOnly Depart, int Personnes, decimal PrixTotal, string Statut);
public sealed record PaymentExportRow(string CodeReservation, string Client, decimal Montant, string Mode, DateTime DatePaiement);
public sealed record ImportIssue(int Line, string Reason);
public sealed record ImportReport(int AcceptedRows, IReadOnlyList<ImportIssue> RejectedRows);
