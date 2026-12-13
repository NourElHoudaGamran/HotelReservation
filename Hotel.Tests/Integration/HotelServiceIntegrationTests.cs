using Hotel.Data.Models;
using Hotel.Data.Models.Enums;
using Hotel.Data.Services;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Hotel.Tests.Integration;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class HotelServiceIntegrationTests(MySqlTestDatabase database)
{
    [Fact]
    public async Task Authentication_EnforcesCredentialsRoleAndActiveStatus()
    {
        await using var fixture = await database.CreateCaseAsync();
        await using var db = database.CreateContext();
        var service = new AuthenticationService(db, NullLogger<AuthenticationService>.Instance);

        var admin = await service.AuthenticateAsync(" " + await EmailForAsync(fixture.AdminId) + " ",
            "Admin-Test-Password-927", RoleUtilisateur.Admin);
        var wrongPassword = await service.AuthenticateAsync(await EmailForAsync(fixture.AdminId),
            "incorrect-test-password", RoleUtilisateur.Admin);
        var wrongRole = await service.AuthenticateAsync(await EmailForAsync(fixture.AdminId),
            "Admin-Test-Password-927", RoleUtilisateur.Employe);

        Assert.True(admin.IsAuthenticated);
        Assert.Equal(RoleUtilisateur.Admin, admin.Role);
        Assert.False(wrongPassword.IsAuthenticated);
        Assert.False(wrongRole.IsAuthenticated);

        await database.EnsureTargetAsync();
        await db.Utilisateurs.Where(item => item.Id == fixture.AdminId).ExecuteUpdateAsync(
            setters => setters.SetProperty(item => item.Actif, false));
        await using var freshDb = database.CreateContext();
        var inactive = await new AuthenticationService(freshDb, NullLogger<AuthenticationService>.Instance)
            .AuthenticateAsync(await EmailForAsync(fixture.AdminId), "Admin-Test-Password-927", RoleUtilisateur.Admin);
        Assert.False(inactive.IsAuthenticated);
    }

    [Fact]
    public async Task OwnAdministratorPasswordChange_ValidatesAndReplacesOnlyItsOwnHash()
    {
        await using var fixture = await database.CreateCaseAsync();
        await using var db = database.CreateContext();
        var service = new AuthenticationService(db, NullLogger<AuthenticationService>.Instance);
        var session = await service.AuthenticateAsync(await EmailForAsync(fixture.AdminId),
            "Admin-Test-Password-927", RoleUtilisateur.Admin);
        var beforeHash = await db.Utilisateurs.Where(item => item.Id == fixture.AdminId)
            .Select(item => item.MotDePasseHash).SingleAsync();

        Assert.Equal(OwnPasswordChangeFailure.CurrentPasswordIncorrect,
            (await service.ChangeOwnAdministratorPasswordAsync(session, "wrong", "New-Test-Password-938",
                "New-Test-Password-938")).Failure);
        Assert.Equal(OwnPasswordChangeFailure.NewPasswordInvalid,
            (await service.ChangeOwnAdministratorPasswordAsync(session, "Admin-Test-Password-927", "short", "short")).Failure);
        Assert.Equal(OwnPasswordChangeFailure.NewPasswordInvalid,
            (await service.ChangeOwnAdministratorPasswordAsync(session, "Admin-Test-Password-927", "", "")).Failure);
        Assert.Equal(OwnPasswordChangeFailure.ConfirmationMismatch,
            (await service.ChangeOwnAdministratorPasswordAsync(session, "Admin-Test-Password-927", "New-Test-Password-938",
                "Other-Test-Password-938")).Failure);
        Assert.Equal(OwnPasswordChangeFailure.SamePassword,
            (await service.ChangeOwnAdministratorPasswordAsync(session, "Admin-Test-Password-927", "Admin-Test-Password-927",
                "Admin-Test-Password-927")).Failure);
        Assert.Equal(beforeHash, await db.Utilisateurs.Where(item => item.Id == fixture.AdminId)
            .Select(item => item.MotDePasseHash).SingleAsync());

        await database.EnsureTargetAsync();
        var changed = await service.ChangeOwnAdministratorPasswordAsync(session, "Admin-Test-Password-927",
            "New-Test-Password-938", "New-Test-Password-938");
        Assert.True(changed.IsSuccessful);
        Assert.Equal(fixture.AdminId, changed.UserId);
        var afterHash = await db.Utilisateurs.Where(item => item.Id == fixture.AdminId)
            .Select(item => item.MotDePasseHash).SingleAsync();
        Assert.NotEqual(beforeHash, afterHash);
        Assert.DoesNotContain("New-Test-Password-938", afterHash, StringComparison.Ordinal);

        var oldLogin = await service.AuthenticateAsync(await EmailForAsync(fixture.AdminId),
            "Admin-Test-Password-927", RoleUtilisateur.Admin);
        var newLogin = await service.AuthenticateAsync(await EmailForAsync(fixture.AdminId),
            "New-Test-Password-938", RoleUtilisateur.Admin);
        Assert.False(oldLogin.IsAuthenticated);
        Assert.True(newLogin.IsAuthenticated);
    }

    [Fact]
    public async Task AdministrativePasswordReset_StoresAHashAndAllowsNewCredential()
    {
        await using var fixture = await database.CreateCaseAsync();
        await using var db = database.CreateContext();
        var users = new UserManagementService(db, NullLogger<UserManagementService>.Instance);
        var auth = new AuthenticationService(db, NullLogger<AuthenticationService>.Instance);

        await database.EnsureTargetAsync();
        var reset = await users.ResetPasswordAsync(fixture.AdminId, "Reset-Test-Password-925");
        var hash = await db.Utilisateurs.Where(item => item.Id == fixture.AdminId)
            .Select(item => item.MotDePasseHash).SingleAsync();

        Assert.True(reset.IsSuccessful);
        Assert.DoesNotContain("Reset-Test-Password-925", hash, StringComparison.Ordinal);
        Assert.False((await auth.AuthenticateAsync(await EmailForAsync(fixture.AdminId),
            "Admin-Test-Password-927", RoleUtilisateur.Admin)).IsAuthenticated);
        Assert.True((await auth.AuthenticateAsync(await EmailForAsync(fixture.AdminId),
            "Reset-Test-Password-925", RoleUtilisateur.Admin)).IsAuthenticated);
        Assert.False((await users.ResetPasswordAsync(fixture.AdminId, "weak")).IsSuccessful);
        Assert.False((await users.ResetPasswordAsync(fixture.ClientUserId, "Reset-Client-Password-925")).IsSuccessful);
        Assert.False((await users.SetStaffActiveAsync(fixture.AdminId, false, fixture.AdminId)).IsSuccessful);
        Assert.False((await users.DeleteStaffAsync(fixture.AdminId, fixture.AdminId)).IsSuccessful);
    }

    [Fact]
    public async Task ClientRegistration_ActivatesCounterAccountWithoutCreatingDuplicateClient()
    {
        await using var fixture = await database.CreateCaseAsync();
        await using var db = database.CreateContext();
        var service = new AuthenticationService(db, NullLogger<AuthenticationService>.Instance);
        var email = await EmailForAsync(fixture.ClientUserId);
        var clientCountBefore = await db.Clients.CountAsync(item => item.UtilisateurId == fixture.ClientUserId);

        await database.EnsureTargetAsync();
        await db.Utilisateurs.Where(item => item.Id == fixture.ClientUserId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.MotDePasseHash, (string?)null));
        var activationRequest = new RegisterClientRequest(
            "Nom modifié", "Prénom modifié", email, "Activated-Test-Password-927", "0612345678");
        var deniedRemoteActivation = await service.RegisterClientAsync(activationRequest);
        var hashAfterDeniedAttempt = await db.Utilisateurs.AsNoTracking()
            .Where(item => item.Id == fixture.ClientUserId)
            .Select(item => item.MotDePasseHash)
            .SingleAsync();
        var activated = await service.RegisterClientAsync(activationRequest, allowExistingClientActivation: true);
        var duplicate = await service.RegisterClientAsync(new RegisterClientRequest(
            "Autre", "Compte", email, "Another-Test-Password-927", null));

        Assert.True(activated.IsSuccessful);
        Assert.False(deniedRemoteActivation.IsSuccessful);
        Assert.Null(hashAfterDeniedAttempt);
        Assert.Equal(fixture.ClientUserId, activated.UserId);
        Assert.False(duplicate.IsSuccessful);
        Assert.Equal(clientCountBefore, await db.Clients.CountAsync(item => item.UtilisateurId == fixture.ClientUserId));
        Assert.True((await service.AuthenticateAsync(email, "Activated-Test-Password-927", RoleUtilisateur.Client)).IsAuthenticated);
    }

    [Fact]
    public async Task CounterClientCreation_RejectsMissingEmail()
    {
        await using var fixture = await database.CreateCaseAsync();
        await using var db = database.CreateContext();
        var clients = new ClientManagementService(db, NullLogger<ClientManagementService>.Instance);

        var result = await clients.CreateCounterClientAsync("Nouveau", "Client", "", null, null);

        Assert.False(result.IsSuccessful);
        Assert.Null(result.Id);
    }

    [Fact]
    public async Task EmailUniqueness_IsSharedByClientAndStaffAccounts()
    {
        await using var fixture = await database.CreateCaseAsync();
        await using var db = database.CreateContext();
        var clients = new ClientManagementService(db, NullLogger<ClientManagementService>.Instance);
        var staff = new UserManagementService(db, NullLogger<UserManagementService>.Instance);
        var administratorEmail = await EmailForAsync(fixture.AdminId);

        var duplicateClient = await clients.CreateCounterClientAsync("Doublon", "Client", administratorEmail, null, null);
        var duplicateEmployee = await staff.CreateStaffAsync("Doublon", "Employé", administratorEmail,
            "Duplicate-Test-Password-927", RoleUtilisateur.Employe);

        Assert.False(duplicateClient.IsSuccessful);
        Assert.False(duplicateEmployee.IsSuccessful);
        Assert.Equal(1, await db.Utilisateurs.CountAsync(item => item.Email == administratorEmail));
        Assert.False((await staff.SetStaffActiveAsync(fixture.AdminId, false, fixture.AdminId)).IsSuccessful);
    }

    [Fact]
    public async Task Catalog_RejectsInvalidPriceDuplicateRoomNumberAndMainImageIsExclusive()
    {
        await using var fixture = await database.CreateCaseAsync();
        await using var db = database.CreateContext();
        var catalog = new CatalogManagementService(db, NullLogger<CatalogManagementService>.Instance);
        var type = await db.TypesChambre.SingleAsync(item => item.Id == fixture.TypeId);
        var room = await db.Chambres.SingleAsync(item => item.Id == fixture.RoomId);

        Assert.False((await catalog.SaveTypeAsync(type.Id, type.Nom, type.Description, type.Capacite, -1m)).IsSuccessful);
        Assert.False((await catalog.SaveRoomAsync(null, room.Numero, room.Etage, EtatChambre.EnService,
            fixture.TypeId)).IsSuccessful);
        Assert.False((await catalog.AddImageAsync(fixture.TypeId, "invalid.png", [1, 2, 3], mainImage: false)).IsSuccessful);
        await database.EnsureTargetAsync();
        Assert.False((await catalog.DeleteTypeAsync(fixture.TypeId)).IsSuccessful);
        Assert.True(await db.TypesChambre.AnyAsync(item => item.Id == fixture.TypeId));

        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00 };
        await database.EnsureTargetAsync();
        var first = await catalog.AddImageAsync(fixture.TypeId, "t07-a.png", png, mainImage: false);
        await database.EnsureTargetAsync();
        var second = await catalog.AddImageAsync(fixture.TypeId, "t07-b.png", png, mainImage: false);
        Assert.True(first.IsSuccessful);
        Assert.True(second.IsSuccessful);
        var images = await catalog.GetImagesAsync(fixture.TypeId);
        Assert.Equal(2, images.Count);
        await database.EnsureTargetAsync();
        Assert.True((await catalog.SetMainImageAsync(fixture.TypeId, images[0].Id)).IsSuccessful);
        await database.EnsureTargetAsync();
        Assert.True((await catalog.SetMainImageAsync(fixture.TypeId, images[1].Id)).IsSuccessful);
        var expectedMainId = images[1].Id;
        images = await catalog.GetImagesAsync(fixture.TypeId);
        Assert.Single(images, image => image.EstImagePrincipale);
        Assert.Equal(expectedMainId, images.Single(image => image.EstImagePrincipale).Id);
    }

    [Fact]
    public async Task CatalogPages_SearchSortAndPaginateTypesAndRoomsDeterministically()
    {
        await using var fixture = await database.CreateCaseAsync();
        await using var db = database.CreateContext();
        var catalog = new CatalogManagementService(db, NullLogger<CatalogManagementService>.Instance);
        var token = "T07CAT" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var types = new List<(int Id, string Name, decimal Price, int Capacity)>
        {
            (0, token + "-B", 200m, 4),
            (0, token + "-A", 100m, 2),
            (0, token + "-C", 100m, 3)
        };
        for (var i = 0; i < types.Count; i++)
        {
            await database.EnsureTargetAsync();
            var row = types[i];
            var created = await catalog.SaveTypeAsync(null, row.Name, "T07 catalogue", row.Capacity, row.Price);
            Assert.True(created.IsSuccessful);
            fixture.TrackRoomType(created.Id!.Value);
            types[i] = (created.Id.Value, row.Name, row.Price, row.Capacity);
        }

        foreach (var sort in new[] { (Key: "price", Desc: false), (Key: "price_desc", Desc: true), (Key: "name", Desc: false) })
        {
            var expected = sort.Key == "name"
                ? types.OrderBy(item => item.Name, StringComparer.Ordinal).ThenBy(item => item.Id).Select(item => item.Id).ToArray()
                : sort.Desc
                    ? types.OrderByDescending(item => item.Price).ThenBy(item => item.Id).Select(item => item.Id).ToArray()
                    : types.OrderBy(item => item.Price).ThenBy(item => item.Id).Select(item => item.Id).ToArray();
            var actual = new List<int>();
            for (var page = 1; page <= 2; page++)
            {
                var result = await catalog.GetTypesPageAsync(token, page, 2, sort: sort.Key);
                Assert.Equal(3, result.TotalCount);
                actual.AddRange(result.Items.Select(item => item.Id));
            }
            Assert.Equal(expected, actual);
            Assert.Equal(3, actual.Distinct().Count());
        }

        var roomToken = "R" + Guid.NewGuid().ToString("N")[..5].ToUpperInvariant();
        var rooms = new List<(string Number, int Floor, EtatChambre State, int Id)>
        {
            (roomToken + "1", 2, EtatChambre.EnService, 0),
            (roomToken + "2", 1, EtatChambre.EnMaintenance, 0),
            (roomToken + "3", 2, EtatChambre.EnService, 0)
        };
        for (var i = 0; i < rooms.Count; i++)
        {
            await database.EnsureTargetAsync();
            var row = rooms[i];
            var created = await catalog.SaveRoomAsync(null, row.Number, row.Floor, row.State, fixture.TypeId);
            Assert.True(created.IsSuccessful);
            fixture.TrackRoom(created.Id!.Value);
            rooms[i] = (row.Number, row.Floor, row.State, created.Id.Value);
        }

        foreach (var sort in new[] { (Key: "floor", Desc: false), (Key: "floor_desc", Desc: true) })
        {
            var expected = sort.Desc
                ? rooms.OrderByDescending(item => item.Floor).ThenBy(item => item.Number, StringComparer.Ordinal)
                    .ThenBy(item => item.Id).Select(item => item.Id).ToArray()
                : rooms.OrderBy(item => item.Floor).ThenBy(item => item.Number, StringComparer.Ordinal)
                    .ThenBy(item => item.Id).Select(item => item.Id).ToArray();
            var actual = new List<int>();
            for (var page = 1; page <= 2; page++)
            {
                var result = await catalog.GetRoomsPageAsync(term: roomToken, page: page, pageSize: 2, sort: sort.Key);
                Assert.Equal(3, result.TotalCount);
                actual.AddRange(result.Items.Select(item => item.Id));
            }
            Assert.Equal(expected, actual);
            Assert.Equal(3, actual.Distinct().Count());
        }

        var activeRooms = await catalog.GetRoomsPageAsync(term: roomToken, state: EtatChambre.EnService, pageSize: 5);
        Assert.Equal(2, activeRooms.TotalCount);
        Assert.All(activeRooms.Items, room => Assert.Equal(EtatChambre.EnService, room.Etat));
    }

    [Fact]
    public async Task ClientAndStaffPages_PreserveSearchFiltersAndExpectedOrder()
    {
        await using var fixture = await database.CreateCaseAsync();
        await using var db = database.CreateContext();
        var clients = new ClientManagementService(db, NullLogger<ClientManagementService>.Instance);
        var users = new UserManagementService(db, NullLogger<UserManagementService>.Instance);
        var token = "T07LIST" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var clientRows = new List<(int Id, string Name, bool Active)>
        {
            (0, token + "-Charlie", true),
            (0, token + "-Alpha", true),
            (0, token + "-Bravo", true)
        };

        for (var i = 0; i < clientRows.Count; i++)
        {
            await database.EnsureTargetAsync();
            var row = clientRows[i];
            var created = await clients.CreateCounterClientAsync(row.Name, "Client", $"{token}.{i}@TEST.INVALID",
                "0600000000", null);
            Assert.True(created.IsSuccessful);
            fixture.TrackClient(created.Id!.Value);
            var userId = await db.Clients.Where(client => client.Id == created.Id).Select(client => client.UtilisateurId).SingleAsync();
            fixture.TrackUser(userId);
            clientRows[i] = (created.Id.Value, row.Name, row.Active);
        }

        var expectedNames = clientRows.OrderBy(item => item.Name, StringComparer.Ordinal).Select(item => item.Id).ToArray();
        var actualNames = new List<int>();
        for (var page = 1; page <= 2; page++)
        {
            var result = await clients.SearchPageAsync(token, active: true, page: page, pageSize: 2, sort: "name");
            Assert.Equal(3, result.TotalCount);
            actualNames.AddRange(result.Items.Select(item => item.Id));
        }
        Assert.Equal(expectedNames, actualNames);

        await database.EnsureTargetAsync();
        Assert.True((await clients.SetActiveAsync(clientRows[0].Id, false)).IsSuccessful);
        var activeOnly = await clients.SearchPageAsync(token, active: true, pageSize: 5, sort: "email");
        Assert.Equal(2, activeOnly.TotalCount);
        Assert.DoesNotContain(activeOnly.Items, item => item.Id == clientRows[0].Id);

        var staffRows = new List<(int Id, string Email)>
        {
            (0, $"{token}.STAFF.C@TEST.INVALID"),
            (0, $"{token}.STAFF.A@TEST.INVALID"),
            (0, $"{token}.STAFF.B@TEST.INVALID")
        };
        for (var i = 0; i < staffRows.Count; i++)
        {
            await database.EnsureTargetAsync();
            var row = staffRows[i];
            var created = await users.CreateStaffAsync("Test " + i, "Employe", row.Email,
                "Staff-Test-Password-927", RoleUtilisateur.Employe);
            Assert.True(created.IsSuccessful);
            fixture.TrackUser(created.UserId!.Value);
            staffRows[i] = (created.UserId.Value, row.Email.ToUpperInvariant());
        }

        var expectedEmails = staffRows.OrderBy(item => item.Email, StringComparer.Ordinal).Select(item => item.Id).ToArray();
        var actualEmails = new List<int>();
        for (var page = 1; page <= 2; page++)
        {
            var result = await users.GetStaffPageAsync(search: token, role: RoleUtilisateur.Employe, active: true,
                page: page, pageSize: 2, sort: "email");
            Assert.Equal(3, result.TotalCount);
            actualEmails.AddRange(result.Items.Select(item => item.Id));
        }
        Assert.Equal(expectedEmails, actualEmails);
        Assert.Equal(3, actualEmails.Distinct().Count());
    }

    [Fact]
    public async Task Reservation_RejectsOverlapButAcceptsCheckoutDayArrivalAndEnforcesCapacity()
    {
        await using var fixture = await database.CreateCaseAsync();
        var start = DateOnly.FromDateTime(DateTime.Today.AddDays(60));
        await fixture.AddReservationAsync(start, start.AddDays(3));

        await using var db = database.CreateContext();
        var reservations = new ReservationManagementService(db, NullLogger<ReservationManagementService>.Instance);
        await database.EnsureTargetAsync();
        var overlap = await reservations.CreateForRoomAsync(fixture.ClientId, fixture.AdminId, fixture.RoomId,
            start.AddDays(1), start.AddDays(2), 1);
        await database.EnsureTargetAsync();
        var adjacent = await reservations.CreateForRoomAsync(fixture.ClientId, fixture.AdminId, fixture.RoomId,
            start.AddDays(3), start.AddDays(5), 2);
        await database.EnsureTargetAsync();
        var tooMany = await reservations.CreateForRoomAsync(fixture.ClientId, fixture.AdminId, fixture.RoomId,
            start.AddDays(6), start.AddDays(7), 3);

        Assert.False(overlap.IsSuccessful);
        Assert.True(adjacent.IsSuccessful);
        Assert.Equal(200m, adjacent.Total);
        Assert.False(tooMany.IsSuccessful);
    }

    [Fact]
    public async Task Reservation_RejectsInvalidDatesPastDatesAndUnauthorizedClientAccess()
    {
        await using var fixture = await database.CreateCaseAsync();
        var start = DateOnly.FromDateTime(DateTime.Today.AddDays(70));
        var ownReservation = await fixture.AddReservationAsync(start, start.AddDays(2));
        await using var db = database.CreateContext();
        var service = new ReservationManagementService(db, NullLogger<ReservationManagementService>.Instance);
        var stranger = new Utilisateur
        {
            Nom = "T07 Stranger " + Guid.NewGuid().ToString("N"),
            Prenom = "Client",
            Email = $"T07.STRANGER.{Guid.NewGuid():N}@TEST.INVALID".ToUpperInvariant(),
            MotDePasseHash = Hotel.Data.Services.PasswordHashing.Hash("Stranger-Test-Password-927"),
            Role = RoleUtilisateur.Client,
            Actif = true,
            Client = new Client()
        };
        await database.EnsureTargetAsync();
        db.Utilisateurs.Add(stranger);
        await db.SaveChangesAsync();
        try
        {
            await database.EnsureTargetAsync();
            var reversedDates = await service.CreateForRoomAsync(fixture.ClientId, fixture.AdminId, fixture.RoomId,
                start.AddDays(3), start, 1);
            await database.EnsureTargetAsync();
            var past = await service.CreateForRoomAsync(fixture.ClientId, fixture.AdminId, fixture.RoomId,
                DateOnly.FromDateTime(DateTime.Today.AddDays(-3)), DateOnly.FromDateTime(DateTime.Today.AddDays(-1)), 1);
            var ownHistory = await service.GetCustomerReservationsAsync(fixture.ClientUserId);
            var otherClientPdf = await service.GetCustomerReservationsAsync(stranger.Id);
            await database.EnsureTargetAsync();
            var unauthorizedCancel = await service.CancelClientReservationAsync(ownReservation.Id, stranger.Id,
                DateOnly.FromDateTime(DateTime.Today));

            Assert.False(reversedDates.IsSuccessful);
            Assert.False(past.IsSuccessful);
            Assert.False(unauthorizedCancel.IsSuccessful);
            Assert.DoesNotContain(otherClientPdf, item => item.Id == ownReservation.Id);
            Assert.Contains(ownHistory, item => item.Id == ownReservation.Id);
        }
        finally
        {
            await database.EnsureTargetAsync();
            await db.Clients.Where(item => item.UtilisateurId == stranger.Id).ExecuteDeleteAsync();
            await db.Utilisateurs.Where(item => item.Id == stranger.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task ReservationUpdates_RecalculatePriceAndEnforceStatusDateTransitions()
    {
        await using var fixture = await database.CreateCaseAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var future = await fixture.AddReservationAsync(today.AddDays(30), today.AddDays(33), total: 300m);
        var arrivalDay = await fixture.AddReservationAsync(today, today.AddDays(1), total: 100m);
        await using var db = database.CreateContext();
        var reservations = new ReservationManagementService(db, NullLogger<ReservationManagementService>.Instance);
        var payments = new PaymentManagementService(db, NullLogger<PaymentManagementService>.Instance);

        var prematureCheckIn = await reservations.SetStatusAsync(future.Id, fixture.AdminId, StatutReservation.EnCours);
        Assert.False(prematureCheckIn.IsSuccessful);
        await database.EnsureTargetAsync();
        Assert.True((await payments.AddPaymentAsync(future.Id, fixture.AdminId, 250m, ModePaiement.Carte)).IsSuccessful);

        await database.EnsureTargetAsync();
        var belowPaidTotal = await reservations.UpdateConfirmedAsync(future.Id, fixture.AdminId,
            today.AddDays(31), today.AddDays(32), 1);
        Assert.False(belowPaidTotal.IsSuccessful);
        await database.EnsureTargetAsync();
        var extended = await reservations.UpdateConfirmedAsync(future.Id, fixture.AdminId,
            today.AddDays(31), today.AddDays(36), 1);
        Assert.True(extended.IsSuccessful);
        Assert.Equal(500m, extended.Total);

        await database.EnsureTargetAsync();
        var checkIn = await reservations.SetStatusAsync(arrivalDay.Id, fixture.AdminId, StatutReservation.EnCours);
        var prematureCheckOut = await reservations.SetStatusAsync(arrivalDay.Id, fixture.AdminId, StatutReservation.Terminee);
        Assert.True(checkIn.IsSuccessful);
        Assert.False(prematureCheckOut.IsSuccessful);
    }

    [Fact]
    public async Task ReservationAndPaymentHistories_SortDatesAndRelatedCodesWithStablePaging()
    {
        await using var fixture = await database.CreateCaseAsync();
        await database.EnsureTargetAsync();
        var start = DateOnly.FromDateTime(DateTime.Today.AddDays(200));
        var rows = new[]
        {
            (Code: "T07HIST-C", Arrival: start.AddDays(20), Total: 200m),
            (Code: "T07HIST-A", Arrival: start, Total: 200m),
            (Code: "T07HIST-B", Arrival: start.AddDays(10), Total: 150m)
        };
        var inserted = new List<(int Id, string Code, DateOnly Arrival, decimal Total)>();
        await using (var seed = database.CreateContext())
        {
            foreach (var row in rows)
            {
                var reservation = new Reservation
                {
                    Code = row.Code + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
                    ClientId = fixture.ClientId,
                    ChambreId = fixture.RoomId,
                    DateArrivee = row.Arrival,
                    DateDepart = row.Arrival.AddDays(2),
                    NombrePersonnes = 1,
                    PrixTotal = row.Total,
                    Statut = StatutReservation.Confirmee,
                    CreeParUtilisateurId = fixture.AdminId
                };
                seed.Reservations.Add(reservation);
                await database.EnsureTargetAsync();
                await seed.SaveChangesAsync();
                inserted.Add((reservation.Id, reservation.Code, row.Arrival, row.Total));
            }
            var historyReservation = await seed.Reservations.SingleAsync(item => item.Id == inserted[0].Id);
            var paymentRows = new[]
            {
                (Date: DateTime.UtcNow.Date.AddDays(3), Amount: 40m, Mode: ModePaiement.Virement),
                (Date: DateTime.UtcNow.Date.AddDays(1), Amount: 20m, Mode: ModePaiement.Especes),
                (Date: DateTime.UtcNow.Date.AddDays(2), Amount: 40m, Mode: ModePaiement.Carte)
            };
            foreach (var payment in paymentRows)
            {
                await database.EnsureTargetAsync();
                seed.Paiements.Add(new Paiement
                {
                    ReservationId = historyReservation.Id,
                    Montant = payment.Amount,
                    ModePaiement = payment.Mode,
                    DatePaiement = payment.Date,
                    EnregistreParUtilisateurId = fixture.AdminId
                });
            }
            await database.EnsureTargetAsync();
            await seed.SaveChangesAsync();
        }

        await using var read = database.CreateContext();
        var reservationService = new ReservationManagementService(read, NullLogger<ReservationManagementService>.Instance);
        var clientService = new ClientManagementService(read, NullLogger<ClientManagementService>.Instance);
        var paymentService = new PaymentManagementService(read, NullLogger<PaymentManagementService>.Instance);
        var expectedArrival = inserted.OrderBy(item => item.Arrival).ThenBy(item => item.Id).Select(item => item.Id).ToArray();
        var actualArrival = new List<int>();
        for (var page = 1; page <= 2; page++)
            actualArrival.AddRange((await reservationService.GetAdminReservationsPageAsync(search: "T07HIST",
                page: page, pageSize: 2, sort: "arrival")).Items.Select(item => item.Id));
        Assert.Equal(expectedArrival, actualArrival);

        var customerHistory = new List<string>();
        for (var page = 1; page <= 2; page++)
            customerHistory.AddRange((await clientService.GetHistoryPageAsync(fixture.ClientId, page, 2,
                sort: "arrival")).Items.Select(item => item.Code));
        Assert.Equal(inserted.OrderBy(item => item.Arrival).ThenBy(item => item.Id).Select(item => item.Code), customerHistory);

        var paymentPages = new List<PaymentHistoryEntry>();
        for (var page = 1; page <= 2; page++)
            paymentPages.AddRange((await paymentService.GetHistoryPageAsync(inserted[0].Id, page, 2, sort: "date"))
                .Items);
        Assert.Equal(3, paymentPages.Count);
        Assert.Equal(new[] { 20m, 40m, 40m }, paymentPages.Select(item => item.Amount).OrderBy(amount => amount));
        Assert.Equal(3, paymentPages.Select(item => (item.Date, item.Amount, item.Method)).Distinct().Count());
    }

    [Fact]
    public async Task Dashboard_ReflectsFictionalReservationPaymentAndArrivalWithoutDependingOnExistingTotals()
    {
        await using var fixture = await database.CreateCaseAsync();
        await using var db = database.CreateContext();
        var dashboard = new AdminDashboardService(db);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var year = today.Year;
        var month = today.Month;
        var dayCount = DateTime.DaysInMonth(year, month);
        var before = await dashboard.GetSnapshotAsync(year, month, today);
        var activeRoomCount = await db.Chambres.CountAsync(room => room.Etat == EtatChambre.EnService);

        var reservation = await fixture.AddReservationAsync(today, today.AddDays(1), total: 100m);
        await database.EnsureTargetAsync();
        Assert.True((await new PaymentManagementService(db, NullLogger<PaymentManagementService>.Instance)
            .AddPaymentAsync(reservation.Id, fixture.AdminId, 50m, ModePaiement.Especes)).IsSuccessful);

        var after = await dashboard.GetSnapshotAsync(year, month, today);
        var monthlyRevenue = await dashboard.GetMonthlyRevenuesAsync(year);
        var arrival = Assert.Single(after.Arrivees, item => item.Code == reservation.Code);
        var unpaid = Assert.Single(after.Impayes, item => item.Code == reservation.Code);

        Assert.Equal(before.Revenus + 50m, after.Revenus);
        Assert.Equal(decimal.Round(100m / (activeRoomCount * dayCount), 8),
            decimal.Round(after.TauxOccupation - before.TauxOccupation, 8));
        Assert.Equal(50m, arrival.Paye);
        Assert.Equal(50m, unpaid.Reste);
        Assert.Equal(after.Revenus, monthlyRevenue.Single(item => item.Mois == month).Montant);
    }

    [Fact]
    public async Task ReservationPdf_IsGeneratedForOwnerAndDeniedToAnotherUser()
    {
        await using var fixture = await database.CreateCaseAsync();
        var reservation = await fixture.AddReservationAsync();
        await using var db = database.CreateContext();
        var documents = new ReservationDocumentService(db, NullLogger<ReservationDocumentService>.Instance);

        var ownerDocument = await documents.GenerateCustomerPdfAsync(reservation.Id, fixture.ClientUserId);
        var otherUserDocument = await documents.GenerateCustomerPdfAsync(reservation.Id, fixture.AdminId);
        var adminDocument = await documents.GeneratePdfAsync(reservation.Code);

        Assert.NotNull(ownerDocument);
        Assert.Equal(reservation.Code, ownerDocument.Code);
        Assert.True(ownerDocument.Content.Length > 1000);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(ownerDocument.Content, 0, 4));
        Assert.Contains("/Subtype /Image", System.Text.Encoding.Latin1.GetString(ownerDocument.Content),
            StringComparison.Ordinal);
        Assert.Null(otherUserDocument);
        Assert.NotNull(adminDocument);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(adminDocument, 0, 4));
    }

    [Fact]
    public async Task Reservation_PriceIsStoredAtCreationAndRoomMaintenanceBlocksBooking()
    {
        await using var fixture = await database.CreateCaseAsync();
        var start = DateOnly.FromDateTime(DateTime.Today.AddDays(80));
        await using var db = database.CreateContext();
        var catalog = new CatalogManagementService(db, NullLogger<CatalogManagementService>.Instance);
        var reservations = new ReservationManagementService(db, NullLogger<ReservationManagementService>.Instance);
        var type = await db.TypesChambre.SingleAsync(item => item.Id == fixture.TypeId);

        await database.EnsureTargetAsync();
        var created = await reservations.CreateForRoomAsync(fixture.ClientId, fixture.AdminId, fixture.RoomId,
            start, start.AddDays(3), 1);
        Assert.True(created.IsSuccessful);
        Assert.Equal(300m, created.Total);
        await database.EnsureTargetAsync();
        Assert.True((await catalog.SaveTypeAsync(type.Id, type.Nom, type.Description, type.Capacite, 500m)).IsSuccessful);
        Assert.Equal(300m, await db.Reservations.Where(item => item.Id == created.ReservationId)
            .Select(item => item.PrixTotal).SingleAsync());

        await database.EnsureTargetAsync();
        var maintenance = await catalog.SaveRoomAsync(fixture.RoomId, "T07-MAINT", 1,
            EtatChambre.EnMaintenance, fixture.TypeId);
        Assert.False(maintenance.IsSuccessful);
        var unavailable = await reservations.FindAvailableRoomsPageAsync(start, start.AddDays(1), 1);
        Assert.DoesNotContain(unavailable.Items, item => item.Id == fixture.RoomId);
    }

    [Fact]
    public async Task ClientCancellation_PreservesPaymentHistoryAndReleasesAvailability()
    {
        await using var fixture = await database.CreateCaseAsync();
        var start = DateOnly.FromDateTime(DateTime.Today.AddDays(100));
        var reservation = await fixture.AddReservationAsync(start, start.AddDays(2), total: 200m);
        await using var db = database.CreateContext();
        var payments = new PaymentManagementService(db, NullLogger<PaymentManagementService>.Instance);
        var reservations = new ReservationManagementService(db, NullLogger<ReservationManagementService>.Instance);

        await database.EnsureTargetAsync();
        Assert.True((await payments.AddPaymentAsync(reservation.Id, fixture.AdminId, 50m, ModePaiement.Especes)).IsSuccessful);
        await database.EnsureTargetAsync();
        var cancelled = await reservations.CancelClientReservationAsync(reservation.Id, fixture.ClientUserId,
            DateOnly.FromDateTime(DateTime.Today));
        Assert.True(cancelled.IsSuccessful);
        Assert.Equal(StatutReservation.Annulee, await db.Reservations.Where(item => item.Id == reservation.Id)
            .Select(item => item.Statut).SingleAsync());
        Assert.Equal(50m, (await payments.GetHistoryAsync(reservation.Id)).Single().Amount);
        var availability = await reservations.FindAvailableRoomsPageAsync(start, start.AddDays(2), 1);
        Assert.Contains(availability.Items, item => item.Id == fixture.RoomId);
    }

    [Fact]
    public async Task DeleteRoomWithHistory_DeactivatesInsteadOfRemovingTheRoom()
    {
        await using var fixture = await database.CreateCaseAsync();
        var pastStart = DateOnly.FromDateTime(DateTime.Today.AddDays(-10));
        var reservation = await fixture.AddReservationAsync(pastStart, pastStart.AddDays(2),
            status: StatutReservation.Terminee);
        await using var db = database.CreateContext();
        var catalog = new CatalogManagementService(db, NullLogger<CatalogManagementService>.Instance);

        await database.EnsureTargetAsync();
        var result = await catalog.DeleteRoomAsync(fixture.RoomId);
        var retained = await db.Chambres.SingleOrDefaultAsync(item => item.Id == fixture.RoomId);

        Assert.True(result.IsSuccessful);
        Assert.NotNull(retained);
        Assert.Equal(EtatChambre.EnMaintenance, retained.Etat);
        Assert.True(await db.Reservations.AnyAsync(item => item.Id == reservation.Id));
    }

    [Fact]
    public async Task DeleteClientWithReservationHistory_DeactivatesAndPreservesHistory()
    {
        await using var fixture = await database.CreateCaseAsync();
        var reservation = await fixture.AddReservationAsync();
        await using var db = database.CreateContext();
        var clients = new ClientManagementService(db, NullLogger<ClientManagementService>.Instance);

        await database.EnsureTargetAsync();
        var result = await clients.DeleteAsync(fixture.ClientId);
        var active = await db.Utilisateurs.Where(item => item.Id == fixture.ClientUserId)
            .Select(item => item.Actif).SingleAsync();

        Assert.True(result.IsSuccessful);
        Assert.False(active);
        Assert.True(await db.Reservations.AnyAsync(item => item.Id == reservation.Id));
    }

    [Fact]
    public async Task ClientCsvExport_EscapesFormulaLikeText()
    {
        await using var fixture = await database.CreateCaseAsync();
        await using var db = database.CreateContext();
        await database.EnsureTargetAsync();
        await db.Utilisateurs.Where(item => item.Id == fixture.ClientUserId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Nom, "=1+1"));
        var exporter = new ImportExportService(db);

        var bytes = await exporter.ExportClientsAsync(excel: false);
        var csv = System.Text.Encoding.UTF8.GetString(bytes);

        Assert.Contains("\"'=1+1\"", csv, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ClientCsvImport_ReportsAcceptedAndRejectedRowsAndExportsFormulaAsText()
    {
        await using var fixture = await database.CreateCaseAsync();
        await using var db = database.CreateContext();
        var importer = new ImportExportService(db);
        var token = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
        var formulaEmail = $"T07.IMPORT.{token}.A@TEST.INVALID";
        var commaEmail = $"T07.IMPORT.{token}.B@TEST.INVALID";
        var csv = "Nom,Prenom,Email,Telephone,NumeroPieceIdentite\r\n" +
                  $"=1+1,Test,{formulaEmail},0600000001,CIN-01\r\n" +
                  $"\"Nom, Test\",Client,{commaEmail},0600000002,CIN-02\r\n" +
                  $"Doublon,Client,{formulaEmail},,\r\n" +
                  "SansEmail,Client,,,\r\n";

        await database.EnsureTargetAsync();
        var report = await importer.ImportClientsCsvAsync(new StringReader(csv));
        Assert.Equal(2, report.AcceptedRows);
        Assert.Equal(2, report.RejectedRows.Count);

        var createdUsers = await db.Utilisateurs.Where(user => user.Email == formulaEmail || user.Email == commaEmail)
            .Select(user => new { user.Id, user.Email, user.MotDePasseHash, ClientId = user.Client!.Id })
            .ToListAsync();
        Assert.Equal(2, createdUsers.Count);
        Assert.All(createdUsers, user => Assert.Null(user.MotDePasseHash));
        foreach (var user in createdUsers)
        {
            fixture.TrackUser(user.Id);
            fixture.TrackClient(user.ClientId);
        }

        var csvBytes = await importer.ExportClientsAsync(excel: false);
        var exportedCsv = System.Text.Encoding.UTF8.GetString(csvBytes);
        Assert.Contains("\"'=1+1\"", exportedCsv, StringComparison.Ordinal);

        var xlsxBytes = await importer.ExportClientsAsync(excel: true);
        using var workbook = new XLWorkbook(new MemoryStream(xlsxBytes));
        var formulaRow = workbook.Worksheet(1).RowsUsed().Skip(1)
            .Single(row => row.Cell(3).GetString() == formulaEmail);
        Assert.Equal("=1+1", formulaRow.Cell(1).GetString());
        Assert.Equal(XLDataType.Text, formulaRow.Cell(1).DataType);
        Assert.True(string.IsNullOrEmpty(formulaRow.Cell(1).FormulaA1));
    }

    [Fact]
    public async Task Payments_ValidateAmountsTrackPartialAndFullBalanceAndRejectOverpayment()
    {
        await using var fixture = await database.CreateCaseAsync();
        var reservation = await fixture.AddReservationAsync(total: 240m);
        await using var db = database.CreateContext();
        var service = new PaymentManagementService(db, NullLogger<PaymentManagementService>.Instance);

        Assert.False((await service.AddPaymentAsync(reservation.Id, fixture.AdminId, 0m, ModePaiement.Especes)).IsSuccessful);
        await database.EnsureTargetAsync();
        var partial = await service.AddPaymentAsync(reservation.Id, fixture.AdminId, 80m, ModePaiement.Carte);
        var excessive = await service.AddPaymentAsync(reservation.Id, fixture.AdminId, 161m, ModePaiement.Virement);
        await database.EnsureTargetAsync();
        var final = await service.AddPaymentAsync(reservation.Id, fixture.AdminId, 160m, ModePaiement.Virement);
        var history = await service.GetHistoryAsync(reservation.Id);

        Assert.True(partial.IsSuccessful);
        Assert.Equal(80m, partial.Paid);
        Assert.Equal(160m, partial.Due);
        Assert.False(excessive.IsSuccessful);
        Assert.True(final.IsSuccessful);
        Assert.Equal(240m, final.Paid);
        Assert.Equal(0m, final.Due);
        Assert.Equal(new[] { 80m, 160m }, history.Select(item => item.Amount).OrderBy(amount => amount));
    }

    [Fact]
    public async Task ConcurrentPayments_CannotExceedTheRemainingBalance()
    {
        await using var fixture = await database.CreateCaseAsync();
        var reservation = await fixture.AddReservationAsync(total: 200m);
        await using var firstContext = database.CreateContext();
        await using var secondContext = database.CreateContext();
        var first = new PaymentManagementService(firstContext, NullLogger<PaymentManagementService>.Instance);
        var second = new PaymentManagementService(secondContext, NullLogger<PaymentManagementService>.Instance);
        await database.EnsureTargetAsync();

        var results = await Task.WhenAll(
            first.AddPaymentAsync(reservation.Id, fixture.AdminId, 150m, ModePaiement.Carte),
            second.AddPaymentAsync(reservation.Id, fixture.AdminId, 150m, ModePaiement.Virement));

        Assert.Single(results, result => result.IsSuccessful);
        Assert.Single(results, result => !result.IsSuccessful);
        await using var verify = database.CreateContext();
        Assert.Equal(150m, await verify.Paiements.Where(item => item.ReservationId == reservation.Id)
            .SumAsync(item => item.Montant));
    }

    [Fact]
    public async Task PaymentReservationLists_SortByTotalDueAndPaidAndPaginateWithoutDuplicates()
    {
        await using var fixture = await database.CreateCaseAsync();
        await database.EnsureTargetAsync();
        var testRows = new[]
        {
            (Total: 100m, Paid: 30m, Code: "T07SORT-A"),
            (Total: 200m, Paid: 200m, Code: "T07SORT-B"),
            (Total: 100m, Paid: 0m, Code: "T07SORT-C"),
            (Total: 150m, Paid: 50m, Code: "T07SORT-D")
        };
        var searchToken = "T07SORT" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var inserted = new List<(int Id, decimal Total, decimal Paid, string Code)>();
        await using (var seed = database.CreateContext())
        {
            var start = DateOnly.FromDateTime(DateTime.Today.AddDays(120));
            foreach (var row in testRows)
            {
                var reservation = new Reservation
                {
                    Code = searchToken + "-" + row.Code[^1] + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
                    ClientId = fixture.ClientId,
                    ChambreId = fixture.RoomId,
                    DateArrivee = start,
                    DateDepart = start.AddDays(1),
                    NombrePersonnes = 1,
                    PrixTotal = row.Total,
                    Statut = StatutReservation.Confirmee,
                    CreeParUtilisateurId = fixture.AdminId
                };
                seed.Reservations.Add(reservation);
                await seed.SaveChangesAsync();
                if (row.Paid > 0)
                    seed.Paiements.Add(new Paiement
                    {
                        ReservationId = reservation.Id,
                        Montant = row.Paid,
                        ModePaiement = ModePaiement.Especes,
                        EnregistreParUtilisateurId = fixture.AdminId,
                        DatePaiement = DateTime.UtcNow
                    });
                await seed.SaveChangesAsync();
                inserted.Add((reservation.Id, row.Total, row.Paid, reservation.Code));
            }
        }

        await using var read = database.CreateContext();
        var payments = new PaymentManagementService(read, NullLogger<PaymentManagementService>.Instance);
        foreach (var test in new[]
                 {
                     (Sort: "total", Key: (Func<(int Id, decimal Total, decimal Paid, string Code), decimal>)(x => x.Total), Desc: false, TieDesc: false),
                     (Sort: "total_desc", Key: (Func<(int Id, decimal Total, decimal Paid, string Code), decimal>)(x => x.Total), Desc: true, TieDesc: true),
                     (Sort: "due", Key: (Func<(int Id, decimal Total, decimal Paid, string Code), decimal>)(x => x.Total - x.Paid), Desc: false, TieDesc: false),
                     (Sort: "due_desc", Key: (Func<(int Id, decimal Total, decimal Paid, string Code), decimal>)(x => x.Total - x.Paid), Desc: true, TieDesc: true),
                     (Sort: "paid", Key: (Func<(int Id, decimal Total, decimal Paid, string Code), decimal>)(x => x.Paid), Desc: false, TieDesc: false),
                     (Sort: "paid_desc", Key: (Func<(int Id, decimal Total, decimal Paid, string Code), decimal>)(x => x.Paid), Desc: true, TieDesc: false)
                 })
        {
            var expected = test.Desc
                ? (test.TieDesc
                    ? inserted.OrderByDescending(test.Key).ThenByDescending(item => item.Id).Select(item => item.Id).ToArray()
                    : inserted.OrderByDescending(test.Key).ThenBy(item => item.Id).Select(item => item.Id).ToArray())
                : inserted.OrderBy(test.Key).ThenBy(item => item.Id).Select(item => item.Id).ToArray();
            var actual = new List<int>();
            for (var page = 1; page <= 2; page++)
            {
                var result = await payments.GetReservationsPageAsync(search: searchToken, page: page, pageSize: 2,
                    sort: test.Sort);
                Assert.Equal(4, result.TotalCount);
                actual.AddRange(result.Items.Select(item => item.Id));
            }
            Assert.True(expected.SequenceEqual(actual), $"Ordre exact inattendu pour {test.Sort}.");
            Assert.Equal(actual.Count, actual.Distinct().Count());
            Assert.Equal(expected, (await payments.GetReservationsPageAsync(search: searchToken, pageSize: 10,
                sort: test.Sort)).Items.Select(item => item.Id));
        }

        var filtered = await payments.GetReservationsPageAsync(search: searchToken, status: StatutReservation.Confirmee,
            page: 1, pageSize: 3, sort: "total");
        Assert.Equal(4, filtered.TotalCount);
        Assert.Equal(3, filtered.Items.Count);
    }

    [Fact]
    public async Task ReservationAvailability_ConcurrentAttemptsDoNotBookTheSameRoomTwice()
    {
        await using var fixture = await database.CreateCaseAsync();
        await using var firstContext = database.CreateContext();
        await using var secondContext = database.CreateContext();
        var first = new ReservationManagementService(firstContext, NullLogger<ReservationManagementService>.Instance);
        var second = new ReservationManagementService(secondContext, NullLogger<ReservationManagementService>.Instance);
        var start = DateOnly.FromDateTime(DateTime.Today.AddDays(150));
        await database.EnsureTargetAsync();

        var attempts = await Task.WhenAll(
            first.CreateForRoomAsync(fixture.ClientId, fixture.AdminId, fixture.RoomId, start, start.AddDays(2), 1),
            second.CreateForRoomAsync(fixture.ClientId, fixture.AdminId, fixture.RoomId, start, start.AddDays(2), 1));

        Assert.Single(attempts, item => item.IsSuccessful);
        await using var verify = database.CreateContext();
        Assert.Equal(1, await verify.Reservations.CountAsync(item => item.ChambreId == fixture.RoomId &&
            item.DateArrivee == start && item.DateDepart == start.AddDays(2) &&
            item.Statut == StatutReservation.Confirmee));
    }

    private async Task<string> EmailForAsync(int userId)
    {
        await using var db = database.CreateContext();
        return await db.Utilisateurs.Where(item => item.Id == userId).Select(item => item.Email).SingleAsync();
    }
}
