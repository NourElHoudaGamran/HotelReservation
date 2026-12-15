using Hotel.Data.Data;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Microsoft.Extensions.Logging;

namespace Hotel.Data.Services;

public sealed class ReservationDocumentService(HotelDbContext db, ILogger<ReservationDocumentService> logger)
{
    static ReservationDocumentService() => QuestPDF.Settings.License = LicenseType.Community;

    public async Task<byte[]?> GeneratePdfAsync(string code, CancellationToken token = default)
    {
        try
        {
            var data = await db.Reservations.AsNoTracking()
                .Where(item => item.Code == code)
                .Select(item => new ReservationDocumentData(item.Code, item.Client.Utilisateur.Nom,
                    item.Client.Utilisateur.Prenom, item.Client.Utilisateur.Email,
                    item.Chambre.Numero, item.Chambre.TypeChambre.Nom, item.DateArrivee, item.DateDepart,
                    item.NombrePersonnes, item.PrixTotal, item.Statut.ToString()))
                .SingleOrDefaultAsync(token);
            if (data is null) return null;

            var pdf = GeneratePdf(data);
            logger.LogInformation("Bon PDF généré pour la réservation {ReservationCode}.", code);
            return pdf;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Échec de génération du bon PDF pour la réservation {ReservationCode}.", code);
            throw;
        }
    }

    public async Task<CustomerReservationPdf?> GenerateCustomerPdfAsync(int reservationId, int clientUserId,
        CancellationToken token = default)
    {
        try
        {
            var data = await db.Reservations.AsNoTracking()
                .Where(item => item.Id == reservationId && item.Client.UtilisateurId == clientUserId)
                .Select(item => new ReservationDocumentData(item.Code, item.Client.Utilisateur.Nom,
                    item.Client.Utilisateur.Prenom, item.Client.Utilisateur.Email,
                    item.Chambre.Numero, item.Chambre.TypeChambre.Nom, item.DateArrivee, item.DateDepart,
                    item.NombrePersonnes, item.PrixTotal, item.Statut.ToString()))
                .SingleOrDefaultAsync(token);
            if (data is null) return null;

            var pdf = GeneratePdf(data);
            logger.LogInformation("Bon PDF téléchargé par le client {ClientUserId} pour la réservation {ReservationCode}.",
                clientUserId, data.Code);
            return new CustomerReservationPdf(data.Code, pdf);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Échec de génération du PDF de la réservation {ReservationId} pour le client {ClientUserId}.",
                reservationId, clientUserId);
            throw;
        }
    }

    private static byte[] GeneratePdf(ReservationDocumentData data)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(data.Code, QRCodeGenerator.ECCLevel.Q);
        var qrImage = new PngByteQRCode(qrData).GetGraphic(8);

        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(42);
            page.DefaultTextStyle(style => style.FontSize(11).FontColor("#243532"));
            page.Header().Column(column =>
            {
                column.Item().Text("4AURAS").FontSize(25).Bold().FontColor("#6C1E34");
                column.Item().Text("BON DE RÉSERVATION").FontSize(13).SemiBold().FontColor("#A36A3D");
            });
            page.Content().PaddingVertical(24).Column(column =>
            {
                column.Spacing(11);
                column.Item().Text($"Code de réservation : {data.Code}").Bold().FontSize(14);
                column.Item().Text($"Client : {data.Prenom} {data.Nom}");
                column.Item().Text($"Email : {data.Email}");
                column.Item().Text($"Chambre : {data.TypeChambre}, numéro {data.NumeroChambre}");
                column.Item().Text($"Séjour : {data.Arrivee:dd/MM/yyyy} au {data.Depart:dd/MM/yyyy}");
                column.Item().Text($"Nombre de personnes : {data.Personnes}");
                column.Item().Text($"Prix total : {MoroccanMoney.Format(data.PrixTotal)}").Bold();
                column.Item().Text($"État : {data.Statut}");
                column.Item().PaddingTop(16).AlignCenter().Width(150).Image(qrImage);
                column.Item().AlignCenter().Text("Ce QR contient votre référence de réservation. Présentez-la à la réception.").FontSize(9).FontColor(Colors.Grey.Darken1);
            });
            page.Footer().AlignCenter().Text("Document généré par 4AURAS").FontSize(9).FontColor(Colors.Grey.Darken1);
        })).GeneratePdf();
    }
}

internal sealed record ReservationDocumentData(string Code, string Nom, string Prenom, string Email,
    string NumeroChambre, string TypeChambre, DateOnly Arrivee, DateOnly Depart,
    int Personnes, decimal PrixTotal, string Statut);

public sealed record CustomerReservationPdf(string Code, byte[] Content);
