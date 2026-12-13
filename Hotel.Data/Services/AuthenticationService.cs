using System.Security.Cryptography;
using System.Text;
using Hotel.Data.Data;
using Hotel.Data.Models;
using Hotel.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Data.Services;

public sealed class AuthenticationService(HotelDbContext dbContext, ILogger<AuthenticationService> logger)
{
    public Task<bool> IsActiveClientAsync(int userId, CancellationToken cancellationToken = default) =>
        dbContext.Utilisateurs.AsNoTracking().AnyAsync(user => user.Id == userId &&
            user.Actif && user.Role == RoleUtilisateur.Client, cancellationToken);

    public async Task<RegistrationResult> ChangePasswordAsync(int userId, string currentPassword,
        string newPassword, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Utilisateurs.SingleOrDefaultAsync(item => item.Id == userId &&
            item.Actif && item.Role == RoleUtilisateur.Client, cancellationToken);
        if (user is null || string.IsNullOrEmpty(user.MotDePasseHash) ||
            !PasswordHashing.Verify(currentPassword, user.MotDePasseHash))
        {
            logger.LogWarning("Échec du changement de mot de passe pour l’utilisateur {UserId}.", userId);
            return RegistrationResult.InvalidInput();
        }
        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 10 ||
            !newPassword.Any(char.IsLetter) || !newPassword.Any(char.IsDigit))
            return RegistrationResult.InvalidInput();

        user.MotDePasseHash = PasswordHashing.Hash(newPassword);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Mot de passe modifié pour l’utilisateur {UserId}.", user.Id);
        return RegistrationResult.Success(user.Id);
    }

    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 210_000;

    public async Task<OwnPasswordChangeResult> ChangeOwnAdministratorPasswordAsync(
        AuthenticationResult? currentAdmin, string? currentPassword, string? newPassword,
        string? confirmationPassword, CancellationToken cancellationToken = default)
    {
        if (currentAdmin is not { IsAuthenticated: true, Role: RoleUtilisateur.Admin, UserId: > 0 } ||
            string.IsNullOrEmpty(currentPassword))
            return OwnPasswordChangeResult.Failed(OwnPasswordChangeFailure.InvalidSession);

        var userId = currentAdmin.UserId!.Value;
        var user = await dbContext.Utilisateurs.SingleOrDefaultAsync(item => item.Id == userId &&
            item.Actif && item.Role == RoleUtilisateur.Admin, cancellationToken);
        if (user is null || string.IsNullOrEmpty(user.MotDePasseHash))
            return OwnPasswordChangeResult.Failed(OwnPasswordChangeFailure.InvalidSession);
        if (!PasswordHashing.Verify(currentPassword, user.MotDePasseHash))
            return OwnPasswordChangeResult.Failed(OwnPasswordChangeFailure.CurrentPasswordIncorrect);
        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 10 ||
            !newPassword.Any(char.IsLetter) || !newPassword.Any(char.IsDigit))
            return OwnPasswordChangeResult.Failed(OwnPasswordChangeFailure.NewPasswordInvalid);
        if (!string.Equals(newPassword, confirmationPassword, StringComparison.Ordinal))
            return OwnPasswordChangeResult.Failed(OwnPasswordChangeFailure.ConfirmationMismatch);
        if (string.Equals(currentPassword, newPassword, StringComparison.Ordinal))
            return OwnPasswordChangeResult.Failed(OwnPasswordChangeFailure.SamePassword);

        user.MotDePasseHash = PasswordHashing.Hash(newPassword);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Mot de passe personnel modifié pour l’administrateur {AdminUserId}.", user.Id);
        return OwnPasswordChangeResult.Success(user.Id);
    }
    public async Task<AuthenticationResult> AuthenticateAsync(
        string email,
        string password,
        RoleUtilisateur requiredRole,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(email);
        var user = await dbContext.Utilisateurs
            .SingleOrDefaultAsync(x => x.Email == normalizedEmail, cancellationToken);

        if (user is null || !user.Actif || user.Role != requiredRole ||
            string.IsNullOrEmpty(user.MotDePasseHash) || !VerifyPassword(password, user.MotDePasseHash))
        {
            logger.LogWarning("Échec de connexion pour le rôle {RequiredRole}.", requiredRole);
            return AuthenticationResult.InvalidCredentials();
        }

        logger.LogInformation("Connexion réussie pour l’utilisateur {UserId} avec le rôle {Role}.",
            user.Id, user.Role);
        return AuthenticationResult.Success(user.Id, user.Role, user.Nom, user.Prenom, user.Email);
    }

    public async Task<RegistrationResult> RegisterClientAsync(
        RegisterClientRequest request,
        CancellationToken cancellationToken = default,
        bool allowExistingClientActivation = false)
    {
        var email = NormalizeEmail(request.Email);
        if (!IsValidRegistration(request, email))
        {
            return RegistrationResult.InvalidInput();
        }

        var user = await dbContext.Utilisateurs
            .SingleOrDefaultAsync(x => x.Email == email, cancellationToken);

        if (user is not null)
        {
            if (!user.Actif || user.Role != RoleUtilisateur.Client || !string.IsNullOrEmpty(user.MotDePasseHash))
            {
                return RegistrationResult.EmailAlreadyUsed();
            }

            if (!allowExistingClientActivation)
            {
                return RegistrationResult.ActivationRestrictedToLocalDemo();
            }

            user.Nom = request.Nom.Trim();
            user.Prenom = request.Prenom.Trim();
            user.MotDePasseHash = HashPassword(request.Password);
            var client = await dbContext.Clients.SingleOrDefaultAsync(x => x.UtilisateurId == user.Id, cancellationToken);
            if (client is null)
            {
                return RegistrationResult.InvalidInput();
            }
            client.Telephone = NormalizeOptional(request.Telephone);
        }
        else
        {
            user = new Utilisateur
            {
                Nom = request.Nom.Trim(),
                Prenom = request.Prenom.Trim(),
                Email = email,
                MotDePasseHash = HashPassword(request.Password),
                Role = RoleUtilisateur.Client,
                Actif = true
            };
            user.Client = new Client { Telephone = NormalizeOptional(request.Telephone) };
            dbContext.Utilisateurs.Add(user);
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Compte client créé ou activé pour l’utilisateur {UserId}.", user.Id);
            return RegistrationResult.Success(user.Id);
        }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(exception, "Échec de l’enregistrement d’un compte client en base de données.");
            return RegistrationResult.EmailAlreadyUsed();
        }
    }

    private static bool IsValidRegistration(RegisterClientRequest request, string email) =>
        !string.IsNullOrWhiteSpace(request.Nom) && request.Nom.Trim().Length <= 100 &&
        !string.IsNullOrWhiteSpace(request.Prenom) && request.Prenom.Trim().Length <= 100 &&
        email.Length <= 254 && email.Contains('@', StringComparison.Ordinal) &&
        !string.IsNullOrEmpty(request.Password) && request.Password.Length >= 10 && request.Password.Any(char.IsLetter) &&
        request.Password.Any(char.IsDigit) && (request.Telephone?.Trim().Length ?? 0) <= 30;

    private static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToUpperInvariant();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return $"pbkdf2-sha256${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string encodedHash)
    {
        var parts = encodedHash.Split('$');
        if (parts.Length != 4 || parts[0] != "pbkdf2-sha256" ||
            !int.TryParse(parts[1], out var iterations) || iterations < 100_000 || iterations > 1_000_000)
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expectedHash = Convert.FromBase64String(parts[3]);
            var actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expectedHash.Length);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

public sealed record RegisterClientRequest(string Nom, string Prenom, string Email, string Password, string? Telephone);

public sealed record AuthenticationResult(bool IsAuthenticated, int? UserId, RoleUtilisateur? Role,
    string? Nom, string? Prenom, string? Email)
{
    public static AuthenticationResult InvalidCredentials() => new(false, null, null, null, null, null);
    public static AuthenticationResult Success(int id, RoleUtilisateur role, string nom, string prenom, string email) =>
        new(true, id, role, nom, prenom, email);
}

public enum OwnPasswordChangeFailure
{
    None,
    InvalidSession,
    CurrentPasswordIncorrect,
    NewPasswordInvalid,
    ConfirmationMismatch,
    SamePassword
}

public sealed record OwnPasswordChangeResult(bool IsSuccessful, int? UserId, OwnPasswordChangeFailure Failure)
{
    public static OwnPasswordChangeResult Success(int userId) =>
        new(true, userId, OwnPasswordChangeFailure.None);
    public static OwnPasswordChangeResult Failed(OwnPasswordChangeFailure failure) =>
        new(false, null, failure);
}
public sealed record RegistrationResult(bool IsSuccessful, int? UserId, string? Error)
{
    public static RegistrationResult InvalidInput() => new(false, null, "Les informations saisies ne sont pas valides.");
    public static RegistrationResult EmailAlreadyUsed() => new(false, null, "Cette adresse email est déjà utilisée.");
    public static RegistrationResult ActivationRestrictedToLocalDemo() =>
        new(false, null, "L’activation d’un compte créé à l’hôtel est réservée à la démonstration locale.");
    public static RegistrationResult Success(int id) => new(true, id, null);
}
