# 4AURAS — Rapport technique du projet HotelReservation

**Projet académique .NET 2026–2027 — EMSI**  
**État de référence : 13 décembre 2026**

Ce document décrit l’architecture et les règles effectivement présentes dans le code source. Il distingue l’implémentation de sa validation : une fonction présente dans les sources ou compilée n’est pas, à elle seule, une fonction testée en conditions réelles.

## 1. Périmètre de la solution

La solution est composée de quatre projets :

| Projet | Rôle | Cible |
|---|---|---|
| `Hotel.Admin` | Back-office d’administration WPF suivant MVVM | `net10.0-windows` |
| `Hotel.Web` | Site client ASP.NET Core MVC | `net10.0` |
| `Hotel.Data` | Entités, accès MySQL et services métier partagés | `net10.0` |
| `Hotel.Tests` | Tests unitaires et intégration xUnit | `net10.0` |

`Hotel.Admin` et `Hotel.Web` référencent `Hotel.Data`. Les applications n’accèdent pas directement aux tables depuis leurs vues : les opérations métier sont regroupées dans les services de `Hotel.Data`.

## 2. Architecture et technologies

- **Interface d’administration :** WPF, ViewModels et commandes asynchrones. Les fenêtres disposent de scopes DI; `HotelDbContext` est isolé par scope et les opérations utilisant le même scope sont sérialisées.
- **Site client :** ASP.NET Core MVC, contrôleurs, modèles de vue et vues Razor.
- **Persistance :** Entity Framework Core 9 avec Pomelo pour MySQL 8.4. Les montants utilisent `decimal`; les dates de séjour sont modélisées par `DateOnly`.
- **Services partagés :** authentification et gestion des comptes, clients, catalogue, réservations, paiements, tableaux de bord, import/export, documents et courrier électronique.
- **Documents et échanges :** QuestPDF produit les bons de réservation; QRCoder crée le QR Code; ClosedXML traite les classeurs Excel; CsvHelper lit et écrit les fichiers CSV.
- **Graphiques :** OxyPlot.Wpf affiche les revenus mensuels du tableau de bord administratif en MAD.
- **Courriels :** MailKit envoie les courriels de confirmation et d’annulation de manière asynchrone.
- **Journalisation :** Serilog avec le sink fichier, sous le dossier de données locales de l’utilisateur Windows. Les propriétés sensibles sont masquées avant écriture et les messages/exceptions sont filtrés. La présence effective des fichiers et leur rotation restent à vérifier à T12.

Les versions EF Core, Pomelo et MySqlConnector restent celles du projet. Pour suivre les outils proposés dans V6, CsvHelper, Serilog et OxyPlot ont été ajoutés; leurs versions sont documentées dans le guide des fonctionnalités et des outils. Aucune migration n’a été générée.

## 3. Modèle de données

```mermaid
erDiagram
    UTILISATEUR ||--o| CLIENT : possede
    TYPE_CHAMBRE ||--o{ CHAMBRE : classe
    TYPE_CHAMBRE ||--o{ IMAGE_CHAMBRE : illustre
    CLIENT ||--o{ RESERVATION : effectue
    CHAMBRE ||--o{ RESERVATION : concerne
    UTILISATEUR ||--o{ RESERVATION : cree
    RESERVATION ||--o{ PAIEMENT : recoit
    UTILISATEUR ||--o{ PAIEMENT : enregistre
```

Les sept entités EF Core sont `Utilisateur`, `Client`, `TypeChambre`, `ImageChambre`, `Chambre`, `Reservation` et `Paiement`. Les relations détaillées sont configurées dans `Hotel.Data/Data/Configurations`. Une seule migration initiale `InitialCreate` et son snapshot sont présents dans le projet.

## 4. Règles métier représentées dans le code

- Un utilisateur possède un rôle unique : administrateur, employé ou client. L’adresse email est partagée entre ces rôles.
- Le mot de passe n’est pas stocké en clair : le code conserve un hash. Le compte client créé au comptoir peut rester sans hash jusqu’à son activation.
- Une fiche `Client` est liée à un utilisateur. Les comptes ou chambres conservant un historique sont désactivés ou conservés plutôt que supprimés avec leurs opérations historiques.
- Un type de chambre fixe capacité et tarif courant. Une réservation conserve son prix total calculé à sa création.
- Une chambre physique appartient à un type. Ses seuls états administratifs sont `EnService` et `EnMaintenance`; libre ou occupée se déduit des réservations.
- Une réservation concerne une seule chambre physique. La période est semi-ouverte : la date de départ n’est pas une nuit réservée. Les statuts `Confirmee` et `EnCours` bloquent la chambre.
- La capacité limite le nombre de personnes. Les dates, chevauchements et transitions de statut sont contrôlés par les services métier.
- Un paiement doit être positif et le total des paiements ne peut pas dépasser le prix de la réservation. Les paiements restent liés à l’historique lorsqu’une réservation est annulée.
- Les modes pris en charge sont espèces, carte et virement au comptoir. Aucun paiement bancaire en ligne n’est implémenté.
- Les montants présentés par les applications sont formatés en dirhams marocains (MAD).
- Les dates, noms de mois et formats numériques des interfaces sont configurés pour le français du Maroc (`fr-MA`), y compris les libellés mensuels du tableau de bord administratif.

## 5. Sécurité et configuration

- La configuration MySQL est résolue par les applications depuis la variable `HOTELRESERVATION_CONNECTION` ou leur configuration locale.
- Les fichiers `Hotel.Admin/appsettings.Local.json` et `Hotel.Web/appsettings.Local.json` sont ignorés par Git. Les valeurs SMTP sont également destinées à une configuration locale ou aux variables `HOTELRESERVATION_SMTP_*`.
- Le site utilise un cookie HTTP-only, SameSite Lax, validation de compte actif, autorisation par rôle, protection antiforgery et limitation des tentatives de connexion.
- Les opérations de test avec écritures doivent cibler exclusivement `HotelReservationDB_Test`. Aucune fixture ne doit pointer vers `HotelReservationDB`.
- Les mots de passe ou données de configuration secrètes ne doivent apparaître ni dans le dépôt, ni dans les journaux, ni dans les captures de soutenance.

## 6. Fonctionnalités documentées dans les sources

### Back-office

Connexion et création initiale d’administrateur; comptes de l’équipe; gestion des clients; types, chambres et images; recherche de disponibilité; création et suivi des réservations; paiements et historiques; tableaux de bord; import/export; génération de bons PDF/QR; changement du mot de passe personnel de l’administrateur.

### Front-office

Inscription et connexion client; catalogue avec photos et tarifs; recherche par dates et capacité; réservation en ligne; profil et changement du mot de passe; historique client, téléchargement du bon PDF et annulation dans les conditions métier.

Cette liste décrit les parcours et écrans implémentés; elle ne certifie pas leur test exhaustif.

## 7. État de validation et limites

- Le 13 décembre, `dotnet test Hotel.Tests/Hotel.Tests.csproj --no-restore --configuration Release` a terminé avec le code **0** : **35 réussis, 0 échoué, 0 ignoré**, durée **9 s**. La fixture confirme `HotelReservationDB_Test` avec `SELECT DATABASE()` avant les écritures.
- Après les changements du 13 décembre, Visual Studio MSBuild 18.11.1 a compilé les quatre projets en Release avec le code **0**. La commande `dotnet build HotelReservation.sln --no-restore --maxcpucount:1` a ensuite échoué en Debug parce que des DLL dans les dossiers de sortie de `Hotel.Admin` et `Hotel.Web` étaient verrouillées; aucune application n’a été terminée de force. Avant ces modifications, la compilation Debug séquentielle avait réussi avec zéro avertissement et zéro erreur.
- L’audit NuGet en lecture seule du 13 décembre n’a signalé aucune vulnérabilité connue dans les quatre projets.
- Le client a confirmé visuellement la réservation Web et son apparition dans l’Admin, l’enregistrement d’un paiement de **100 MAD** sur un total de **300 MAD**, un reste de **200 MAD**, ainsi que l’affichage de la ligne d’historique. Le bon PDF affiche les informations de réservation et le QR Code; le client a confirmé que le QR était bon. Aucun décodage indépendant n’a été réalisé par cette session.
- Les captures MySQL Workbench du 13 décembre montrent les schémas `hotelreservationdb` et `hotelreservationdb_test`, les tables applicatives et une connexion sur `localhost:3306`. Aucun test d’écriture n’a visé la base principale.
- L’inscription Web ne peut plus activer à distance un compte de client créé au comptoir en connaissant seulement son email. L’activation de ce cas est autorisée uniquement pour une connexion locale; un test d’intégration confirme le refus sans changement de hash et l’activation locale autorisée. Le site est destiné à une démonstration locale avec des données fictives tant qu’une vérification email n’est pas ajoutée.
- Le puits SMTP de boucle locale vérifie la structure du message et la pièce jointe PDF sans émettre d’email externe. Un relais réel, le TLS de production et les erreurs d’un fournisseur SMTP n’ont pas été testés faute de configuration locale dédiée.
- Les imports Excel et chambres, certains exports, la rotation des journaux et l’ensemble des parcours manuels listés dans `Hotel.Tests/MATRICE-TESTS.md` ne sont pas certifiés dans cette session. Les confirmations visuelles de l’utilisateur sont consignées séparément des assertions automatisées.
- Les fichiers `appsettings.Local.json` sont ignorés par Git et aucun de ces fichiers n’est suivi ou présent dans l’historique local consulté. Les journaux, configurations locales, `work/`, `bin/` et `obj/` sont exclus du dépôt.
- Le dépôt `origin` est `https://github.com/NourElHoudaGamran/HotelReservation.git`. La branche `master` a été publiée et son hash a été vérifié identique au local lors du contrôle du 13 décembre.
- Décompte de conformité documenté individuellement : 19 exigences fonctionnelles validées sur 37; 18 restent partielles. Le build Release et les 35 tests réussissent. Le build Debug échoue encore tant que `Hotel.Web.exe` conserve une DLL ouverte.
- Aucune configuration SMTP locale n’est présente : SMTP réel, email avec PDF et email d’annulation ne sont pas vérifiés. Le PDF/QR est visible, mais son payload n’a pas été décodé indépendamment.

## 8. Livrables de référence

- `README.md` : installation, configuration et commandes de développement.
- `GUIDE-DEMONSTRATION.md` : déroulement conseillé de la démonstration.
- `GUIDE-FONCTIONNALITES-ET-OUTILS.md` : navigation détaillée, état fonctionnel et comparaison au cahier V6.
- `Hotel.Tests/MATRICE-TESTS.md` : couverture automatisée et exigences V6 à compléter.
- `DIAGRAMMES.md` : diagramme de classes et séquences de réservation/paiement.
- `Hotel.Data/Migrations/` : migration initiale et snapshot EF Core.
- `.gitignore` : exclusion des configurations locales, secrets, journaux, artefacts compilés et fichiers de travail.

