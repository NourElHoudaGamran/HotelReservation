using System.Linq.Expressions;
using Hotel.Data.Data;
using Hotel.Data.Models;
using Hotel.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;
using System.Data;
using Microsoft.Extensions.Logging;

namespace Hotel.Data.Services;

public sealed class ClientManagementService(HotelDbContext db, ILogger<ClientManagementService> logger)
{
    public Task<ClientProfileData?> GetProfileAsync(int userId, CancellationToken token = default) =>
        db.Clients.AsNoTracking().Where(client => client.UtilisateurId == userId)
            .Select(client => new ClientProfileData(client.Utilisateur.Nom, client.Utilisateur.Prenom,
                client.Utilisateur.Email, client.Telephone))
            .SingleOrDefaultAsync(token);

    public async Task<ClientOperationResult> UpdateProfileAsync(int userId, string nom, string prenom,
        string email, string? telephone, CancellationToken token = default)
    {
        var client = await db.Clients.Include(item => item.Utilisateur)
            .SingleOrDefaultAsync(item => item.UtilisateurId == userId, token);
        if (client is null || !client.Utilisateur.Actif)
            return ClientOperationResult.Fail("Compte client introuvable.");
        var normalizedEmail = (email ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(nom) || nom.Trim().Length > 100 ||
            string.IsNullOrWhiteSpace(prenom) || prenom.Trim().Length > 100 ||
            !normalizedEmail.Contains('@', StringComparison.Ordinal) || normalizedEmail.Length > 254 ||
            (telephone?.Trim().Length ?? 0) > 30)
            return ClientOperationResult.Fail("Vérifie les informations saisies.");
        if (await db.Utilisateurs.AnyAsync(user => user.Id != userId && user.Email == normalizedEmail, token))
            return ClientOperationResult.Fail("Cette adresse email est déjà utilisée.");

        client.Utilisateur.Nom = nom.Trim(); client.Utilisateur.Prenom = prenom.Trim();
        client.Utilisateur.Email = normalizedEmail; client.Telephone = Clean(telephone);
        await db.SaveChangesAsync(token);
        logger.LogInformation("Profil modifié par le client utilisateur {UserId}.", userId);
        return ClientOperationResult.Ok(client.Id);
    }

    public Task<List<ClientSummary>> SearchAsync(string? term, bool? active = null, CancellationToken token = default)
    {
        return BuildClientQuery(term, active).OrderBy(client => client.Utilisateur.Nom)
            .Select(ToClientSummary()).ToListAsync(token);
    }

    public async Task<PagedResult<ClientSummary>> SearchPageAsync(string? term, bool? active = null,
        int page = 1, int pageSize = 10, CancellationToken token = default, string sort = "name")
    {
        var query = BuildClientQuery(term, active);
        var total = await query.CountAsync(token);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var ordered = sort switch
        {
            "email" or "email_asc" => query.OrderBy(client => client.Utilisateur.Email).ThenBy(client => client.Id),
            "email_desc" => query.OrderByDescending(client => client.Utilisateur.Email).ThenBy(client => client.Id),
            "firstName" => query.OrderBy(client => client.Utilisateur.Prenom).ThenBy(client => client.Id),
            "firstName_desc" => query.OrderByDescending(client => client.Utilisateur.Prenom).ThenBy(client => client.Id),
            "phone" => query.OrderBy(client => client.Telephone).ThenBy(client => client.Id),
            "phone_desc" => query.OrderByDescending(client => client.Telephone).ThenBy(client => client.Id),
            "active" => query.OrderBy(client => client.Utilisateur.Actif).ThenBy(client => client.Id),
            "active_desc" => query.OrderByDescending(client => client.Utilisateur.Actif).ThenBy(client => client.Id),
            "reservations" or "reservations_desc" => query.OrderByDescending(client => client.Reservations.Count).ThenBy(client => client.Id),
            "reservations_asc" => query.OrderBy(client => client.Reservations.Count).ThenBy(client => client.Id),
            "created" or "created_desc" => query.OrderByDescending(client => client.Utilisateur.DateCreation).ThenByDescending(client => client.Id),
            "created_asc" => query.OrderBy(client => client.Utilisateur.DateCreation).ThenBy(client => client.Id),
            "name_desc" => query.OrderByDescending(client => client.Utilisateur.Nom).ThenByDescending(client => client.Utilisateur.Prenom).ThenBy(client => client.Id),
            _ => query.OrderBy(client => client.Utilisateur.Nom).ThenBy(client => client.Utilisateur.Prenom).ThenBy(client => client.Id)
        };
        var items = await ordered
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(ToClientSummary()).ToListAsync(token);
        return new PagedResult<ClientSummary>(items, total, page, pageSize);
    }

    private IQueryable<Client> BuildClientQuery(string? term, bool? active)
    {
        var query = db.Clients.AsNoTracking().AsQueryable();
        if (active.HasValue) query = query.Where(client => client.Utilisateur.Actif == active.Value);
        if (!string.IsNullOrWhiteSpace(term))
        {
            var keyword = term.Trim().ToUpperInvariant();
            query = query.Where(client => client.Utilisateur.Nom.ToUpper().Contains(keyword) ||
                client.Utilisateur.Prenom.ToUpper().Contains(keyword) ||
                client.Utilisateur.Email.ToUpper().Contains(keyword) ||
                (client.Telephone != null && client.Telephone.ToUpper().Contains(keyword)));
        }
        return query;
    }

    private static Expression<Func<Client, ClientSummary>> ToClientSummary() => client =>
        new ClientSummary(client.Id, client.Utilisateur.Nom, client.Utilisateur.Prenom,
            client.Utilisateur.Email, client.Telephone, client.NumeroPieceIdentite,
            client.Utilisateur.Actif, client.Reservations.Count);

    public async Task<ClientOperationResult> CreateCounterClientAsync(string nom, string prenom, string email,
        string? telephone, string? identityNumber, CancellationToken token = default)
    {
        var normalizedEmail = (email ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(nom) || nom.Trim().Length > 100 ||
            string.IsNullOrWhiteSpace(prenom) || prenom.Trim().Length > 100 ||
            !normalizedEmail.Contains('@', StringComparison.Ordinal) || normalizedEmail.Length > 254 ||
            (telephone?.Trim().Length ?? 0) > 30 || (identityNumber?.Trim().Length ?? 0) > 50)
            return ClientOperationResult.Fail("Vérifie les informations saisies.");
        if (await db.Utilisateurs.AnyAsync(user => user.Email == normalizedEmail, token))
            return ClientOperationResult.Fail("Cette adresse email est déjà utilisée.");

        var user = new Utilisateur
        {
            Nom = nom.Trim(), Prenom = prenom.Trim(), Email = normalizedEmail,
            Role = RoleUtilisateur.Client, MotDePasseHash = null, Actif = true,
            Client = new Client
            {
                Telephone = Clean(telephone), NumeroPieceIdentite = Clean(identityNumber)
            }
        };
        db.Utilisateurs.Add(user);
        try
        {
            await db.SaveChangesAsync(token);
            logger.LogInformation("Fiche client créée au comptoir : {ClientId}, utilisateur {UserId}.",
                user.Client.Id, user.Id);
            return ClientOperationResult.Ok(user.Client.Id);
        }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(exception, "Échec de création d’une fiche client en base de données.");
            return ClientOperationResult.Fail("Cette adresse email est déjà utilisée.");
        }
    }

    public async Task<ClientOperationResult> UpdateAsync(int clientId, string nom, string prenom, string email,
        string? telephone, string? identityNumber, CancellationToken token = default)
    {
        var client = await db.Clients.Include(item => item.Utilisateur)
            .SingleOrDefaultAsync(item => item.Id == clientId, token);
        if (client is null) return ClientOperationResult.Fail("Client introuvable.");
        var normalizedEmail = (email ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(nom) || nom.Trim().Length > 100 ||
            string.IsNullOrWhiteSpace(prenom) || prenom.Trim().Length > 100 ||
            !normalizedEmail.Contains('@', StringComparison.Ordinal) || normalizedEmail.Length > 254 ||
            (telephone?.Trim().Length ?? 0) > 30 || (identityNumber?.Trim().Length ?? 0) > 50)
            return ClientOperationResult.Fail("Vérifie les informations saisies.");
        if (await db.Utilisateurs.AnyAsync(user => user.Id != client.UtilisateurId && user.Email == normalizedEmail, token))
            return ClientOperationResult.Fail("Cette adresse email est déjà utilisée.");

        client.Utilisateur.Nom = nom.Trim(); client.Utilisateur.Prenom = prenom.Trim();
        client.Utilisateur.Email = normalizedEmail;
        client.Telephone = Clean(telephone); client.NumeroPieceIdentite = Clean(identityNumber);
        await db.SaveChangesAsync(token);
        logger.LogInformation("Fiche client {ClientId} modifiée par l’administration.", client.Id);
        return ClientOperationResult.Ok(client.Id);
    }

    public async Task<ClientOperationResult> SetActiveAsync(int clientId, bool active, CancellationToken token = default)
    {
        var client = await db.Clients.Include(item => item.Utilisateur)
            .SingleOrDefaultAsync(item => item.Id == clientId, token);
        if (client is null) return ClientOperationResult.Fail("Client introuvable.");
        client.Utilisateur.Actif = active;
        await db.SaveChangesAsync(token);
        logger.LogInformation("Compte client {ClientId} modifié : actif={Active}.", clientId, active);
        return ClientOperationResult.Ok(clientId);
    }

    public async Task<ClientOperationResult> DeleteAsync(int clientId, CancellationToken token = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var client = await db.Clients.Include(item => item.Utilisateur)
            .SingleOrDefaultAsync(item => item.Id == clientId, token);
        if (client is null) return ClientOperationResult.Fail("Client introuvable.");

        var userId = client.UtilisateurId;
        var hasHistory = await db.Reservations.AnyAsync(reservation => reservation.ClientId == clientId ||
            reservation.CreeParUtilisateurId == userId, token) ||
            await db.Paiements.AnyAsync(payment => payment.EnregistreParUtilisateurId == userId, token);
        if (hasHistory)
        {
            client.Utilisateur.Actif = false;
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
            logger.LogInformation("Compte client {ClientId} désactivé pour conserver son historique.", clientId);
            return ClientOperationResult.Ok(clientId,
                "Le client possède un historique : son compte a été désactivé pour le conserver.");
        }

        db.Clients.Remove(client);
        db.Utilisateurs.Remove(client.Utilisateur);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        logger.LogInformation("Fiche client {ClientId} et compte utilisateur {UserId} supprimés.", clientId, userId);
        return ClientOperationResult.Ok(clientId, "Client supprimé.");
    }

    public async Task<IReadOnlyList<ClientReservationSummary>> GetHistoryAsync(int clientId, CancellationToken token = default) =>
        await db.Reservations.AsNoTracking().Where(reservation => reservation.ClientId == clientId)
            .OrderByDescending(reservation => reservation.DateCreation)
            .Select(reservation => new ClientReservationSummary(reservation.Code, reservation.DateArrivee,
                reservation.DateDepart, reservation.PrixTotal, reservation.Statut))
            .ToListAsync(token);

    public async Task<PagedResult<ClientReservationSummary>> GetHistoryPageAsync(int clientId, int page = 1,
        int pageSize = 5, CancellationToken token = default, string sort = "created")
    {
        var query = db.Reservations.AsNoTracking().Where(reservation => reservation.ClientId == clientId);
        var total = await query.CountAsync(token);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var ordered = sort switch
        {
            "arrival" => query.OrderBy(reservation => reservation.DateArrivee).ThenBy(reservation => reservation.Id),
            "arrival_desc" => query.OrderByDescending(reservation => reservation.DateArrivee).ThenBy(reservation => reservation.Id),
            "departure" => query.OrderBy(reservation => reservation.DateDepart).ThenBy(reservation => reservation.Id),
            "departure_desc" => query.OrderByDescending(reservation => reservation.DateDepart).ThenBy(reservation => reservation.Id),
            "price" => query.OrderBy(reservation => reservation.PrixTotal).ThenBy(reservation => reservation.Id),
            "price_desc" => query.OrderByDescending(reservation => reservation.PrixTotal).ThenBy(reservation => reservation.Id),
            "status" => query.OrderBy(reservation => reservation.Statut).ThenBy(reservation => reservation.Id),
            "status_desc" => query.OrderByDescending(reservation => reservation.Statut).ThenBy(reservation => reservation.Id),
            "code_desc" => query.OrderByDescending(reservation => reservation.Code).ThenBy(reservation => reservation.Id),
            _ => query.OrderBy(reservation => reservation.Code).ThenBy(reservation => reservation.Id)
        };
        var items = await ordered
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(reservation => new ClientReservationSummary(reservation.Code, reservation.DateArrivee,
                reservation.DateDepart, reservation.PrixTotal, reservation.Statut))
            .ToListAsync(token);
        return new PagedResult<ClientReservationSummary>(items, total, page, pageSize);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed record ClientSummary(int Id, string Nom, string Prenom, string Email, string? Telephone,
    string? NumeroPieceIdentite, bool Actif, int NombreReservations);
public sealed record ClientProfileData(string Nom, string Prenom, string Email, string? Telephone);
public sealed record ClientReservationSummary(string Code, DateOnly Arrivee, DateOnly Depart,
    decimal Prix, StatutReservation Statut);
public sealed record ClientOperationResult(bool IsSuccessful, int? Id, string? Message)
{
    public static ClientOperationResult Ok(int id, string? message = null) => new(true, id, message);
    public static ClientOperationResult Fail(string message) => new(false, null, message);
}
