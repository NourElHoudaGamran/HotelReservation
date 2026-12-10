# Hotel.Tests

Suite automatisée .NET 10 / xUnit 2 pour les comportements métier de `Hotel.Data`.

## Organisation

- `Unit/` : tests isolés des fonctions déterministes sans accès à MySQL.
- `Integration/` : tests des services EF Core sur MySQL 8.4 et Pomelo, regroupés dans une collection sérialisée.
- `MATRICE-TESTS.md` : liens entre tests automatisés, BO/FO/RG de V6 et validations encore manuelles.

Les tests d'intégration construisent la connexion en remplaçant explicitement la base par `HotelReservationDB_Test`. Avant chaque création, opération métier mutante et nettoyage, ils ouvrent une connexion et vérifient `SELECT DATABASE()`. Tout autre résultat arrête le test avant l'écriture. Les fixtures ont des identifiants aléatoires; le nettoyage cible uniquement les identifiants de la fixture. Aucune suppression générale ni remise à zéro de la base n'est effectuée. Les tests MySQL ne sont pas lancés en parallèle.

Le test de deux paiements concurrents a révélé un deadlock MySQL qui remontait comme exception. `PaymentManagementService` convertit maintenant uniquement les erreurs MySQL 1205/1213 en échec métier explicite; l'entrée EF en attente est détachée et l'autre transaction ne peut jamais dépasser le solde. Ce comportement est vérifié par une intégration concurrente.

## Configuration et commandes

La chaîne est lue via le mécanisme existant (`HOTELRESERVATION_CONNECTION` ou `appsettings.Local.json`, ignoré par Git). Aucun identifiant n'est conservé dans le projet de test. La base `HotelReservationDB_Test` doit exister et avoir les migrations déjà appliquées; la suite ne crée ni base ni migration.

```powershell
dotnet restore HotelReservation.sln
dotnet test Hotel.Tests/Hotel.Tests.csproj
dotnet build HotelReservation.sln --no-restore
dotnet test HotelReservation.sln --no-build
```

Ne jamais remplacer le nom de la base par `HotelReservationDB`. Avant d'ajouter un test qui écrit, utiliser `MySqlTestDatabase.EnsureTargetAsync()` avant l'écriture, créer uniquement des données marquées et supprimer uniquement leurs identifiants.

## Dépendances de test

- `xunit` : attributs et assertions de test.
- `Microsoft.NET.Test.Sdk` : découverte/exécution par `dotnet test` et Visual Studio.
- `xunit.runner.visualstudio` : adaptateur VSTest pour Test Explorer.

Ces packages sont propres à `Hotel.Tests`; aucune dépendance ou version des applications n'est modifiée. La couverture n'est pas activée dans cette première suite afin d'éviter d'ajouter un collecteur non nécessaire; elle pourra être ajoutée quand un rapport de couverture exploitable sera requis.
