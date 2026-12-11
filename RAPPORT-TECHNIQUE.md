# Rapport technique — HotelReservation

**Projet académique .NET 2026–2027 — EMSI**  
**État de référence : 11 décembre 2026**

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

- Après l’intégration des outils, le build complet avait réussi avec **0 erreur et 0 avertissement**. Lors du contrôle final du 11 décembre, la suite automatisée a de nouveau réussi : **35 tests, 0 échec, 0 ignoré** (code de sortie 0); la fixture a vérifié `HotelReservationDB_Test` avant les écritures. Après fermeture de l’instance de test, les builds individuels et `dotnet build HotelReservation.sln --no-restore --maxcpucount:1` réussissent avec 0 erreur et 0 avertissement. La commande demandée sans option parallèle retourne code 1 au stade de résolution des références du projet WPF, sans diagnostic MSBuild exploitable; le mode parallèle de la solution doit être investigué.
- Les six tests T09 ciblés avaient également réussi après l’ajout du puits SMTP factice sur `127.0.0.1`, qui vérifie l’objet MIME et la pièce jointe PDF. Le puits n’envoie aucun courriel externe.
- Le test d’intégration PDF couvre le droit du propriétaire et le refus d’un autre compte; une assertion supplémentaire vérifie que le PDF contient une image incorporée pour le QR. Le test ciblé a réussi, puis la suite complète a encore obtenu **35/35**. Cela ne prouve pas le décodage indépendant du payload, ni l’ouverture visuelle du PDF.
- Le téléchargement du bon depuis le compte client de test a également réussi via le navigateur; l’inspection locale limitée confirme la signature `%PDF` et l’image du QR, sans afficher le contenu du document. L’ouverture visuelle et le décodage indépendant restent à faire.
- Le parcours Web client a été exécuté sur la base de test : connexion réussie, devis Confort recalculé pour 3 personnes et une nuit à **150 MAD**, puis création et affichage de la réservation. Le SMTP étant invalide dans cette instance, aucun email n’a été envoyé. Cette manipulation a révélé que l’édition des dates/voyageurs ne recalculait pas le devis et que le jeton antifalsification risquait d’apparaître dans l’URL. Le formulaire a été corrigé en GET de vérification séparé et POST de confirmation protégé; le bouton se désactive après modification et ne se réactive qu’après un nouveau devis valide. La vérification navigateur confirme l’URL sans jeton et l’absence d’erreur console. Le message de résultat distingue maintenant PDF et email, mais ce nouveau message reste à revoir visuellement.
- La campagne T12 reste partielle : les parcours manuels sur les binaires actuels, un relais SMTP réel/isolé, TLS et la lecture externe du QR code ne sont pas encore validés. Le puits de test n’a émis aucun email externe. Les confirmations visuelles antérieures sont consignées comme telles et ne remplacent pas ces contrôles.
- Le transport SMTP prend en charge STARTTLS et TLS implicite sur le port 465. Les valeurs d’exemple sont refusées comme configuration active. L’envoi réel reste dépendant d’un compte SMTP et d’une boîte de test; il n’est pas certifié par la compilation.
- La base principale n’a pas été ciblée par la suite automatisée : la fixture force `HotelReservationDB_Test`; aucun test n’utilise la chaîne de connexion de la base principale pour ses contextes.
- Le dépôt distant local `origin` pointe vers `https://github.com/NourElHoudaGamran/HotelReservation.git`. Le dépôt GitHub est privé et vide au 10 décembre 2026; aucun fichier du projet local n’a été publié. La publication reste une opération distincte à valider après l’inspection du contenu à envoyer.

## 8. Livrables de référence

- `README.md` : installation, configuration et commandes de développement.
- `GUIDE-DEMONSTRATION.md` : déroulement conseillé de la démonstration.
- `GUIDE-FONCTIONNALITES-ET-OUTILS.md` : navigation détaillée, état fonctionnel et comparaison au cahier V6.
- `Hotel.Tests/MATRICE-TESTS.md` : couverture automatisée et exigences V6 à compléter.
- `Hotel.Data/Migrations/` : migration initiale et snapshot EF Core.
- `.gitignore` : exclusion des configurations locales, secrets, journaux, artefacts compilés et fichiers de travail.

