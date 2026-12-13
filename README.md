# 4AURAS — Système de réservation hôtelière

**4AURAS** est une application de gestion des réservations d'un hôtel — mini-projet .NET 2026-2027 (EMSI).
Date limite de remise : **13/12/2026**. Équipe : groupe de 4 étudiants.

La solution contient deux applications qui partagent la même base de données MySQL :

| Espace | Projet | Technologie | Public |
|---|---|---|---|
| Back-office (administration) | `Hotel.Admin` | WPF (MVVM) | Administrateur |
| Front-office (clients) | `Hotel.Web` | ASP.NET Core MVC | Clients |
| Données et logique commune | `Hotel.Data` | Class Library | Utilisée par les deux |

> **État de validation au 13 décembre 2026 :** le build Release réussit (4 projets, 0 erreur/avertissement) et les 35 tests passent sur `HotelReservationDB_Test`. Décompte strict V6 : 22 exigences validées sur 37, 15 partielles (détail dans `Hotel.Tests/MATRICE-TESTS.md`). Le build Debug de `Hotel.Web` reste bloqué par une DLL de sortie verrouillée; identifier et arrêter normalement le processus, sans le terminer de force. Le QR d’un PDF réel de test a été décodé localement et correspond au code de réservation. Aucun SMTP réel n’est configuré; aucun email réel n’a été testé. L’activation d’un compte comptoir est limitée aux requêtes locales, ce qui n’est pas une vérification email : démonstration académique locale uniquement, ne pas exposer sur Internet.

Au premier démarrage de `Hotel.Admin`, si aucun compte administrateur n’existe, l’application propose de créer le premier compte. Le mot de passe est haché avant son enregistrement. La base doit déjà avoir reçu les migrations.

### Limite de sécurité pour la démonstration

L’activation d’un compte client créé au comptoir repose dans V6 sur la connaissance de son adresse email, sans vérification de propriété. Pour éviter qu’un visiteur distant ne prenne ce compte, le site n’autorise cette activation que depuis une adresse IP de boucle locale. L’inscription d’un nouveau compte reste disponible. Utiliser des comptes fictifs et lancer le site en local; ne pas exposer cette version sur Internet avant d’ajouter une vérification d’adresse email.

## Structure de la solution

```
HotelReservation/
├── HotelReservation.sln
├── global.json                 SDK .NET épinglé (10.0.402)
├── .gitignore / .gitattributes
├── README.md
├── DIAGRAMMES.md               Classes et séquences de réservation et paiement
├── GUIDE-DEMONSTRATION.md      Parcours de démonstration
├── RAPPORT-TECHNIQUE.md        Architecture, sécurité et limites de validation
├── LIVRABLES-INDEX.md          Inventaire et état de préparation à la remise
├── T12-CHECKLIST-REGRESSION.md Contrôles finaux à exécuter avant clôture
├── GUIDE-FONCTIONNALITES-ET-OUTILS.md Navigation, fonctionnalités et comparaison avec V6
├── .config/dotnet-tools.json   Outil dotnet-ef 9.0.0 (dotnet tool restore)
├── scripts/create-database.sql Création de la base vide (facultatif)
├── Hotel.Data/                 Bibliothèque métier et accès MySQL (net10.0)
│   ├── Configuration/          Résolveurs et enregistrement DI
│   ├── Data/                    DbContext, factory et configurations EF Core
│   ├── Migrations/              Migration InitialCreate et snapshot
│   ├── Models/                  Entités et énumérations
│   ├── Logging/                 Journalisation locale
│   └── Services/                Authentification et services métier
├── Hotel.Admin/                Back-office WPF/MVVM (net10.0-windows)
│   ├── Behaviors/               Adaptateurs d’interaction WPF
│   ├── Converters/              Convertisseurs d’affichage
│   ├── ViewModels/              Modèles de présentation
│   ├── fenêtres et vues XAML    Écrans d’administration
│   └── appsettings.example.json
├── Hotel.Web/                  Front-office ASP.NET Core MVC (net10.0)
│   ├── Controllers/ Models/ Views/
│   ├── wwwroot/                 CSS et ressources statiques
│   ├── Program.cs
│   └── appsettings.example.json
└── Hotel.Tests/                Tests xUnit unitaires et MySQL d’intégration
    ├── Unit/
    ├── Integration/
    ├── MATRICE-TESTS.md         Traçabilité vers les exigences V6
    └── README.md
```

### Dépendances entre projets

```
Hotel.Admin ──► Hotel.Data ◄── Hotel.Web
```

`Hotel.Data` ne dépend ni de `Hotel.Admin` ni de `Hotel.Web`. `Hotel.Tests` référence `Hotel.Data` et ne constitue pas une application de production.

## Technologies

| Élément | Choix |
|---|---|
| IDE | Visual Studio 2026 |
| Langage / Framework | C# / .NET 10 |
| Base de données | MySQL 8.4 |
| Accès aux données | Entity Framework Core 9.x (Code First + Migrations) |
| Fournisseur MySQL | Pomelo.EntityFrameworkCore.MySql 9.x |
| Emails / PDF / QR Code | MailKit / QuestPDF / QRCoder |
| Excel / CSV | ClosedXML / CsvHelper |
| Graphique WPF | OxyPlot |
| Logs | Serilog (fichiers locaux avec masquage des secrets) |

### Principales dépendances de production

| Package | Version | Projet |
|---|---|---|
| Microsoft.EntityFrameworkCore | 9.0.0 | Hotel.Data |
| Microsoft.EntityFrameworkCore.Design | 9.0.0 | Hotel.Data, Hotel.Web |
| Pomelo.EntityFrameworkCore.MySql | 9.0.0 | Hotel.Data |
| MySqlConnector | 2.6.2 | Hotel.Data |
| MailKit | 5.0.0 | Hotel.Data |
| QRCoder | 1.6.0 | Hotel.Data |
| QuestPDF | 2026.9.2 | Hotel.Data |
| ClosedXML | 0.105.1 | Hotel.Data |
| CsvHelper | 33.1.0 | Hotel.Data |
| OxyPlot.Wpf | 2.2.0 | Hotel.Admin |
| Serilog.AspNetCore | 10.0.0 | Hotel.Web |
| Serilog.Extensions.Logging | 10.0.0 | Hotel.Data |
| Serilog.Sinks.File | 8.0.0 | Hotel.Data |

EF Core 9, Pomelo 9 et MySqlConnector 2.6.2 sont conservés. CsvHelper, OxyPlot et Serilog ont été ajoutés pour correspondre aux outils recommandés dans le cahier V6. Ne pas mélanger EF Core 9 et EF Core 10.

### Langue et devise

Les interfaces sont destinées à une plateforme marocaine : les libellés et formats régionaux utilisent le français du Maroc (`fr-MA`) et les montants sont affichés en dirhams marocains (MAD). Les exports conservent leurs formats adaptés à l’échange (par exemple, les nombres CSV utilisent la culture invariante).

Le projet `Hotel.Tests` possède ses propres dépendances xUnit et Microsoft.NET.Test.Sdk. Les applications ne référencent pas ces packages de test.

### Pourquoi `net10.0-windows` pour Hotel.Admin ?

WPF n'existe que sous Windows : le projet doit cibler `net10.0-windows`. C'est bien .NET 10, avec les API Windows en plus. Il peut référencer `Hotel.Data` (`net10.0`) sans problème.

## Ouvrir la solution dans Visual Studio 2026

1. Prérequis : Windows 11, Visual Studio 2026 (workloads *Développement .NET Desktop* et *ASP.NET et développement web*), .NET SDK 10.0.402, MySQL Server 8.4.
2. Décompresser le projet dans `C:\HotelReservation\HotelReservation_V02` (le dossier qui contient `HotelReservation.sln`).
3. Double-cliquer sur `HotelReservation.sln`.
4. Attendre la restauration automatique des packages NuGet (ou clic droit sur la solution → *Restaurer les packages NuGet*).
5. Menu *Générer* → *Générer la solution* : 0 erreur attendue.
6. Lancer un projet : clic droit → *Définir comme projet de démarrage* → `F5`.
   - `Hotel.Admin` : ouvre une fenêtre WPF.
   - `Hotel.Web` : ouvre le navigateur sur `https://localhost:7080`.
   - Pour lancer les deux : clic droit sur la solution → *Configurer les projets de démarrage* → *Plusieurs projets de démarrage*.

En ligne de commande :

```powershell
cd C:\HotelReservation\HotelReservation_V02
dotnet restore
dotnet build HotelReservation.sln --no-restore --maxcpucount:1
dotnet run --project Hotel.Web
dotnet run --project Hotel.Admin
```

Les commandes `dotnet run` lancent les applications dans leur configuration locale. `Hotel.Admin` requiert Windows. Pour la livraison, effectuer les scénarios de validation prévus avec la base isolée avant de relancer les tests automatisés; ne jamais pointer une fixture d’intégration vers `HotelReservationDB`.

## Base de données

- Serveur : MySQL 8.4 — base : **HotelReservationDB** — approche **Code First** (les tables sont créées par les migrations).
- Les énumérations sont stockées **en texte** (ex. `Confirmee`, `EnMaintenance`) : lisibles dans MySQL Workbench et stables.
- Les images sont stockées dans MySQL (`mediumblob`). Les dates de séjour sont de type `date`, les montants `decimal(10,2)`.
- Aucun état « libre/occupée » en base : la disponibilité se calcule à partir des réservations.

### Configuration de la connexion (sans exposer de mot de passe)

Deux possibilités, au choix (aucune ne doit être versionnée) :

**A. Fichier local (recommandé)** — dans `Hotel.Web` et `Hotel.Admin`, copier `appsettings.example.json` en `appsettings.Local.json`, puis remplacer les identifiants MySQL et renseigner la section `Email` si l’envoi SMTP est souhaité. Ces fichiers sont ignorés par Git.

**B. Variable d'environnement** (PowerShell, session courante) :

```powershell
$env:HOTELRESERVATION_CONNECTION = "Server=localhost;Port=3306;Database=HotelReservationDB;User=root;Password=VOTRE_MOT_DE_PASSE;"
```

Les outils de migration lisent d'abord la variable `HOTELRESERVATION_CONNECTION`, puis `Hotel.Web\appsettings.Local.json`, puis `Hotel.Admin\appsettings.Local.json`. La configuration SMTP peut être définie sous `Email` dans l’un de ces fichiers ou par variables `HOTELRESERVATION_SMTP_*`. Chaîne type (nom : `HotelDb`) :

```
Server=localhost;Port=3306;Database=HotelReservationDB;User=VOTRE_UTILISATEUR;Password=VOTRE_MOT_DE_PASSE;
```

L'utilisateur MySQL doit pouvoir créer la base et les tables. Sinon, créer la base d'abord avec `scripts/create-database.sql` dans MySQL Workbench.

### Configuration SMTP

La section locale `Email` accepte `Host`, `Port`, `UseTls`, `Username`, `Password`, `SenderName` et `SenderAddress`. Les mêmes valeurs peuvent être fournies par `HOTELRESERVATION_SMTP_HOST`, `HOTELRESERVATION_SMTP_PORT`, `HOTELRESERVATION_SMTP_TLS`, `HOTELRESERVATION_SMTP_USERNAME`, `HOTELRESERVATION_SMTP_PASSWORD`, `HOTELRESERVATION_SMTP_SENDER_NAME` et `HOTELRESERVATION_SMTP_SENDER_ADDRESS`. Ne jamais mettre ces identifiants dans un fichier versionné ou dans un journal.

Les identifiants SMTP sont soit tous deux absents (relais sans authentification), soit tous deux renseignés. `UseTls=true` sélectionne TLS implicite sur le port 465 et STARTTLS sur les autres ports; `UseTls=false` désactive TLS et doit rester limité à un relais local de confiance. Une adresse expéditeur valide et un port compris entre 1 et 65535 sont nécessaires. Le logger masque les champs usuels de mot de passe, jeton et clé lorsqu’ils apparaissent dans un message ou une exception.

La valeur d’exemple `smtp.example.com` est reconnue comme modèle et ne déclenche aucun essai d’envoi. Remplacer tous les champs SMTP d’exemple avant de configurer une boîte de test.

## Migrations Entity Framework Core

Les commandes se lancent depuis le terminal de Visual Studio (*Affichage → Terminal*) ou PowerShell, à la racine de la solution. Le `HotelDbContextFactory` permet de les exécuter sans lancer les applications.

```powershell
cd C:\HotelReservation\HotelReservation_V02
dotnet tool restore

# La migration InitialCreate existe déjà. Ne pas la recréer.
dotnet ef migrations list --project Hotel.Data --startup-project Hotel.Data

# Examiner le SQL avant toute application
dotnet ef migrations script --project Hotel.Data --startup-project Hotel.Data

# Après vérification de l’état de la base et sauvegarde, appliquer si nécessaire
dotnet ef database update --project Hotel.Data --startup-project Hotel.Data
```

Si `dotnet tool restore` échoue ou si `dotnet ef` signale que le runtime .NET 9 est introuvable, définir `DOTNET_ROLL_FORWARD=Major` dans la session, ou installer l'outil globalement : `dotnet tool install --global dotnet-ef --version 9.0.0`.

Les commits doivent inclure le dossier `Hotel.Data/Migrations/`. Ne jamais modifier une migration déjà appliquée : en créer une nouvelle (`dotnet ef migrations add NomDeLaMigration ...`).

## GitHub

Avant `git add`, vérifier que les configurations locales, secrets, journaux et le contenu de `work/` sont exclus par `.gitignore`. Ne jamais committer `appsettings.Local.json`.

Dépôt GitHub du projet **4AURAS** : [NourElHoudaGamran/HotelReservation](https://github.com/NourElHoudaGamran/HotelReservation) (dépôt privé existant). Vérifier les fichiers indexés et l’état distant avant chaque publication; ne jamais versionner les fichiers `appsettings.Local.json`.

```powershell
cd C:\HotelReservation\HotelReservation_V02
git status --short
git remote -v
# Après contrôle des fichiers à inclure et autorisation explicite de publier :
git push -u origin master
```

Convention proposée : une branche par fonctionnalité (`feature/...`) et une Pull Request relue par un autre membre.

## État et prochaines étapes

- La migration `InitialCreate` et son snapshot existent. Ne pas recréer ni écraser cette migration.
- La solution contient quatre projets : `Hotel.Data`, `Hotel.Admin`, `Hotel.Web` et `Hotel.Tests`. Un build réussi confirme la compilation, pas les parcours métier.
- La connexion locale et une base isolée `HotelReservationDB_Test` sont utilisées pour les opérations de vérification. Les configurations locales sont ignorées par Git.
- Les fonctions PDF/QR et les flux SMTP sont intégrés au code. L’envoi réel de courriels reste à valider avec un compte SMTP et une boîte de test dédiés; aucun courriel réel ne doit être envoyé pendant la préparation du dépôt.
- La suite xUnit et sa matrice de traçabilité vers V6 se trouvent dans `Hotel.Tests`. L’équipe a choisi de réserver l’exécution des tests automatisés et la régression complète à la phase finale de livraison.
- Les validations visuelles signalées pour les applications Admin et Web sont consignées dans le suivi du projet; elles ne remplacent pas la régression finale.

### Roadmap officielle

1. T01 — Configuration MySQL.
2. T02 — Audit de la base de données.
3. T03 — Initialisation et démarrage.
4. T04 — Tri des DataGrid (BO-15).
5. T05 — Changement du mot de passe Admin (BO-01).
6. T06 — Correction de la règle RG1.
7. T07 — Tests automatisés.
8. T08 — Tests fonctionnels Admin et Web.
9. T09 — SMTP, PDF, QR Code et journaux.
10. T10 — Design, ergonomie et responsive.
11. T11 — GitHub et livrables académiques.
12. T12 — Régression finale et soutenance.

Avant toute application de migration, comparer l’état réel de la base et sauvegarder les données. Ne jamais exécuter les fixtures de test sur `HotelReservationDB`.
