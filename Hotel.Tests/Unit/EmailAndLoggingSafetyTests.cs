using Hotel.Data.Logging;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MimeKit;
using System.Net;
using System.Net.Sockets;
using System.Text;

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
    public async Task SmtpSender_SendsConfirmationAndPdfToLoopbackSink()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var logger = new CapturingLogger<SmtpEmailSender>();

        var receiveMessage = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync(timeout.Token);
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
            using var writer = new StreamWriter(stream, Encoding.ASCII, leaveOpen: true)
            {
                NewLine = "\r\n",
                AutoFlush = true
            };
            var message = new StringBuilder();

            await writer.WriteLineAsync("220 localhost test sink");
            string? line;
            while ((line = await reader.ReadLineAsync(timeout.Token)) is not null)
            {
                if (line.StartsWith("EHLO ", StringComparison.OrdinalIgnoreCase) ||
                    line.StartsWith("HELO ", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("250-localhost");
                    await writer.WriteLineAsync("250 SIZE 10000000");
                }
                else if (line.StartsWith("MAIL FROM:", StringComparison.OrdinalIgnoreCase) ||
                         line.StartsWith("RCPT TO:", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("250 OK");
                }
                else if (line.Equals("DATA", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");
                    while ((line = await reader.ReadLineAsync(timeout.Token)) is not null && line != ".")
                        message.AppendLine(line.StartsWith("..", StringComparison.Ordinal) ? line[1..] : line);
                    await writer.WriteLineAsync("250 Accepted");
                }
                else if (line.Equals("QUIT", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("221 Bye");
                    break;
                }
                else
                {
                    await writer.WriteLineAsync("250 OK");
                }
            }

            return message.ToString();
        }, timeout.Token);

        var settings = CreateSettings(host: "127.0.0.1", port: port, senderAddress: "hotel@example.invalid", useTls: false);
        var sender = new SmtpEmailSender(settings, logger);
        var sent = await sender.SendReservationConfirmationAsync("client@example.invalid", "RES-T12-FAKE",
            [0x25, 0x50, 0x44, 0x46], timeout.Token);
        Assert.True(sent, logger.LastException?.ToString() ?? "The local SMTP sink did not accept the message.");
        var mimeBytes = Encoding.UTF8.GetBytes(await receiveMessage.WaitAsync(timeout.Token));
        using var mimeStream = new MemoryStream(mimeBytes);
        var received = MimeMessage.Load(mimeStream);
        Assert.Equal("Confirmation de réservation RES-T12-FAKE", received.Subject);
        Assert.Equal("client@example.invalid", Assert.Single(received.To.Mailboxes).Address);
        var attachment = Assert.Single(received.Attachments);
        Assert.Equal("Reservation-RES-T12-FAKE.pdf", attachment.ContentDisposition?.FileName ?? attachment.ContentType.Name);
        Assert.Equal("application/pdf", attachment.ContentType.MimeType);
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
        string senderAddress = "hotel@example.invalid", string username = "", string password = "",
        bool useTls = true) => new()
    {
        Host = host,
        Port = port,
        UseTls = useTls,
        SenderName = "Hotel Test",
        SenderAddress = senderAddress,
        Username = username,
        Password = password
    };

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public Exception? LastException { get; private set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => LastException = exception;
    }
}
