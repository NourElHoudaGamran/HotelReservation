using Hotel.Data.Logging;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hotel.Tests.Unit;

public sealed class EmailAndLoggingSafetyTests
{
    [Fact]
    public void EmailSettings_AcceptsValidAuthenticatedAndRelayConfigurations()
    {
        Assert.True(CreateSettings().IsConfigured);
        Assert.True(CreateSettings(username: "relay-user", password: "relay-password").IsConfigured);
    }

    [Fact]
    public void EmailSettings_RejectsPlaceholdersInvalidPortsSendersAndUnpairedCredentials()
    {
        Assert.False(CreateSettings(host: "smtp.example.com").IsConfigured);
        Assert.False(CreateSettings(port: 0).IsConfigured);
        Assert.False(CreateSettings(port: 65536).IsConfigured);
        Assert.False(CreateSettings(senderAddress: "invalid-address").IsConfigured);
        Assert.False(CreateSettings(senderAddress: "local-only").IsConfigured);
        Assert.False(CreateSettings(username: "relay-user").IsConfigured);
        Assert.False(CreateSettings(password: "relay-password").IsConfigured);
    }

    [Fact]
    public async Task SmtpSender_DoesNotAttemptSendWithInvalidConfiguration()
    {
        var sender = new SmtpEmailSender(new EmailSettings(), NullLogger<SmtpEmailSender>.Instance);

        var sent = await sender.SendReservationCancellationAsync("client@example.invalid", "RES-TEST");

        Assert.False(sent);
    }

    [Fact]
    public async Task SmtpSender_RejectsRecipientWithoutDomainBeforeNetwork()
    {
        var sender = new SmtpEmailSender(CreateSettings(), NullLogger<SmtpEmailSender>.Instance);

        var sent = await sender.SendReservationCancellationAsync("local-only", "RES-TEST");

        Assert.False(sent);
    }

    [Fact]
    public void FileLogger_RedactsSecretsFromMessagesAndExceptionText()
    {
        var directory = Path.Combine(Path.GetTempPath(), "HotelReservation-Logs-" + Guid.NewGuid().ToString("N"));
        const string messageSecret = "MessageSecret-DoNotLog-592";
        const string exceptionSecret = "ExceptionSecret-DoNotLog-846";

        try
        {
            using (var provider = new HotelFileLoggerProvider(directory))
            {
                var logger = provider.CreateLogger("T12.Security");
                logger.LogInformation("Password={Password}; ApiToken={ApiToken}", messageSecret, messageSecret);
                logger.LogError(new InvalidOperationException("pwd=" + exceptionSecret), "Test exception redaction");
            }

            var logFile = Assert.Single(Directory.GetFiles(directory, "hotel-*.log"));
            var contents = File.ReadAllText(logFile);

            Assert.DoesNotContain(messageSecret, contents, StringComparison.Ordinal);
            Assert.DoesNotContain(exceptionSecret, contents, StringComparison.Ordinal);
            Assert.Contains("[REDACTED]", contents, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    private static EmailSettings CreateSettings(string host = "smtp.test.invalid", int port = 587,
        string senderAddress = "hotel@example.invalid", string username = "", string password = "") => new()
    {
        Host = host,
        Port = port,
        UseTls = true,
        SenderName = "Hotel Test",
        SenderAddress = senderAddress,
        Username = username,
        Password = password
    };
}
