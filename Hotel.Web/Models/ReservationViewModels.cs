using System.ComponentModel.DataAnnotations;
using Hotel.Data.Services;

namespace Hotel.Web.Models;

public sealed class CatalogSearchViewModel
{
    [DataType(DataType.Date)] public DateOnly? Arrivee { get; set; }
    [DataType(DataType.Date)] public DateOnly? Depart { get; set; }
    [Range(1, 20)] public int Personnes { get; set; } = 1;
    public PagedResult<AvailableRoomType> Types { get; set; } = new([], 0, 1, 9);
    public int Page { get; set; } = 1;
    public string Sort { get; set; } = "price";
}

public sealed class MyReservationsViewModel
{
    public PagedResult<CustomerReservationSummary> Reservations { get; set; } = new([], 0, 1, 10);
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string Sort { get; set; } = "created";
    public int Page { get; set; } = 1;
}

public sealed class CreateReservationViewModel
{
    [Range(1, int.MaxValue)] public int TypeChambreId { get; set; }
    [Required, DataType(DataType.Date)] public DateOnly Arrivee { get; set; }
    [Required, DataType(DataType.Date)] public DateOnly Depart { get; set; }
    [Range(1, 20)] public int Personnes { get; set; } = 1;
    public ReservationQuote? Quote { get; set; }
}
