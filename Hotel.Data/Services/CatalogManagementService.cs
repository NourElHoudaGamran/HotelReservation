using Hotel.Data.Data;
using Hotel.Data.Models;
using Hotel.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Data.Services;

public sealed class CatalogManagementService(HotelDbContext db, ILogger<CatalogManagementService> logger)
{
    private const decimal MaxMoneyAmount = 99_999_999.99m;

    public async Task<IReadOnlyList<RoomImageSummary>> GetImagesAsync(int roomTypeId, CancellationToken token = default) =>
        await db.ImagesChambre.AsNoTracking().Where(image => image.TypeChambreId == roomTypeId)
            .OrderByDescending(image => image.EstImagePrincipale).ThenBy(image => image.Id)
            .Select(image => new RoomImageSummary(image.Id, image.NomFichier, image.EstImagePrincipale))
            .ToListAsync(token);

    public async Task<CatalogOperationResult> SetMainImageAsync(int typeId, int imageId, CancellationToken token = default)
    {
        var images = await db.ImagesChambre.Where(image => image.TypeChambreId == typeId).ToListAsync(token);
        if (images.All(image => image.Id != imageId)) return CatalogOperationResult.Fail("Image introuvable pour ce type.");
        foreach (var image in images) image.EstImagePrincipale = image.Id == imageId;
        await db.SaveChangesAsync(token);
        logger.LogInformation("Image {ImageId} définie comme image principale du type de chambre {RoomTypeId}.", imageId, typeId);
        return CatalogOperationResult.Ok(typeId);
    }

    public async Task<IReadOnlyList<RoomTypeSummary>> GetTypesAsync(string? search = null, CancellationToken token = default)
    {
        var query = db.TypesChambre.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToUpperInvariant();
            query = query.Where(type => type.Nom.ToUpper().Contains(keyword) ||
                (type.Description != null && type.Description.ToUpper().Contains(keyword)));
        }
        return await query.OrderBy(type => type.Nom)
            .Select(type => new RoomTypeSummary(type.Id, type.Nom, type.Description, type.Capacite,
                type.TarifParNuit, type.Chambres.Count, type.Images.Count))
            .ToListAsync(token);
    }

    public async Task<PagedResult<RoomTypeSummary>> GetTypesPageAsync(string? search = null,
        int page = 1, int pageSize = 10, CancellationToken token = default, string sort = "name")
    {
        var query = BuildTypesQuery(search);
        var total = await query.CountAsync(token);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var ordered = sort switch
        {
            "price" or "price_asc" => query.OrderBy(type => type.TarifParNuit).ThenBy(type => type.Id),
            "price_desc" => query.OrderByDescending(type => type.TarifParNuit).ThenBy(type => type.Id),
            "capacity" => query.OrderBy(type => type.Capacite).ThenBy(type => type.Id),
            "capacity_desc" => query.OrderByDescending(type => type.Capacite).ThenBy(type => type.Nom).ThenBy(type => type.Id),
            "rooms" => query.OrderBy(type => type.Chambres.Count).ThenBy(type => type.Id),
            "rooms_desc" => query.OrderByDescending(type => type.Chambres.Count).ThenBy(type => type.Id),
            "images" => query.OrderBy(type => type.Images.Count).ThenBy(type => type.Id),
            "images_desc" => query.OrderByDescending(type => type.Images.Count).ThenBy(type => type.Id),
            "name_desc" => query.OrderByDescending(type => type.Nom).ThenBy(type => type.Id),
            _ => query.OrderBy(type => type.Nom).ThenBy(type => type.Id)
        };
        var items = await ordered
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(type => new RoomTypeSummary(type.Id, type.Nom, type.Description, type.Capacite,
                type.TarifParNuit, type.Chambres.Count, type.Images.Count))
            .ToListAsync(token);
        return new PagedResult<RoomTypeSummary>(items, total, page, pageSize);
    }

    private IQueryable<TypeChambre> BuildTypesQuery(string? search)
    {
        var query = db.TypesChambre.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToUpperInvariant();
            query = query.Where(type => type.Nom.ToUpper().Contains(keyword) ||
                (type.Description != null && type.Description.ToUpper().Contains(keyword)));
        }
        return query;
    }

    public async Task<CatalogOperationResult> SaveTypeAsync(int? id, string nom, string? description,
        int capacity, decimal price, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(nom) || nom.Trim().Length > 100 || (description?.Length ?? 0) > 2000 ||
            capacity <= 0 || price < 0 || price > MaxMoneyAmount || decimal.Round(price, 2) != price)
            return CatalogOperationResult.Fail("Nom, capacité ou tarif invalide. Le tarif doit être positif, comporter au plus deux décimales et ne pas dépasser 99 999 999,99.");
        var isNew = id is null;
        var type = id is null ? new TypeChambre() :
            await db.TypesChambre.SingleOrDefaultAsync(item => item.Id == id, token) ?? new TypeChambre();
        if (id is not null && type.Id == 0) return CatalogOperationResult.Fail("Type introuvable.");
        type.Nom = nom.Trim(); type.Description = Clean(description);
        type.Capacite = capacity; type.TarifParNuit = price;
        if (id is null) db.TypesChambre.Add(type);
        await db.SaveChangesAsync(token);
        logger.LogInformation("Type de chambre {RoomTypeId} {Operation}. Tarif par nuit : {Price}.",
            type.Id, isNew ? "créé" : "modifié", price);
        return CatalogOperationResult.Ok(type.Id);
    }

    public async Task<CatalogOperationResult> DeleteTypeAsync(int typeId, CancellationToken token = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, token);
        var type = await db.TypesChambre.SingleOrDefaultAsync(item => item.Id == typeId, token);
        if (type is null) return CatalogOperationResult.Fail("Type de chambre introuvable.");
        if (await db.Chambres.AnyAsync(room => room.TypeChambreId == typeId, token))
            return CatalogOperationResult.Fail(
                "Ce type ne peut pas être supprimé tant qu’il possède des chambres. Supprime ou réaffecte d’abord ses chambres.");

        db.TypesChambre.Remove(type);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        logger.LogInformation("Type de chambre {RoomTypeId} supprimé.", typeId);
        return CatalogOperationResult.Ok(typeId, "Type et images associés supprimés.");
    }

    public async Task<CatalogOperationResult> AddImageAsync(int typeId, string fileName, byte[] content,
        bool mainImage, CancellationToken token = default)
    {
        if (content is null || content.Length == 0 || content.Length > 5 * 1024 * 1024 ||
            !IsSupportedImage(fileName, content))
            return CatalogOperationResult.Fail("Sélectionne une image PNG, JPEG, WebP ou BMP valide de 5 Mo maximum.");
        var type = await db.TypesChambre.Include(item => item.Images)
            .SingleOrDefaultAsync(item => item.Id == typeId, token);
        if (type is null) return CatalogOperationResult.Fail("Type de chambre introuvable.");
        if (mainImage)
            foreach (var image in type.Images) image.EstImagePrincipale = false;
        var newImage = new ImageChambre
        {
            NomFichier = Path.GetFileName(fileName), ContenuImage = content,
            EstImagePrincipale = mainImage || type.Images.Count == 0
        };
        type.Images.Add(newImage);
        await db.SaveChangesAsync(token);
        logger.LogInformation("Image {ImageId} ajoutée au type de chambre {RoomTypeId} (principale={IsMain}).",
            newImage.Id, typeId, newImage.EstImagePrincipale);
        return CatalogOperationResult.Ok(typeId);
    }

    public async Task<IReadOnlyList<RoomSummary>> GetRoomsAsync(string? term = null, int? floor = null,
        EtatChambre? state = null, int? roomTypeId = null, CancellationToken token = default)
    {
        var query = db.Chambres.AsNoTracking().Include(room => room.TypeChambre).AsQueryable();
        if (!string.IsNullOrWhiteSpace(term))
        {
            var keyword = term.Trim().ToUpperInvariant();
            query = query.Where(room => room.Numero.ToUpper().Contains(keyword) ||
                                        room.TypeChambre.Nom.ToUpper().Contains(keyword));
        }
        if (floor.HasValue) query = query.Where(room => room.Etage == floor.Value);
        if (state.HasValue) query = query.Where(room => room.Etat == state.Value);
        if (roomTypeId.HasValue) query = query.Where(room => room.TypeChambreId == roomTypeId.Value);
        return await query.OrderBy(room => room.Numero)
            .Select(room => new RoomSummary(room.Id, room.Numero, room.Etage, room.Etat,
                room.TypeChambreId, room.TypeChambre.Nom))
            .ToListAsync(token);
    }

    public async Task<PagedResult<RoomSummary>> GetRoomsPageAsync(string? term = null, int? floor = null,
        EtatChambre? state = null, int? roomTypeId = null, int page = 1, int pageSize = 10,
        CancellationToken token = default, string sort = "number")
    {
        var query = BuildRoomsQuery(term, floor, state, roomTypeId);
        var total = await query.CountAsync(token);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var ordered = sort switch
        {
            "floor" => query.OrderBy(room => room.Etage).ThenBy(room => room.Numero).ThenBy(room => room.Id),
            "floor_desc" => query.OrderByDescending(room => room.Etage).ThenBy(room => room.Numero).ThenBy(room => room.Id),
            "type" => query.OrderBy(room => room.TypeChambre.Nom).ThenBy(room => room.Numero).ThenBy(room => room.Id),
            "type_desc" => query.OrderByDescending(room => room.TypeChambre.Nom).ThenBy(room => room.Numero).ThenBy(room => room.Id),
            "state" => query.OrderBy(room => room.Etat).ThenBy(room => room.Numero).ThenBy(room => room.Id),
            "state_desc" => query.OrderByDescending(room => room.Etat).ThenBy(room => room.Numero).ThenBy(room => room.Id),
            "number_desc" => query.OrderByDescending(room => room.Numero).ThenBy(room => room.Id),
            _ => query.OrderBy(room => room.Numero).ThenBy(room => room.Id)
        };
        var items = await ordered
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(room => new RoomSummary(room.Id, room.Numero, room.Etage, room.Etat,
                room.TypeChambreId, room.TypeChambre.Nom))
            .ToListAsync(token);
        return new PagedResult<RoomSummary>(items, total, page, pageSize);
    }

    private IQueryable<Chambre> BuildRoomsQuery(string? term, int? floor, EtatChambre? state, int? roomTypeId)
    {
        var query = db.Chambres.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(term))
        {
            var keyword = term.Trim().ToUpperInvariant();
            query = query.Where(room => room.Numero.ToUpper().Contains(keyword) ||
                                        room.TypeChambre.Nom.ToUpper().Contains(keyword));
        }
        if (floor.HasValue) query = query.Where(room => room.Etage == floor.Value);
        if (state.HasValue) query = query.Where(room => room.Etat == state.Value);
        if (roomTypeId.HasValue) query = query.Where(room => room.TypeChambreId == roomTypeId.Value);
        return query;
    }

    public async Task<CatalogOperationResult> SaveRoomAsync(int? id, string numero, int floor,
        EtatChambre state, int typeId, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(numero) || numero.Trim().Length > 10 ||
            state is not (EtatChambre.EnService or EtatChambre.EnMaintenance))
            return CatalogOperationResult.Fail("Numéro, état ou type invalide.");

        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, token);
        if (!await db.TypesChambre.AnyAsync(type => type.Id == typeId, token))
            return CatalogOperationResult.Fail("Numéro, état ou type invalide.");
        var isNew = id is null;
        var room = id is null ? new Chambre() :
            await db.Chambres.SingleOrDefaultAsync(item => item.Id == id, token) ?? new Chambre();
        if (id is not null && room.Id == 0) return CatalogOperationResult.Fail("Chambre introuvable.");

        if (room.Id != 0 && state == EtatChambre.EnMaintenance && room.Etat != EtatChambre.EnMaintenance)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var hasUpcomingStay = await db.Reservations.AnyAsync(reservation => reservation.ChambreId == room.Id &&
                (reservation.Statut == StatutReservation.Confirmee || reservation.Statut == StatutReservation.EnCours) &&
                reservation.DateDepart >= today, token);
            if (hasUpcomingStay)
                return CatalogOperationResult.Fail(
                    "Impossible de mettre cette chambre en maintenance : des réservations confirmées ou en cours sont encore prévues.");
        }

        var normalizedNumber = numero.Trim();
        if (await db.Chambres.AnyAsync(item => item.Id != room.Id && item.Numero == normalizedNumber, token))
            return CatalogOperationResult.Fail("Ce numéro de chambre existe déjà.");
        var previousState = room.Etat;
        room.Numero = normalizedNumber; room.Etage = floor; room.Etat = state; room.TypeChambreId = typeId;
        if (id is null) db.Chambres.Add(room);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        logger.LogInformation("Chambre {RoomId} {Operation} : état {PreviousState} vers {State}, type {RoomTypeId}.",
            room.Id, isNew ? "créée" : "modifiée", previousState, state, typeId);
        return CatalogOperationResult.Ok(room.Id);
    }

    public async Task<CatalogOperationResult> DeleteRoomAsync(int roomId, CancellationToken token = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, token);
        var room = await db.Chambres.SingleOrDefaultAsync(item => item.Id == roomId, token);
        if (room is null) return CatalogOperationResult.Fail("Chambre introuvable.");

        var hasHistory = await db.Reservations.AnyAsync(reservation => reservation.ChambreId == roomId, token);
        if (hasHistory)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var hasUpcomingStay = await db.Reservations.AnyAsync(reservation => reservation.ChambreId == roomId &&
                (reservation.Statut == StatutReservation.Confirmee || reservation.Statut == StatutReservation.EnCours) &&
                reservation.DateDepart >= today, token);
            if (hasUpcomingStay)
                return CatalogOperationResult.Fail(
                    "Cette chambre a des réservations confirmées ou en cours à venir. Modifie-les avant de la désactiver.");

            room.Etat = EtatChambre.EnMaintenance;
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
            logger.LogInformation("Chambre {RoomId} conservée en maintenance en raison de son historique.", roomId);
            return CatalogOperationResult.Ok(roomId,
                "La chambre a un historique : elle est conservée et placée en maintenance.");
        }

        db.Chambres.Remove(room);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        logger.LogInformation("Chambre {RoomId} supprimée.", roomId);
        return CatalogOperationResult.Ok(roomId, "Chambre supprimée.");
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsSupportedImage(string fileName, byte[] content)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return false;
        var signature = content.AsSpan();
        return Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".png" => signature.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".jpg" or ".jpeg" => signature.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }),
            ".bmp" => signature.StartsWith("BM"u8),
            ".webp" => signature.Length >= 12 && signature[..4].SequenceEqual("RIFF"u8) &&
                        signature[8..12].SequenceEqual("WEBP"u8),
            _ => false
        };
    }
}

public sealed record RoomTypeSummary(int Id, string Nom, string? Description, int Capacite,
    decimal TarifParNuit, int NombreChambres, int NombreImages);
public sealed record RoomSummary(int Id, string Numero, int Etage, EtatChambre Etat, int TypeId, string TypeNom);
public sealed record RoomImageSummary(int Id, string NomFichier, bool EstImagePrincipale);
public sealed record CatalogOperationResult(bool IsSuccessful, int? Id, string? Message)
{
    public static CatalogOperationResult Ok(int id, string? message = null) => new(true, id, message);
    public static CatalogOperationResult Fail(string message) => new(false, null, message);
}
