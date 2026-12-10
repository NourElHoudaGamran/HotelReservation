using Hotel.Data.Data;
using System.Data;
using Hotel.Data.Models;
using Hotel.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Data.Services;

public sealed class UserManagementService(HotelDbContext dbContext, ILogger<UserManagementService> logger)
{
    public Task<bool> HasAdministratorAsync(CancellationToken token = default) =>
        dbContext.Utilisateurs.AnyAsync(user => user.Role == RoleUtilisateur.Admin, token);

    public async Task<UserManagementResult> CreateFirstAdministratorAsync(
        string nom, string prenom, string email, string password, CancellationToken token = default)
    {
        var normalizedEmail = (email ?? string.Empty).Trim().ToUpperInvariant();
        if (!IsValidStaff(nom, prenom, normalizedEmail, password, RoleUtilisateur.Admin))
            return UserManagementResult.Invalid("Vérifie les champs. Le mot de passe doit contenir 10 caractères, une lettre et un chiffre.");

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        if (await dbContext.Utilisateurs.AnyAsync(user => user.Role == RoleUtilisateur.Admin, token))
            return UserManagementResult.Invalid("Un administrateur existe déjà. Utilise la page de connexion.");
        if (await dbContext.Utilisateurs.AnyAsync(user => user.Email == normalizedEmail, token))
            return UserManagementResult.Invalid("Cette adresse email est déjà utilisée.");

        var administrator = new Utilisateur
        {
            Nom = nom.Trim(), Prenom = prenom.Trim(), Email = normalizedEmail,
            MotDePasseHash = PasswordHashing.Hash(password), Role = RoleUtilisateur.Admin, Actif = true
        };
        dbContext.Utilisateurs.Add(administrator);
        await dbContext.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        logger.LogInformation("Premier compte administrateur créé : {UserId}.", administrator.Id);
        return UserManagementResult.Success(administrator.Id, "Compte administrateur créé. Tu peux maintenant te connecter.");
    }

    public async Task<IReadOnlyList<UserAccountSummary>> GetStaffAsync(
        string? search = null, RoleUtilisateur? role = null, bool? active = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Utilisateurs.AsNoTracking()
            .Where(user => user.Role == RoleUtilisateur.Admin || user.Role == RoleUtilisateur.Employe);
        if (role.HasValue) query = query.Where(user => user.Role == role.Value);
        if (active.HasValue) query = query.Where(user => user.Actif == active.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(user => user.Nom.ToUpper().Contains(term) ||
                                        user.Prenom.ToUpper().Contains(term) ||
                                        user.Email.ToUpper().Contains(term));
        }

        return await query.OrderBy(user => user.Nom).ThenBy(user => user.Prenom)
            .Select(user => new UserAccountSummary(user.Id, user.Nom, user.Prenom, user.Email,
                user.Role, user.Actif, user.DateCreation))
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<UserAccountSummary>> GetStaffPageAsync(
        string? search = null, RoleUtilisateur? role = null, bool? active = null,
        int page = 1, int pageSize = 10, CancellationToken cancellationToken = default,
        string sort = "name")
    {
        var query = dbContext.Utilisateurs.AsNoTracking()
            .Where(user => user.Role == RoleUtilisateur.Admin || user.Role == RoleUtilisateur.Employe);
        if (role.HasValue) query = query.Where(user => user.Role == role.Value);
        if (active.HasValue) query = query.Where(user => user.Actif == active.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(user => user.Nom.ToUpper().Contains(term) ||
                user.Prenom.ToUpper().Contains(term) || user.Email.ToUpper().Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var ordered = sort switch
        {
            "email" or "email_asc" => query.OrderBy(user => user.Email).ThenBy(user => user.Id),
            "email_desc" => query.OrderByDescending(user => user.Email).ThenBy(user => user.Id),
            "role" or "role_asc" => query.OrderBy(user => user.Role).ThenBy(user => user.Nom).ThenBy(user => user.Id),
            "role_desc" => query.OrderByDescending(user => user.Role).ThenBy(user => user.Nom).ThenBy(user => user.Id),
            "firstName" => query.OrderBy(user => user.Prenom).ThenBy(user => user.Id),
            "firstName_desc" => query.OrderByDescending(user => user.Prenom).ThenBy(user => user.Id),
            "active" => query.OrderBy(user => user.Actif).ThenBy(user => user.Id),
            "active_desc" => query.OrderByDescending(user => user.Actif).ThenBy(user => user.Id),
            "created_asc" => query.OrderBy(user => user.DateCreation).ThenBy(user => user.Id),
            "created" or "created_desc" => query.OrderByDescending(user => user.DateCreation).ThenByDescending(user => user.Id),
            "name_desc" => query.OrderByDescending(user => user.Nom).ThenByDescending(user => user.Prenom).ThenBy(user => user.Id),
            _ => query.OrderBy(user => user.Nom).ThenBy(user => user.Prenom).ThenBy(user => user.Id)
        };
        var items = await ordered
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(user => new UserAccountSummary(user.Id, user.Nom, user.Prenom, user.Email,
                user.Role, user.Actif, user.DateCreation))
            .ToListAsync(cancellationToken);
        return new PagedResult<UserAccountSummary>(items, total, page, pageSize);
    }

    public async Task<UserManagementResult> CreateStaffAsync(
        string nom, string prenom, string email, string password, RoleUtilisateur role,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = (email ?? string.Empty).Trim().ToUpperInvariant();
        if (!IsValidStaff(nom, prenom, normalizedEmail, password, role))
            return UserManagementResult.Invalid("Vérifie les champs et la complexité du mot de passe.");

        if (await dbContext.Utilisateurs.AnyAsync(user => user.Email == normalizedEmail, cancellationToken))
            return UserManagementResult.Invalid("Cette adresse email est déjà utilisée.");

        var user = new Utilisateur
        {
            Nom = nom.Trim(),
            Prenom = prenom.Trim(),
            Email = normalizedEmail,
            MotDePasseHash = PasswordHashing.Hash(password),
            Role = role,
            Actif = true
        };
        dbContext.Utilisateurs.Add(user);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Compte du personnel créé : {UserId}, rôle {Role}.", user.Id, user.Role);
            return UserManagementResult.Success(user.Id);
        }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(exception, "Échec de création d’un compte du personnel en base de données.");
            return UserManagementResult.Invalid("Cette adresse email est déjà utilisée.");
        }
    }

    public async Task<UserManagementResult> SetStaffActiveAsync(
        int userId, bool active, int currentAdminId, CancellationToken cancellationToken = default)
    {
        if (userId == currentAdminId && !active)
            return UserManagementResult.Invalid("Tu ne peux pas désactiver ton propre compte.");

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var user = await dbContext.Utilisateurs.SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);
        if (user is null || user.Role is not (RoleUtilisateur.Admin or RoleUtilisateur.Employe))
            return UserManagementResult.Invalid("Compte introuvable.");

        if (!active && user.Role == RoleUtilisateur.Admin && user.Actif)
        {
            var activeAdminCount = await dbContext.Utilisateurs.CountAsync(
                candidate => candidate.Role == RoleUtilisateur.Admin && candidate.Actif, cancellationToken);
            if (activeAdminCount <= 1)
                return UserManagementResult.Invalid("Le dernier administrateur actif ne peut pas être désactivé.");
        }

        user.Actif = active;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("État du compte du personnel {UserId} modifié : actif={Active}.", user.Id, active);
        return UserManagementResult.Success(user.Id);
    }

    public async Task<UserManagementResult> UpdateStaffAsync(
        int userId, string nom, string prenom, string email, RoleUtilisateur role,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = (email ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(nom) || nom.Trim().Length > 100 ||
            string.IsNullOrWhiteSpace(prenom) || prenom.Trim().Length > 100 ||
            normalizedEmail.Length > 254 || !normalizedEmail.Contains('@', StringComparison.Ordinal) ||
            role is not (RoleUtilisateur.Admin or RoleUtilisateur.Employe))
            return UserManagementResult.Invalid("Vérifie le nom, le prénom, l’email et le rôle.");

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var user = await dbContext.Utilisateurs.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null || user.Role is not (RoleUtilisateur.Admin or RoleUtilisateur.Employe))
            return UserManagementResult.Invalid("Compte introuvable.");

        if (await dbContext.Utilisateurs.AnyAsync(candidate => candidate.Id != userId && candidate.Email == normalizedEmail, cancellationToken))
            return UserManagementResult.Invalid("Cette adresse email est déjà utilisée.");

        if (user.Actif && user.Role == RoleUtilisateur.Admin && role != RoleUtilisateur.Admin)
        {
            var activeAdminCount = await dbContext.Utilisateurs.CountAsync(
                candidate => candidate.Role == RoleUtilisateur.Admin && candidate.Actif, cancellationToken);
            if (activeAdminCount <= 1)
                return UserManagementResult.Invalid("Le dernier administrateur actif ne peut pas être rétrogradé.");
        }

        var previousRole = user.Role;
        user.Nom = nom.Trim();
        user.Prenom = prenom.Trim();
        user.Email = normalizedEmail;
        user.Role = role;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Compte du personnel {UserId} modifié (rôle {PreviousRole} vers {Role}).",
            user.Id, previousRole, user.Role);
        return UserManagementResult.Success(user.Id, "Compte modifié.");
    }

    public async Task<UserManagementResult> ResetPasswordAsync(
        int userId, string newPassword, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 10 ||
            !newPassword.Any(char.IsLetter) || !newPassword.Any(char.IsDigit))
            return UserManagementResult.Invalid("Le mot de passe doit contenir au moins 10 caractères, une lettre et un chiffre.");

        var user = await dbContext.Utilisateurs.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null || user.Role is not (RoleUtilisateur.Admin or RoleUtilisateur.Employe))
            return UserManagementResult.Invalid("Compte introuvable.");

        user.MotDePasseHash = PasswordHashing.Hash(newPassword);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Mot de passe réinitialisé pour le compte du personnel {UserId}.", user.Id);
        return UserManagementResult.Success(user.Id, "Mot de passe réinitialisé.");
    }

    public async Task<UserManagementResult> DeleteStaffAsync(
        int userId, int currentAdminId, CancellationToken cancellationToken = default)
    {
        if (userId == currentAdminId)
            return UserManagementResult.Invalid("Tu ne peux pas supprimer ton propre compte.");

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var user = await dbContext.Utilisateurs.SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);
        if (user is null || user.Role is not (RoleUtilisateur.Admin or RoleUtilisateur.Employe))
            return UserManagementResult.Invalid("Compte introuvable.");

        if (user.Role == RoleUtilisateur.Admin && user.Actif)
        {
            var activeAdminCount = await dbContext.Utilisateurs.CountAsync(
                candidate => candidate.Role == RoleUtilisateur.Admin && candidate.Actif, cancellationToken);
            if (activeAdminCount <= 1)
                return UserManagementResult.Invalid("Le dernier administrateur actif ne peut pas être supprimé.");
        }

        var hasHistory = await dbContext.Reservations.AnyAsync(
                             reservation => reservation.CreeParUtilisateurId == userId, cancellationToken) ||
                         await dbContext.Paiements.AnyAsync(
                             payment => payment.EnregistreParUtilisateurId == userId, cancellationToken);
        if (hasHistory)
        {
            user.Actif = false;
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            logger.LogInformation("Compte du personnel {UserId} désactivé car il conserve un historique.", user.Id);
            return UserManagementResult.Success(user.Id, "Le compte a été désactivé car il possède un historique.");
        }

        dbContext.Utilisateurs.Remove(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Compte du personnel {UserId} supprimé.", userId);
        return UserManagementResult.Success(userId);
    }

    private static bool IsValidStaff(string nom, string prenom, string email, string password, RoleUtilisateur role) =>
        !string.IsNullOrWhiteSpace(nom) && nom.Trim().Length <= 100 &&
        !string.IsNullOrWhiteSpace(prenom) && prenom.Trim().Length <= 100 &&
        email.Length <= 254 && email.Contains('@', StringComparison.Ordinal) &&
        password is not null && password.Length >= 10 && password.Any(char.IsLetter) && password.Any(char.IsDigit) &&
        role is RoleUtilisateur.Admin or RoleUtilisateur.Employe;
}

public sealed record UserAccountSummary(int Id, string Nom, string Prenom, string Email,
    RoleUtilisateur Role, bool Actif, DateTime DateCreation);

public sealed record UserManagementResult(bool IsSuccessful, int? UserId, string? Message)
{
    public static UserManagementResult Invalid(string message) => new(false, null, message);
    public static UserManagementResult Success(int userId, string? message = null) => new(true, userId, message);
}
