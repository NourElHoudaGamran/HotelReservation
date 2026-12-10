using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace Hotel.Data.Services;

public sealed class SmtpEmailSender(EmailSettings settings, ILogger<SmtpEmailSender> logger)
{
    public async Task<bool> SendReservationConfirmationAsync(string recipient, string reservationCode,
        byte[] reservationPdf, CancellationToken token = default)
    {
        var body = new BodyBuilder
        {
            TextBody = $"Votre réservation {reservationCode} est confirmée. Le bon PDF joint contient les dates, la chambre, le nombre de personnes, le montant en MAD et le QR Code."
        };
        body.Attachments.Add($"Reservation-{reservationCode}.pdf", reservationPdf,
            new ContentType("application", "pdf"));
        return await SendAsync(recipient, $"Confirmation de réservation {reservationCode}", body.ToMessageBody(),
            reservationCode, token);
    }

    public Task<bool> SendReservationCancellationAsync(string recipient, string reservationCode,
        CancellationToken token = default)
    {
        var body = new BodyBuilder
        {
            TextBody = $"Votre réservation {reservationCode} a été annulée. Contactez l’hôtel pour toute question concernant votre dossier."
        };
        return SendAsync(recipient, $"Annulation de réservation {reservationCode}", body.ToMessageBody(),
            reservationCode, token);
    }

    private async Task<bool> SendAsync(string recipient, string subject, MimeEntity body,
        string reservationCode, CancellationToken token)
    {
        if (!settings.IsConfigured)
        {
            logger.LogWarning("Courriel non envoyé pour {ReservationCode} : configuration SMTP absente ou invalide.", reservationCode);
            return false;
        }

        if (!EmailSettings.IsValidMailbox(recipient))
        {
            logger.LogWarning("Courriel non envoyé pour {ReservationCode} : adresse destinataire invalide.", reservationCode);
            return false;
        }

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(settings.SenderName, settings.SenderAddress));
            message.To.Add(MailboxAddress.Parse(recipient));
            message.Subject = subject;
            message.Body = body;

            using var client = new SmtpClient();
            var socketOptions = !settings.UseTls
                ? SecureSocketOptions.None
                : settings.Port == 465
                    ? SecureSocketOptions.SslOnConnect
                    : SecureSocketOptions.StartTls;
            await client.ConnectAsync(settings.Host, settings.Port, socketOptions, token);
            if (!string.IsNullOrWhiteSpace(settings.Username))
                await client.AuthenticateAsync(settings.Username, settings.Password, token);
            await MailKit.IMailTransportExtensions.SendAsync(client, message, token);
            await client.DisconnectAsync(true, token);
            logger.LogInformation("Courriel envoyé pour la réservation {ReservationCode} ({Subject}).", reservationCode, subject);
            return true;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Échec de l’envoi du courriel de réservation {ReservationCode}.", reservationCode);
            return false;
        }
    }
}

public sealed class EmailSettings
{
    public string Host { get; init; } = string.Empty;
    public int Port { get; init; } = 587;
    public bool UseTls { get; init; } = true;
    public string Username { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string SenderName { get; init; } = "HotelReservation";
    public string SenderAddress { get; init; } = string.Empty;
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host) &&
        !string.Equals(Host.Trim(), "smtp.example.com", StringComparison.OrdinalIgnoreCase) &&
        Port is >= 1 and <= 65535 &&
        IsValidMailbox(SenderAddress) &&
        (string.IsNullOrWhiteSpace(Username) == string.IsNullOrWhiteSpace(Password));

    internal static bool IsValidMailbox(string? address)
    {
        if (string.IsNullOrWhiteSpace(address)) return false;
        var normalized = address.Trim();
        if (!MailboxAddress.TryParse(normalized, out var mailbox) ||
            !string.Equals(mailbox.Address, normalized, StringComparison.OrdinalIgnoreCase))
            return false;

        var at = normalized.IndexOf('@');
        return at > 0 && at < normalized.Length - 1 && at == normalized.LastIndexOf('@');
    }
}
