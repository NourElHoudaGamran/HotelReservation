using Hotel.Data.Configuration;
using Hotel.Data.Logging;
using Hotel.Data.Services;
using Hotel.Data.Models.Enums;
using System.Globalization;
using Microsoft.AspNetCore.Localization;
using System.Security.Claims;
using HotelAuthenticationService = Hotel.Data.Services.AuthenticationService;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Configuration locale de développement (chaîne de connexion MySQL) : fichier ignoré par Git, facultatif.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddSingleton(EmailSettingsResolver.Resolve(builder.Configuration));
builder.Services.AddScoped<SmtpEmailSender>();
// Un seul fournisseur de logs est utilisé afin que les exceptions soient toujours assainies.
builder.Logging.ClearProviders();
builder.Logging.AddProvider(new HotelFileLoggerProvider(
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HotelReservation", "Logs")));
var connectionString = Environment.GetEnvironmentVariable(ConnectionStringResolver.EnvironmentVariableName)
    ?? builder.Configuration.GetConnectionString(ConnectionStringResolver.ConnectionStringName);
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        $"Chaîne de connexion MySQL introuvable. Définissez {ConnectionStringResolver.EnvironmentVariableName} " +
        $"ou renseignez ConnectionStrings:{ConnectionStringResolver.ConnectionStringName} dans appsettings.Local.json.");
if (connectionString.Contains("VOTRE_", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("La chaîne MySQL contient encore les valeurs d'exemple. Remplacez-les par vos identifiants locaux.");
builder.Services.AddHotelDbContext(connectionString);
builder.Services.AddAuthentication("HotelCookie")
    .AddCookie("HotelCookie", options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "HotelReservation.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.SlidingExpiration = true;
        options.Events.OnValidatePrincipal = async context =>
        {
            var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var authentication = context.HttpContext.RequestServices.GetRequiredService<HotelAuthenticationService>();
            if (!int.TryParse(userId, out var id) ||
                !await authentication.IsActiveClientAsync(id, context.HttpContext.RequestAborted))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync("HotelCookie");
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
            context.HttpContext.Response.Headers["Retry-After"] =
                Math.Ceiling(retryAfter.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(
            "Trop de tentatives. Attendez un peu avant de réessayer.", cancellationToken);
    };
    options.AddPolicy("account", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

var moroccanCulture = CultureInfo.GetCultureInfo("fr-MA");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(moroccanCulture),
    SupportedCultures = new[] { moroccanCulture },
    SupportedUICultures = new[] { moroccanCulture },
    RequestCultureProviders = Array.Empty<IRequestCultureProvider>()
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
