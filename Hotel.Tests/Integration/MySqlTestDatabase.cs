using Hotel.Data.Configuration;
using Hotel.Data.Data;
using Hotel.Data.Models;
using Hotel.Data.Models.Enums;
using Hotel.Data.Services;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace Hotel.Tests.Integration;

[CollectionDefinition("MySQL integration (serialized)", DisableParallelization = true)]
public sealed class MySqlIntegrationCollection : ICollectionFixture<MySqlTestDatabase>
{
    public const string Name = "MySQL integration (serialized)";
}

public sealed class MySqlTestDatabase : IAsyncLifetime
{
    private readonly string _connectionString;

    public MySqlTestDatabase()
    {
        var builder = new MySqlConnectionStringBuilder(ConnectionStringResolver.Resolve())
        {
            Database = "HotelReservationDB_Test"
        };

        if (!string.Equals(builder.Database, "HotelReservationDB_Test", StringComparison.Ordinal))
            throw new InvalidOperationException("Les tests d'intégration refusent toute base autre que HotelReservationDB_Test.");

        _connectionString = builder.ConnectionString;
    }

    public async Task InitializeAsync() => await EnsureTargetAsync();

    public async Task DisposeAsync()
    {
        await EnsureTargetAsync();
        await using var db = CreateContext();
        var orphanedUsers = await db.Utilisateurs.AsNoTracking()
            .AnyAsync(user => user.Email.StartsWith("T07."));
        var orphanedTypes = await db.TypesChambre.AsNoTracking().AnyAsync(type => type.Nom.StartsWith("T07 Type "));
        if (orphanedUsers || orphanedTypes)
            throw new InvalidOperationException("Des fixtures T07 subsistent après le nettoyage des tests.");
    }

    public HotelDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<HotelDbContext>()
            .UseMySql(_connectionString, HotelDbContextConfigurator.MySqlVersion)
            .Options;
        return new HotelDbContext(options);
    }

    public async Task EnsureTargetAsync()
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("SELECT DATABASE()", connection);
        var activeDatabase = Convert.ToString(await command.ExecuteScalarAsync());
        if (!string.Equals(activeDatabase, "HotelReservationDB_Test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Écriture annulée : SELECT DATABASE() n'a pas confirmé HotelReservationDB_Test.");
    }

    public async Task<TestHotelCase> CreateCaseAsync()
    {
        await EnsureTargetAsync();
        var marker = Guid.NewGuid().ToString("N");
        var admin = new Utilisateur
        {
            Nom = "T07 Admin " + marker,
            Prenom = "Test",
            Email = $"T07.ADMIN.{marker}@TEST.INVALID".ToUpperInvariant(),
            MotDePasseHash = PasswordHashing.Hash("Admin-Test-Password-927"),
            Role = RoleUtilisateur.Admin,
            Actif = true
        };
        var clientUser = new Utilisateur
        {
            Nom = "T07 Client " + marker,
            Prenom = "Fictif",
            Email = $"T07.CLIENT.{marker}@TEST.INVALID".ToUpperInvariant(),
            MotDePasseHash = PasswordHashing.Hash("Client-Test-Password-927"),
            Role = RoleUtilisateur.Client,
            Actif = true,
            Client = new Client { Telephone = "0600000000" }
        };
        var type = new TypeChambre
        {
            Nom = "T07 Type " + marker,
            Description = "Fixture automatisée isolée",
            Capacite = 2,
            TarifParNuit = 100m
        };
        var room = new Chambre
        {
            Numero = "T" + marker[..8],
            Etage = 1,
            Etat = EtatChambre.EnService,
            TypeChambre = type
        };

        await using (var db = CreateContext())
        {
            db.Utilisateurs.AddRange(admin, clientUser);
            db.Chambres.Add(room);
            await db.SaveChangesAsync();
        }

        return new TestHotelCase(this, admin.Id, clientUser.Id, clientUser.Client!.Id, type.Id, room.Id);
    }

    internal async Task CleanupAsync(TestHotelCase testCase)
    {
        await EnsureTargetAsync();
        await using var db = CreateContext();
        var ownedUserIds = new[] { testCase.AdminId, testCase.ClientUserId }
            .Concat(testCase.AdditionalUserIds).Distinct().ToList();
        var ownedClientIds = new[] { testCase.ClientId }.Concat(testCase.AdditionalClientIds).Distinct().ToList();
        var ownedTypeIds = new[] { testCase.TypeId }.Concat(testCase.AdditionalTypeIds).Distinct().ToList();
        var reservationIds = await db.Reservations.AsNoTracking()
            .Where(item => ownedClientIds.Contains(item.ClientId) ||
                db.Chambres.Any(room => room.Id == item.ChambreId && ownedTypeIds.Contains(room.TypeChambreId)) ||
                ownedUserIds.Contains(item.CreeParUtilisateurId))
            .Select(item => item.Id).ToListAsync();

        if (reservationIds.Count > 0)
            await db.Paiements.Where(item => reservationIds.Contains(item.ReservationId)).ExecuteDeleteAsync();
        await db.Paiements.Where(item => ownedUserIds.Contains(item.EnregistreParUtilisateurId)).ExecuteDeleteAsync();
        if (reservationIds.Count > 0)
            await db.Reservations.Where(item => reservationIds.Contains(item.Id)).ExecuteDeleteAsync();
        await db.ImagesChambre.Where(item => ownedTypeIds.Contains(item.TypeChambreId)).ExecuteDeleteAsync();
        await db.Chambres.Where(item => ownedTypeIds.Contains(item.TypeChambreId) ||
            testCase.AdditionalRoomIds.Contains(item.Id)).ExecuteDeleteAsync();
        await db.TypesChambre.Where(item => ownedTypeIds.Contains(item.Id)).ExecuteDeleteAsync();
        await db.Clients.Where(item => ownedClientIds.Contains(item.Id)).ExecuteDeleteAsync();
        await db.Utilisateurs.Where(item => ownedUserIds.Contains(item.Id)).ExecuteDeleteAsync();
    }
}

public sealed class TestHotelCase(MySqlTestDatabase database, int adminId, int clientUserId, int clientId,
    int typeId, int roomId) : IAsyncDisposable
{
    private bool _disposed;

    public int AdminId { get; } = adminId;
    public int ClientUserId { get; } = clientUserId;
    public int ClientId { get; } = clientId;
    public int TypeId { get; } = typeId;
    public int RoomId { get; } = roomId;
    public List<int> AdditionalUserIds { get; } = [];
    public List<int> AdditionalClientIds { get; } = [];
    public List<int> AdditionalTypeIds { get; } = [];
    public List<int> AdditionalRoomIds { get; } = [];

    public void TrackUser(int id) => AdditionalUserIds.Add(id);
    public void TrackClient(int id) => AdditionalClientIds.Add(id);
    public void TrackRoomType(int id) => AdditionalTypeIds.Add(id);
    public void TrackRoom(int id) => AdditionalRoomIds.Add(id);

    public async Task<Reservation> AddReservationAsync(DateOnly? arrival = null, DateOnly? departure = null,
        int guests = 1, decimal total = 200m, StatutReservation status = StatutReservation.Confirmee,
        int? clientId = null, int? roomId = null)
    {
        await database.EnsureTargetAsync();
        var start = arrival ?? DateOnly.FromDateTime(DateTime.Today.AddDays(30));
        var reservation = new Reservation
        {
            Code = $"T07-{Guid.NewGuid():N}"[..29].ToUpperInvariant(),
            ClientId = clientId ?? ClientId,
            ChambreId = roomId ?? RoomId,
            DateArrivee = start,
            DateDepart = departure ?? start.AddDays(2),
            NombrePersonnes = guests,
            PrixTotal = total,
            Statut = status,
            CreeParUtilisateurId = AdminId
        };
        await using var db = database.CreateContext();
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync();
        return reservation;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        await database.CleanupAsync(this);
    }
}
