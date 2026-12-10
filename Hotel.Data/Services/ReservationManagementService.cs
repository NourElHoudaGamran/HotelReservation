using System.Data;
using Hotel.Data.Data;
using Hotel.Data.Models;
using Hotel.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Data.Services;

public sealed class ReservationManagementService(HotelDbContext db, ILogger<ReservationManagementService> logger)
{
    private const decimal MaxMoneyAmount = 99_999_999.99m;

    public async Task<IReadOnlyList<AdminReservationSummary>> GetAdminReservationsAsync(
        string? search = null, StatutReservation? status = null, DateOnly? arrivalFrom = null,
        DateOnly? arrivalTo = null, CancellationToken token = default)
    {
        var query = db.Reservations.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToUpperInvariant();
            query = query.Where(item => item.Code.ToUpper().Contains(keyword) ||
                item.Client.Utilisateur.Nom.ToUpper().Contains(keyword) ||
                item.Client.Utilisateur.Prenom.ToUpper().Contains(keyword));
        }
        if (status.HasValue) query = query.Where(item => item.Statut == status.Value);
        if (arrivalFrom.HasValue) query = query.Where(item => item.DateArrivee >= arrivalFrom.Value);
        if (arrivalTo.HasValue) query = query.Where(item => item.DateArrivee <= arrivalTo.Value);
        return await query.OrderByDescending(item => item.DateCreation)
            .Select(item => new AdminReservationSummary(item.Id, item.Code,
                item.Client.Utilisateur.Nom + " " + item.Client.Utilisateur.Prenom, item.Client.Utilisateur.Email,
                item.Chambre.TypeChambre.Nom, item.Chambre.Numero, item.DateArrivee, item.DateDepart,
                item.NombrePersonnes, item.PrixTotal, item.Statut))
            .ToListAsync(token);
    }

    public async Task<PagedResult<AdminReservationSummary>> GetAdminReservationsPageAsync(
        string? search = null, StatutReservation? status = null, DateOnly? arrivalFrom = null,
        DateOnly? arrivalTo = null, int page = 1, int pageSize = 10, CancellationToken token = default,
        string sort = "created")
    {
        var query = db.Reservations.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToUpperInvariant();
            query = query.Where(item => item.Code.ToUpper().Contains(keyword) ||
                item.Client.Utilisateur.Nom.ToUpper().Contains(keyword) ||
                item.Client.Utilisateur.Prenom.ToUpper().Contains(keyword));
        }
        if (status.HasValue) query = query.Where(item => item.Statut == status.Value);
        if (arrivalFrom.HasValue) query = query.Where(item => item.DateArrivee >= arrivalFrom.Value);
        if (arrivalTo.HasValue) query = query.Where(item => item.DateArrivee <= arrivalTo.Value);

        var total = await query.CountAsync(token);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var ordered = sort switch
        {
            "arrival" => query.OrderBy(item => item.DateArrivee).ThenBy(item => item.Id),
            "arrival_desc" => query.OrderByDescending(item => item.DateArrivee).ThenBy(item => item.Id),
            "departure" => query.OrderBy(item => item.DateDepart).ThenBy(item => item.Id),
            "departure_desc" => query.OrderByDescending(item => item.DateDepart).ThenBy(item => item.Id),
            "price_desc" => query.OrderByDescending(item => item.PrixTotal).ThenByDescending(item => item.Id),
            "price" or "price_asc" => query.OrderBy(item => item.PrixTotal).ThenBy(item => item.Id),
            "code" => query.OrderBy(item => item.Code).ThenBy(item => item.Id),
            "code_desc" => query.OrderByDescending(item => item.Code).ThenBy(item => item.Id),
            "client" => query.OrderBy(item => item.Client.Utilisateur.Nom).ThenBy(item => item.Client.Utilisateur.Prenom).ThenBy(item => item.Id),
            "client_desc" => query.OrderByDescending(item => item.Client.Utilisateur.Nom).ThenByDescending(item => item.Client.Utilisateur.Prenom).ThenBy(item => item.Id),
            "room" => query.OrderBy(item => item.Chambre.Numero).ThenBy(item => item.Id),
            "room_desc" => query.OrderByDescending(item => item.Chambre.Numero).ThenBy(item => item.Id),
            "status" => query.OrderBy(item => item.Statut).ThenBy(item => item.Id),
            "status_desc" => query.OrderByDescending(item => item.Statut).ThenBy(item => item.Id),
            "created_asc" => query.OrderBy(item => item.DateCreation).ThenBy(item => item.Id),
            _ => query.OrderByDescending(item => item.DateCreation).ThenByDescending(item => item.Id)
        };
        var items = await ordered
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(item => new AdminReservationSummary(item.Id, item.Code,
                item.Client.Utilisateur.Nom + " " + item.Client.Utilisateur.Prenom, item.Client.Utilisateur.Email,
                item.Chambre.TypeChambre.Nom, item.Chambre.Numero, item.DateArrivee, item.DateDepart,
                item.NombrePersonnes, item.PrixTotal, item.Statut))
            .ToListAsync(token);
        return new PagedResult<AdminReservationSummary>(items, total, page, pageSize);
    }

    public async Task<ReservationOperationResult> SetStatusAsync(int reservationId, int adminUserId,
        StatutReservation status, CancellationToken token = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var admin = await db.Utilisateurs.AnyAsync(user => user.Id == adminUserId && user.Actif && user.Role == RoleUtilisateur.Admin, token);
        if (!admin) return ReservationOperationResult.Fail("Action réservée à un administrateur actif.");
        var reservation = await db.Reservations.SingleOrDefaultAsync(item => item.Id == reservationId, token);
        if (reservation is null) return ReservationOperationResult.Fail("Réservation introuvable.");
        var allowed = (reservation.Statut, status) switch
        {
            (StatutReservation.Confirmee, StatutReservation.EnCours) => reservation.DateArrivee <= DateOnly.FromDateTime(DateTime.Today),
            (StatutReservation.EnCours, StatutReservation.Terminee) => reservation.DateDepart <= DateOnly.FromDateTime(DateTime.Today),
            (StatutReservation.Confirmee, StatutReservation.Annulee) => true,
            _ => false
        };
        if (!allowed) return ReservationOperationResult.Fail("Transition d’état invalide pour cette réservation ou ces dates.");
        var previousStatus = reservation.Statut;
        reservation.Statut = status;
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        logger.LogInformation("Statut de la réservation {ReservationId} modifié de {PreviousStatus} à {Status} par l’administrateur {AdminUserId}.",
            reservation.Id, previousStatus, status, adminUserId);
        return ReservationOperationResult.Success(reservation.Id, reservation.Code, null, reservation.PrixTotal);
    }

    public async Task<ReservationOperationResult> UpdateConfirmedAsync(int reservationId, int adminUserId,
        DateOnly arrival, DateOnly departure, int guests, CancellationToken token = default)
    {
        if (!ValidPeriod(arrival, departure) || arrival < DateOnly.FromDateTime(DateTime.Today) || guests <= 0)
            return ReservationOperationResult.Fail("Période ou nombre de personnes invalide.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var admin = await db.Utilisateurs.AnyAsync(user => user.Id == adminUserId && user.Actif && user.Role == RoleUtilisateur.Admin, token);
        if (!admin) return ReservationOperationResult.Fail("Action réservée à un administrateur actif.");

        var reservation = await db.Reservations.Include(item => item.Chambre).ThenInclude(room => room.TypeChambre)
            .Include(item => item.Paiements)
            .SingleOrDefaultAsync(item => item.Id == reservationId, token);
        if (reservation is null || reservation.Statut != StatutReservation.Confirmee)
            return ReservationOperationResult.Fail("Seule une réservation confirmée peut être modifiée.");
        if (guests > reservation.Chambre.TypeChambre.Capacite)
            return ReservationOperationResult.Fail("Le nombre de personnes dépasse la capacité de la chambre.");

        var conflict = await db.Reservations.AnyAsync(item => item.Id != reservationId &&
            item.ChambreId == reservation.ChambreId &&
            (item.Statut == StatutReservation.Confirmee || item.Statut == StatutReservation.EnCours) &&
            item.DateArrivee < departure && item.DateDepart > arrival, token);
        if (conflict) return ReservationOperationResult.Unavailable();

        var originalNights = reservation.DateDepart.DayNumber - reservation.DateArrivee.DayNumber;
        if (originalNights <= 0)
            return ReservationOperationResult.Fail("Impossible de recalculer le tarif de cette réservation.");
        var bookedNightlyRate = reservation.PrixTotal / originalNights;
        var newTotal = decimal.Round(bookedNightlyRate * (departure.DayNumber - arrival.DayNumber),
            2, MidpointRounding.AwayFromZero);
        if (newTotal > MaxMoneyAmount)
            return ReservationOperationResult.Fail("Le montant total dépasse la limite prise en charge par la base (99 999 999,99).");
        if (reservation.Paiements.Sum(payment => payment.Montant) > newTotal)
            return ReservationOperationResult.Fail("Le nouveau prix serait inférieur aux paiements déjà enregistrés.");

        var previousArrival = reservation.DateArrivee;
        var previousDeparture = reservation.DateDepart;
        reservation.DateArrivee = arrival;
        reservation.DateDepart = departure;
        reservation.NombrePersonnes = guests;
        reservation.PrixTotal = newTotal;
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        logger.LogInformation("Réservation {ReservationId} modifiée par l’administrateur {AdminUserId} : dates {PreviousArrival}-{PreviousDeparture} vers {Arrival}-{Departure}, total {Total}.",
            reservation.Id, adminUserId, previousArrival, previousDeparture, arrival, departure, newTotal);
        return ReservationOperationResult.Success(reservation.Id, reservation.Code, reservation.Chambre.Numero, newTotal);
    }

    public async Task<PagedResult<AvailableRoomType>> GetPublicTypesAsync(
        int page = 1, int pageSize = 9, string sort = "price", CancellationToken token = default)
    {
        var query = db.TypesChambre.AsNoTracking().Where(type => type.Chambres.Any(room => room.Etat == EtatChambre.EnService));
        return await PageRoomTypesAsync(query, page, pageSize, sort, token);
    }

    public async Task<PublicRoomTypeDetails?> GetPublicTypeDetailsAsync(int typeId, CancellationToken token = default)
    {
        var type = await db.TypesChambre.AsNoTracking()
            .Where(item => item.Id == typeId && item.Chambres.Any(room => room.Etat == EtatChambre.EnService))
            .Select(item => new { item.Id, item.Nom, item.Description, item.Capacite, item.TarifParNuit })
            .SingleOrDefaultAsync(token);
        if (type is null) return null;
        var images = await db.ImagesChambre.AsNoTracking().Where(image => image.TypeChambreId == typeId)
            .OrderByDescending(image => image.EstImagePrincipale).ThenBy(image => image.Id)
            .Select(image => new PublicRoomImage(image.Id, image.NomFichier, image.EstImagePrincipale, image.ContenuImage))
            .ToListAsync(token);
        return new PublicRoomTypeDetails(type.Id, type.Nom, type.Description, type.Capacite,
            type.TarifParNuit, images);
    }

    public Task<int?> FindClientIdAsync(int userId, CancellationToken token = default) =>
        db.Clients.AsNoTracking().Where(client => client.UtilisateurId == userId)
            .Select(client => (int?)client.Id).SingleOrDefaultAsync(token);

    public async Task<IReadOnlyList<CustomerReservationSummary>> GetCustomerReservationsAsync(
        int userId, CancellationToken token = default) =>
        await db.Reservations.AsNoTracking()
            .Where(item => item.Client.UtilisateurId == userId)
            .OrderByDescending(item => item.DateCreation)
            .Select(item => new CustomerReservationSummary(item.Id, item.Code, item.Chambre.TypeChambre.Nom,
                item.Chambre.Numero, item.DateArrivee, item.DateDepart, item.NombrePersonnes,
                item.PrixTotal, item.Statut, item.Paiements.Sum(payment => (decimal?)payment.Montant) ?? 0m))
            .ToListAsync(token);

    public async Task<IReadOnlyList<AvailableRoomType>> FindAvailableTypesAsync(
        DateOnly arrival, DateOnly departure, int guests, CancellationToken token = default)
    {
        if (!ValidPeriod(arrival, departure) || arrival < DateOnly.FromDateTime(DateTime.Today) || guests <= 0) return [];
        return await db.TypesChambre.AsNoTracking()
            .Where(type => type.Capacite >= guests && type.Chambres.Any(room =>
                room.Etat == EtatChambre.EnService && !room.Reservations.Any(reservation =>
                    (reservation.Statut == StatutReservation.Confirmee || reservation.Statut == StatutReservation.EnCours) &&
                    reservation.DateArrivee < departure && reservation.DateDepart > arrival)))
            .OrderBy(type => type.TarifParNuit)
            .Select(type => new AvailableRoomType(type.Id, type.Nom, type.Description, type.Capacite,
                type.TarifParNuit, type.Images.Where(image => image.EstImagePrincipale)
                    .Select(image => image.ContenuImage).FirstOrDefault(), type.Images.Where(image => image.EstImagePrincipale)
                    .Select(image => image.NomFichier).FirstOrDefault()))
            .ToListAsync(token);
    }

    public async Task<IReadOnlyList<AvailableRoomSummary>> FindAvailableRoomsAsync(
        DateOnly arrival, DateOnly departure, int guests, int? roomTypeId = null,
        CancellationToken token = default)
    {
        if (!ValidPeriod(arrival, departure) || arrival < DateOnly.FromDateTime(DateTime.Today) || guests <= 0) return [];
        return await db.Chambres.AsNoTracking()
            .Where(room => room.Etat == EtatChambre.EnService && room.TypeChambre.Capacite >= guests &&
                (!roomTypeId.HasValue || room.TypeChambreId == roomTypeId.Value) &&
                !room.Reservations.Any(reservation =>
                    (reservation.Statut == StatutReservation.Confirmee || reservation.Statut == StatutReservation.EnCours) &&
                    reservation.DateArrivee < departure && reservation.DateDepart > arrival))
            .OrderBy(room => room.TypeChambre.Nom).ThenBy(room => room.Numero)
            .Select(room => new AvailableRoomSummary(room.Id, room.Numero, room.Etage,
                room.TypeChambre.Nom, room.TypeChambre.Capacite, room.TypeChambre.TarifParNuit))
            .ToListAsync(token);
    }

    public async Task<PagedResult<AvailableRoomSummary>> FindAvailableRoomsPageAsync(
        DateOnly arrival, DateOnly departure, int guests, int? roomTypeId = null,
        int page = 1, int pageSize = 10, CancellationToken token = default, string sort = "type")
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        if (!ValidPeriod(arrival, departure) || arrival < DateOnly.FromDateTime(DateTime.Today) || guests <= 0)
            return new PagedResult<AvailableRoomSummary>([], 0, 1, pageSize);

        var query = db.Chambres.AsNoTracking()
            .Where(room => room.Etat == EtatChambre.EnService && room.TypeChambre.Capacite >= guests &&
                (!roomTypeId.HasValue || room.TypeChambreId == roomTypeId.Value) &&
                !room.Reservations.Any(reservation =>
                    (reservation.Statut == StatutReservation.Confirmee || reservation.Statut == StatutReservation.EnCours) &&
                    reservation.DateArrivee < departure && reservation.DateDepart > arrival));
        var total = await query.CountAsync(token);
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var ordered = sort switch
        {
            "price" or "price_asc" => query.OrderBy(room => room.TypeChambre.TarifParNuit).ThenBy(room => room.Numero).ThenBy(room => room.Id),
            "price_desc" => query.OrderByDescending(room => room.TypeChambre.TarifParNuit).ThenBy(room => room.Numero).ThenBy(room => room.Id),
            "floor" => query.OrderBy(room => room.Etage).ThenBy(room => room.Numero).ThenBy(room => room.Id),
            "floor_desc" => query.OrderByDescending(room => room.Etage).ThenBy(room => room.Numero).ThenBy(room => room.Id),
            "room" => query.OrderBy(room => room.Numero).ThenBy(room => room.Id),
            "room_desc" => query.OrderByDescending(room => room.Numero).ThenBy(room => room.Id),
            "capacity" => query.OrderBy(room => room.TypeChambre.Capacite).ThenBy(room => room.Numero).ThenBy(room => room.Id),
            "capacity_desc" => query.OrderByDescending(room => room.TypeChambre.Capacite).ThenBy(room => room.Numero).ThenBy(room => room.Id),
            "type_desc" => query.OrderByDescending(room => room.TypeChambre.Nom).ThenBy(room => room.Numero).ThenBy(room => room.Id),
            _ => query.OrderBy(room => room.TypeChambre.Nom).ThenBy(room => room.Numero).ThenBy(room => room.Id)
        };
        var items = await ordered
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(room => new AvailableRoomSummary(room.Id, room.Numero, room.Etage,
                room.TypeChambre.Nom, room.TypeChambre.Capacite, room.TypeChambre.TarifParNuit))
            .ToListAsync(token);
        return new PagedResult<AvailableRoomSummary>(items, total, page, pageSize);
    }

    public async Task<PagedResult<AvailableRoomType>> FindAvailableTypesPageAsync(
        DateOnly arrival, DateOnly departure, int guests, int page = 1, int pageSize = 9,
        string sort = "price", CancellationToken token = default)
    {
        if (!ValidPeriod(arrival, departure) || arrival < DateOnly.FromDateTime(DateTime.Today) || guests <= 0)
            return new PagedResult<AvailableRoomType>([], 0, 1, Math.Clamp(pageSize, 1, 50));
        var query = db.TypesChambre.AsNoTracking()
            .Where(type => type.Capacite >= guests && type.Chambres.Any(room =>
                room.Etat == EtatChambre.EnService && !room.Reservations.Any(reservation =>
                    (reservation.Statut == StatutReservation.Confirmee || reservation.Statut == StatutReservation.EnCours) &&
                    reservation.DateArrivee < departure && reservation.DateDepart > arrival)));
        return await PageRoomTypesAsync(query, page, pageSize, sort, token);
    }

    public async Task<ReservationQuote?> GetQuoteAsync(int roomTypeId, DateOnly arrival,
        DateOnly departure, int guests, CancellationToken token = default)
    {
        if (!ValidPeriod(arrival, departure) || arrival < DateOnly.FromDateTime(DateTime.Today) || guests <= 0)
            return null;
        var type = await db.TypesChambre.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Id == roomTypeId && item.Capacite >= guests, token);
        if (type is null) return null;
        var available = await db.Chambres.AsNoTracking().AnyAsync(room => room.TypeChambreId == roomTypeId &&
            room.Etat == EtatChambre.EnService && !room.Reservations.Any(reservation =>
                (reservation.Statut == StatutReservation.Confirmee || reservation.Statut == StatutReservation.EnCours) &&
                reservation.DateArrivee < departure && reservation.DateDepart > arrival), token);
        if (!available) return null;
        var nights = departure.DayNumber - arrival.DayNumber;
        var total = decimal.Round(type.TarifParNuit * nights, 2, MidpointRounding.AwayFromZero);
        if (total > MaxMoneyAmount) return null;
        return new ReservationQuote(type.Id, type.Nom, nights, type.TarifParNuit, total);
    }

    public async Task<PagedResult<CustomerReservationSummary>> GetCustomerReservationsPageAsync(
        int userId, int page, int pageSize, string? search, string? status, string sort,
        CancellationToken token = default)
    {
        var query = db.Reservations.AsNoTracking().Where(item => item.Client.UtilisateurId == userId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToUpperInvariant();
            query = query.Where(item => item.Code.ToUpper().Contains(keyword) || item.Chambre.TypeChambre.Nom.ToUpper().Contains(keyword));
        }
        if (Enum.TryParse<StatutReservation>(status, true, out var parsedStatus))
            query = query.Where(item => item.Statut == parsedStatus);
        var total = await query.CountAsync(token);
        query = sort == "arrival" ? query.OrderBy(item => item.DateArrivee).ThenBy(item => item.Id) :
            query.OrderByDescending(item => item.DateCreation).ThenByDescending(item => item.Id);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(item => new CustomerReservationSummary(item.Id, item.Code, item.Chambre.TypeChambre.Nom,
                item.Chambre.Numero, item.DateArrivee, item.DateDepart, item.NombrePersonnes,
                item.PrixTotal, item.Statut, item.Paiements.Sum(payment => (decimal?)payment.Montant) ?? 0m))
            .ToListAsync(token);
        return new PagedResult<CustomerReservationSummary>(items, total, page, pageSize);
    }

    private static async Task<PagedResult<AvailableRoomType>> PageRoomTypesAsync(
        IQueryable<TypeChambre> query, int page, int pageSize, string sort, CancellationToken token)
    {
        var total = await query.CountAsync(token);
        query = sort == "name" ? query.OrderBy(type => type.Nom).ThenBy(type => type.Id) :
            sort == "price_desc" ? query.OrderByDescending(type => type.TarifParNuit).ThenBy(type => type.Id) :
            query.OrderBy(type => type.TarifParNuit).ThenBy(type => type.Id);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(type => new AvailableRoomType(type.Id, type.Nom, type.Description, type.Capacite,
                type.TarifParNuit, type.Images.Where(image => image.EstImagePrincipale)
                    .Select(image => image.ContenuImage).FirstOrDefault(), type.Images.Where(image => image.EstImagePrincipale)
                    .Select(image => image.NomFichier).FirstOrDefault()))
            .ToListAsync(token);
        return new PagedResult<AvailableRoomType>(items, total, page, pageSize);
    }

    public async Task<ReservationOperationResult> CreateAsync(
        int clientId, int createdByUserId, int roomTypeId, DateOnly arrival, DateOnly departure,
        int guests, CancellationToken token = default)
        => await CreateInternalAsync(clientId, createdByUserId, roomTypeId, null, arrival, departure, guests, token);

    public async Task<ReservationOperationResult> CreateForRoomAsync(
        int clientId, int createdByUserId, int roomId, DateOnly arrival, DateOnly departure,
        int guests, CancellationToken token = default)
        => await CreateInternalAsync(clientId, createdByUserId, null, roomId, arrival, departure, guests, token);

    private async Task<ReservationOperationResult> CreateInternalAsync(
        int clientId, int createdByUserId, int? roomTypeId, int? roomId,
        DateOnly arrival, DateOnly departure, int guests, CancellationToken token)
    {
        if (!ValidPeriod(arrival, departure) || arrival < DateOnly.FromDateTime(DateTime.Today) || guests <= 0)
            return ReservationOperationResult.Fail("Période ou nombre de personnes invalide.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var client = await db.Clients.Include(item => item.Utilisateur)
            .SingleOrDefaultAsync(item => item.Id == clientId && item.Utilisateur.Actif, token);
        if (client is null) return ReservationOperationResult.Fail("Client introuvable ou désactivé.");

        var creator = await db.Utilisateurs.SingleOrDefaultAsync(user => user.Id == createdByUserId && user.Actif, token);
        if (creator is null || creator.Role is not (RoleUtilisateur.Admin or RoleUtilisateur.Client) ||
            (creator.Role == RoleUtilisateur.Client && creator.Id != client.UtilisateurId))
            return ReservationOperationResult.Fail("Utilisateur créateur non autorisé.");

        if (roomId.HasValue && creator.Role != RoleUtilisateur.Admin)
            return ReservationOperationResult.Fail("Seul un administrateur peut choisir une chambre précise.");

        if (roomTypeId.HasValue)
        {
            var type = await db.TypesChambre.SingleOrDefaultAsync(item => item.Id == roomTypeId.Value, token);
            if (type is null || guests > type.Capacite)
                return ReservationOperationResult.Fail("Type de chambre introuvable ou capacité insuffisante.");
        }

        var roomQuery = db.Chambres
            .Where(candidate => candidate.Etat == EtatChambre.EnService &&
                !candidate.Reservations.Any(reservation =>
                    (reservation.Statut == StatutReservation.Confirmee || reservation.Statut == StatutReservation.EnCours) &&
                    reservation.DateArrivee < departure && reservation.DateDepart > arrival));
        roomQuery = roomId.HasValue
            ? roomQuery.Where(candidate => candidate.Id == roomId.Value)
            : roomQuery.Where(candidate => candidate.TypeChambreId == roomTypeId);
        var room = await roomQuery.Include(candidate => candidate.TypeChambre)
            .OrderBy(candidate => candidate.Numero).FirstOrDefaultAsync(token);
        if (room is null) return ReservationOperationResult.Unavailable();
        if (guests > room.TypeChambre.Capacite)
            return ReservationOperationResult.Fail("Le nombre de personnes dépasse la capacité de la chambre.");

        var nights = departure.DayNumber - arrival.DayNumber;
        var total = decimal.Round(room.TypeChambre.TarifParNuit * nights, 2, MidpointRounding.AwayFromZero);
        if (total > MaxMoneyAmount)
            return ReservationOperationResult.Fail("Le montant total dépasse la limite prise en charge par la base (99 999 999,99).");
        var reservation = new Reservation
        {
            Code = $"RES-{DateTime.UtcNow:yyyy}-{Guid.NewGuid():N}"[..29].ToUpperInvariant(),
            ClientId = clientId,
            ChambreId = room.Id,
            DateArrivee = arrival,
            DateDepart = departure,
            NombrePersonnes = guests,
            PrixTotal = total,
            Statut = StatutReservation.Confirmee,
            CreeParUtilisateurId = creator.Id
        };
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        logger.LogInformation("Réservation {ReservationId} créée pour le client {ClientId}, chambre {RoomId}, par l’utilisateur {CreatorUserId}.",
            reservation.Id, clientId, room.Id, creator.Id);
        return ReservationOperationResult.Success(reservation.Id, reservation.Code, room.Numero, total);
    }

    public async Task<ReservationOperationResult> CancelClientReservationAsync(
        int reservationId, int clientUserId, DateOnly today, CancellationToken token = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var reservation = await db.Reservations.Include(item => item.Client)
            .ThenInclude(client => client.Utilisateur)
            .SingleOrDefaultAsync(item => item.Id == reservationId, token);
        if (reservation is null || reservation.Client.UtilisateurId != clientUserId)
            return ReservationOperationResult.Fail("Réservation introuvable.");
        if (reservation.Statut != StatutReservation.Confirmee || reservation.DateArrivee <= today)
            return ReservationOperationResult.Fail("Cette réservation ne peut plus être annulée en ligne.");
        reservation.Statut = StatutReservation.Annulee;
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        logger.LogInformation("Réservation {ReservationId} annulée par son client {ClientUserId}.", reservation.Id, clientUserId);
        return ReservationOperationResult.Success(reservation.Id, reservation.Code, null, reservation.PrixTotal);
    }

    private static bool ValidPeriod(DateOnly arrival, DateOnly departure) => departure > arrival;
}

public sealed record AvailableRoomType(int Id, string Nom, string? Description, int Capacite,
    decimal TarifParNuit, byte[]? ImagePrincipale, string? NomFichierImage);
public sealed record PublicRoomTypeDetails(int Id, string Nom, string? Description, int Capacite,
    decimal TarifParNuit, IReadOnlyList<PublicRoomImage> Images);
public sealed record PublicRoomImage(int Id, string NomFichier, bool EstImagePrincipale, byte[] ContenuImage);
public sealed record AvailableRoomSummary(int Id, string Numero, int Etage, string TypeChambre,
    int Capacite, decimal TarifParNuit)
{
    public string Libelle => $"{Numero} · {TypeChambre} · étage {Etage} · capacité {Capacite} · {MoroccanMoney.Format(TarifParNuit)}/nuit";
}
public sealed record ReservationQuote(int TypeId, string TypeNom, int Nuits, decimal TarifParNuit, decimal Total);
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int PageCount => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}
public sealed record CustomerReservationSummary(int Id, string Code, string TypeChambre, string NumeroChambre,
    DateOnly Arrivee, DateOnly Depart, int Personnes, decimal Prix, StatutReservation Statut, decimal MontantPaye);
public sealed record AdminReservationSummary(int Id, string Code, string Client, string Email, string TypeChambre,
    string NumeroChambre, DateOnly Arrivee, DateOnly Depart, int Personnes, decimal Prix, StatutReservation Statut);

public sealed record ReservationOperationResult(bool IsSuccessful, int? ReservationId, string? Code,
    string? RoomNumber, decimal? Total, string? Message)
{
    public static ReservationOperationResult Success(int id, string code, string? room, decimal total) =>
        new(true, id, code, room, total, null);
    public static ReservationOperationResult Unavailable() =>
        new(false, null, null, null, null, "Aucune chambre de ce type n’est disponible pour ces dates.");
    public static ReservationOperationResult Fail(string message) => new(false, null, null, null, null, message);
}
