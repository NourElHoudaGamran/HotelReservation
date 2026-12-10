using Hotel.Data.Data;
using Hotel.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Hotel.Data.Services;

public sealed class AdminDashboardService(HotelDbContext db)
{
    public async Task<IReadOnlyList<MonthlyRevenue>> GetMonthlyRevenuesAsync(int year, CancellationToken token = default)
    {
        var totals = await db.Paiements.AsNoTracking().Where(payment => payment.DatePaiement.Year == year)
            .GroupBy(payment => payment.DatePaiement.Month)
            .Select(group => new { Month = group.Key, Amount = group.Sum(payment => payment.Montant) })
            .ToDictionaryAsync(item => item.Month, item => item.Amount, token);
        var maximum = totals.Values.DefaultIfEmpty(0m).Max();
        return Enumerable.Range(1, 12).Select(month =>
        {
            var amount = totals.GetValueOrDefault(month);
            var percentage = maximum == 0 ? 0 : (double)(amount * 100m / maximum);
            return new MonthlyRevenue(month, amount, percentage);
        }).ToList();
    }

    public async Task<AdminDashboardSnapshot> GetSnapshotAsync(int year, int month, DateOnly today,
        CancellationToken token = default)
    {
        var monthStart = new DateOnly(year, month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var roomCount = await db.Chambres.CountAsync(room => room.Etat == EtatChambre.EnService, token);
        var possibleNights = roomCount * (monthEnd.DayNumber - monthStart.DayNumber);

        var stays = await db.Reservations.AsNoTracking()
            .Where(item => item.Statut != StatutReservation.Annulee &&
                           item.Chambre.Etat == EtatChambre.EnService &&
                           item.DateArrivee < monthEnd && item.DateDepart > monthStart)
            .Select(item => new { item.ChambreId, item.DateArrivee, item.DateDepart })
            .ToListAsync(token);
        var bookedRoomNights = new HashSet<(int RoomId, int Night)>();
        foreach (var stay in stays)
        {
            var firstNight = stay.DateArrivee > monthStart ? stay.DateArrivee : monthStart;
            var lastNight = stay.DateDepart < monthEnd ? stay.DateDepart : monthEnd;
            for (var night = firstNight; night < lastNight; night = night.AddDays(1))
                bookedRoomNights.Add((stay.ChambreId, night.DayNumber));
        }

        var revenues = await db.Paiements.AsNoTracking()
            .Where(payment => payment.DatePaiement.Year == year && payment.DatePaiement.Month == month)
            .SumAsync(payment => (decimal?)payment.Montant, token) ?? 0m;
        var statuses = await db.Reservations.AsNoTracking().GroupBy(item => item.Statut)
            .Select(group => new StatusCount(group.Key, group.Count())).ToListAsync(token);
        var popularTypes = await db.Reservations.AsNoTracking()
            .GroupBy(item => item.Chambre.TypeChambre.Nom)
            .OrderByDescending(group => group.Count())
            .Take(5)
            .Select(group => new PopularRoomType(group.Key, group.Count()))
            .ToListAsync(token);

        var arrivals = await db.Reservations.AsNoTracking()
            .Where(item => item.Statut == StatutReservation.Confirmee && item.DateArrivee == today)
            .Select(item => new ReservationAlert(item.Code, item.Client.Utilisateur.Prenom + " " + item.Client.Utilisateur.Nom,
                item.Chambre.Numero, item.PrixTotal, item.Paiements.Sum(payment => (decimal?)payment.Montant) ?? 0m))
            .ToListAsync(token);
        var departures = await db.Reservations.AsNoTracking()
            .Where(item => item.Statut == StatutReservation.EnCours && item.DateDepart == today)
            .Select(item => new ReservationAlert(item.Code, item.Client.Utilisateur.Prenom + " " + item.Client.Utilisateur.Nom,
                item.Chambre.Numero, item.PrixTotal, item.Paiements.Sum(payment => (decimal?)payment.Montant) ?? 0m))
            .ToListAsync(token);
        var unpaid = await db.Reservations.AsNoTracking()
            .Where(item => item.Statut != StatutReservation.Annulee &&
                           item.PrixTotal > (item.Paiements.Sum(payment => (decimal?)payment.Montant) ?? 0m))
            .OrderByDescending(item => item.DateArrivee)
            .Select(item => new ReservationAlert(item.Code, item.Client.Utilisateur.Prenom + " " + item.Client.Utilisateur.Nom,
                item.Chambre.Numero, item.PrixTotal, item.Paiements.Sum(payment => (decimal?)payment.Montant) ?? 0m))
            .Take(30).ToListAsync(token);

        var occupancy = possibleNights == 0 ? 0 : bookedRoomNights.Count * 100m / possibleNights;
        return new AdminDashboardSnapshot(year, month, occupancy, revenues, statuses, popularTypes,
            arrivals, departures, unpaid);
    }
}

public sealed record StatusCount(StatutReservation Statut, int Nombre);
public sealed record MonthlyRevenue(int Mois, decimal Montant, double PourcentageMaximum)
{
    public string MoisNom => CultureInfo.GetCultureInfo("fr-MA").DateTimeFormat.GetMonthName(Mois);
}
public sealed record PopularRoomType(string Type, int Reservations);
public sealed record ReservationAlert(string Code, string Client, string Chambre, decimal Total, decimal Paye)
{
    public decimal Reste => Total - Paye;
}
public sealed record AdminDashboardSnapshot(int Annee, int Mois, decimal TauxOccupation,
    decimal Revenus, IReadOnlyList<StatusCount> Statuts, IReadOnlyList<PopularRoomType> TypesDemandes,
    IReadOnlyList<ReservationAlert> Arrivees, IReadOnlyList<ReservationAlert> Departs,
    IReadOnlyList<ReservationAlert> Impayes);
