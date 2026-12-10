using System.Data;
using Hotel.Data.Data;
using Hotel.Data.Models;
using Hotel.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MySqlConnector;

namespace Hotel.Data.Services;

public sealed class PaymentManagementService(HotelDbContext db, ILogger<PaymentManagementService> logger)
{
    public async Task<IReadOnlyList<PaymentReservationSummary>> GetReservationsAsync(
        string? search = null, DateTime? from = null, DateTime? to = null,
        StatutReservation? status = null, CancellationToken token = default)
    {
        var query = db.Reservations.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToUpperInvariant();
            query = query.Where(item => item.Code.ToUpper().Contains(keyword) ||
                item.Client.Utilisateur.Nom.ToUpper().Contains(keyword) ||
                item.Client.Utilisateur.Prenom.ToUpper().Contains(keyword) ||
                item.Client.Utilisateur.Email.ToUpper().Contains(keyword));
        }
        if (from.HasValue || to.HasValue)
            query = query.Where(item => item.Paiements.Any(payment =>
                (!from.HasValue || payment.DatePaiement >= from.Value.Date) &&
                (!to.HasValue || payment.DatePaiement < to.Value.Date.AddDays(1))));
        if (status.HasValue) query = query.Where(item => item.Statut == status.Value);
        return await query.OrderByDescending(item => item.DateCreation)
            .Select(item => new PaymentReservationSummary(item.Id, item.Code,
                item.Client.Utilisateur.Nom + " " + item.Client.Utilisateur.Prenom,
                item.PrixTotal, item.Paiements.Sum(payment => (decimal?)payment.Montant) ?? 0m,
                item.Statut, item.Paiements.Count))
            .ToListAsync(token);
    }

    public async Task<PagedResult<PaymentReservationSummary>> GetReservationsPageAsync(
        string? search = null, DateTime? from = null, DateTime? to = null,
        StatutReservation? status = null, int page = 1, int pageSize = 10,
        CancellationToken token = default, string sort = "created")
    {
        var query = BuildReservationQuery(search, from, to, status);
        var total = await query.CountAsync(token);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var ordered = sort switch
        {
            "due" or "due_asc" => query.OrderBy(item => item.PrixTotal - (item.Paiements.Sum(payment => (decimal?)payment.Montant) ?? 0m)).ThenBy(item => item.Id),
            "due_desc" => query.OrderByDescending(item => item.PrixTotal - (item.Paiements.Sum(payment => (decimal?)payment.Montant) ?? 0m)).ThenByDescending(item => item.Id),
            "total_desc" => query.OrderByDescending(item => item.PrixTotal).ThenByDescending(item => item.Id),
            "total" or "total_asc" => query.OrderBy(item => item.PrixTotal).ThenBy(item => item.Id),
            "paid" => query.OrderBy(item => item.Paiements.Sum(payment => (decimal?)payment.Montant) ?? 0m).ThenBy(item => item.Id),
            "paid_desc" => query.OrderByDescending(item => item.Paiements.Sum(payment => (decimal?)payment.Montant) ?? 0m).ThenBy(item => item.Id),
            "code_desc" => query.OrderByDescending(item => item.Code).ThenBy(item => item.Id),
            "client" => query.OrderBy(item => item.Client.Utilisateur.Nom).ThenBy(item => item.Client.Utilisateur.Prenom).ThenBy(item => item.Id),
            "client_desc" => query.OrderByDescending(item => item.Client.Utilisateur.Nom).ThenByDescending(item => item.Client.Utilisateur.Prenom).ThenBy(item => item.Id),
            "status" => query.OrderBy(item => item.Statut).ThenBy(item => item.Id),
            "status_desc" => query.OrderByDescending(item => item.Statut).ThenBy(item => item.Id),
            "created_asc" => query.OrderBy(item => item.DateCreation).ThenBy(item => item.Id),
            "code" or "code_asc" => query.OrderBy(item => item.Code).ThenBy(item => item.Id),
            _ => query.OrderByDescending(item => item.DateCreation).ThenByDescending(item => item.Id)
        };
        var items = await ordered
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(item => new PaymentReservationSummary(item.Id, item.Code,
                item.Client.Utilisateur.Nom + " " + item.Client.Utilisateur.Prenom,
                item.PrixTotal, item.Paiements.Sum(payment => (decimal?)payment.Montant) ?? 0m,
                item.Statut, item.Paiements.Count))
            .ToListAsync(token);
        return new PagedResult<PaymentReservationSummary>(items, total, page, pageSize);
    }

    private IQueryable<Reservation> BuildReservationQuery(string? search, DateTime? from, DateTime? to,
        StatutReservation? status)
    {
        var query = db.Reservations.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToUpperInvariant();
            query = query.Where(item => item.Code.ToUpper().Contains(keyword) ||
                item.Client.Utilisateur.Nom.ToUpper().Contains(keyword) ||
                item.Client.Utilisateur.Prenom.ToUpper().Contains(keyword) ||
                item.Client.Utilisateur.Email.ToUpper().Contains(keyword));
        }
        if (from.HasValue || to.HasValue)
            query = query.Where(item => item.Paiements.Any(payment =>
                (!from.HasValue || payment.DatePaiement >= from.Value.Date) &&
                (!to.HasValue || payment.DatePaiement < to.Value.Date.AddDays(1))));
        if (status.HasValue) query = query.Where(item => item.Statut == status.Value);
        return query;
    }

    public async Task<IReadOnlyList<PaymentHistoryEntry>> GetHistoryAsync(int reservationId, CancellationToken token = default) =>
        await db.Paiements.AsNoTracking().Where(payment => payment.ReservationId == reservationId)
            .OrderByDescending(payment => payment.DatePaiement)
            .Select(payment => new PaymentHistoryEntry(payment.DatePaiement, payment.Montant,
                payment.ModePaiement, payment.EnregistrePar.Nom + " " + payment.EnregistrePar.Prenom))
            .ToListAsync(token);

    public async Task<PagedResult<PaymentHistoryEntry>> GetHistoryPageAsync(int reservationId, int page = 1,
        int pageSize = 5, CancellationToken token = default, string sort = "date")
    {
        var query = db.Paiements.AsNoTracking().Where(payment => payment.ReservationId == reservationId);
        var total = await query.CountAsync(token);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var ordered = sort switch
        {
            "date" => query.OrderBy(payment => payment.DatePaiement).ThenBy(payment => payment.Id),
            "date_desc" => query.OrderByDescending(payment => payment.DatePaiement).ThenBy(payment => payment.Id),
            "amount" => query.OrderBy(payment => payment.Montant).ThenBy(payment => payment.Id),
            "amount_desc" => query.OrderByDescending(payment => payment.Montant).ThenBy(payment => payment.Id),
            "method" => query.OrderBy(payment => payment.ModePaiement).ThenBy(payment => payment.Id),
            "method_desc" => query.OrderByDescending(payment => payment.ModePaiement).ThenBy(payment => payment.Id),
            _ => query.OrderByDescending(payment => payment.DatePaiement).ThenByDescending(payment => payment.Id)
        };
        var items = await ordered
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(payment => new PaymentHistoryEntry(payment.DatePaiement, payment.Montant,
                payment.ModePaiement, payment.EnregistrePar.Nom + " " + payment.EnregistrePar.Prenom))
            .ToListAsync(token);
        return new PagedResult<PaymentHistoryEntry>(items, total, page, pageSize);
    }

    public async Task<PaymentOperationResult> AddPaymentAsync(int reservationId, int adminUserId,
        decimal amount, ModePaiement method, CancellationToken token = default)
    {
        if (amount <= 0 || decimal.Round(amount, 2) != amount ||
            method is not (ModePaiement.Especes or ModePaiement.Carte or ModePaiement.Virement))
            return PaymentOperationResult.Fail("Montant ou mode de paiement invalide.");

        Paiement? pendingPayment = null;
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
            var admin = await db.Utilisateurs.SingleOrDefaultAsync(user => user.Id == adminUserId &&
                user.Actif && user.Role == RoleUtilisateur.Admin, token);
            if (admin is null) return PaymentOperationResult.Fail("Seul un administrateur actif peut enregistrer un paiement.");

            var reservation = await db.Reservations.Include(item => item.Paiements)
                .SingleOrDefaultAsync(item => item.Id == reservationId, token);
            if (reservation is null || reservation.Statut == StatutReservation.Annulee)
                return PaymentOperationResult.Fail("Réservation introuvable ou annulée.");
            var paid = reservation.Paiements.Sum(payment => payment.Montant);
            if (paid + amount > reservation.PrixTotal)
                return PaymentOperationResult.Fail($"Le paiement dépasse le reste à payer ({MoroccanMoney.Format(reservation.PrixTotal - paid)}).");

            pendingPayment = new Paiement
            {
                ReservationId = reservation.Id, Montant = amount, ModePaiement = method,
                EnregistreParUtilisateurId = admin.Id, DatePaiement = DateTime.UtcNow
            };
            db.Paiements.Add(pendingPayment);
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
            var newPaidTotal = paid + amount;
            var due = reservation.PrixTotal - newPaidTotal;
            logger.LogInformation(
                "Paiement enregistré pour la réservation {ReservationId} par l’administrateur {AdminUserId} : {Amount} via {Method}, reste dû {Due}.",
                reservation.Id, admin.Id, amount, method, due);
            return PaymentOperationResult.Success(reservation.Id, newPaidTotal, due);
        }
        catch (Exception exception) when (IsLockContention(exception))
        {
            if (pendingPayment is not null)
                db.Entry(pendingPayment).State = EntityState.Detached;
            logger.LogWarning(exception,
                "Conflit de concurrence lors de l’enregistrement d’un paiement pour la réservation {ReservationId}; aucune nouvelle tentative n’a été effectuée.",
                reservationId);
            return PaymentOperationResult.Fail("Un autre paiement a été enregistré simultanément. Vérifie le solde puis réessaie.");
        }
    }

    private static bool IsLockContention(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is MySqlException { Number: 1205 or 1213 })
                return true;
        }

        return false;
    }
}

public sealed record PaymentReservationSummary(int Id, string Code, string Client, decimal Total,
    decimal Paid, StatutReservation Status, int PaymentCount)
{
    public decimal Due => Total - Paid;
}
public sealed record PaymentHistoryEntry(DateTime Date, decimal Amount, ModePaiement Method, string RecordedBy);
public sealed record PaymentOperationResult(bool IsSuccessful, int? ReservationId, decimal? Paid,
    decimal? Due, string? Message)
{
    public static PaymentOperationResult Success(int id, decimal paid, decimal due) => new(true, id, paid, due, null);
    public static PaymentOperationResult Fail(string message) => new(false, null, null, null, message);
}
