# Guide des fonctionnalités et des outils — HotelReservation

**Référence :** cahier des charges V6 et sources locales de la solution
**État observé :** 13 décembre 2026
**But :** expliquer comment naviguer dans l’application, ce qu’elle contient réellement et dans quelle mesure ses choix suivent les consignes du professeur.

## Comment lire ce guide

Le code source montre qu’une fonctionnalité est implémentée. Les tests automatisés montrent les cas exécutés dans `Hotel.Tests`. Les essais visuels ci-dessous sont les confirmations rapportées précédemment par l’étudiante ; ils ne signifient pas que tous les scénarios ont été refaits sur le dernier binaire.

- **Confirmée** : une preuve automatisée antérieure ou un retour visuel précis existe pour le scénario décrit.
- **Partielle** : le code est là et certains cas sont couverts, mais des scénarios ou validations importants restent à faire.
- **À valider** : le code existe, mais les éléments disponibles ne prouvent pas encore que le parcours complet fonctionne.
- **Écart / limite** : la portée a été réduite ou la mise en œuvre diffère du choix proposé dans V6.

Clôture du 13 décembre 2026 : la solution Release compile les quatre projets avec 0 erreur/avertissement et la suite passe avec 35 tests. Le bilan individuel V6 est tenu dans `Hotel.Tests/MATRICE-TESTS.md` : 19/37 exigences validées, 18 partielles selon les preuves disponibles. Le build Debug reste bloqué par le processus `Hotel.Web.exe` qui conserve une DLL. Le SMTP réel et le décodage indépendant du QR n’ont pas été réalisés. Les essais visuels précédents sont des confirmations utilisateur et ne certifient pas les parcours non exécutés.

## 1. Démarrer et se repérer

### Préparer l’environnement

La solution se trouve dans `C:\HotelReservation\HotelReservation_V02` et s’ouvre avec `HotelReservation.sln` dans Visual Studio 2026. Elle utilise le SDK .NET 10.0.402, Windows pour le back-office WPF, et un serveur MySQL local.

Avant de lancer une application, vérifier que MySQL est démarré et que la chaîne `HotelDb` vise la base voulue. Les applications lisent d’abord la variable `HOTELRESERVATION_CONNECTION`, sinon `ConnectionStrings:HotelDb` dans leur `appsettings.Local.json`. Ces fichiers sont locaux et ignorés par Git. Pour une démonstration avec créations ou paiements, utiliser les données de test et vérifier la base active ; ne pas utiliser la base principale pour les essais d’écriture.

Les profils Web déclarés sont `https://localhost:7080` et `http://localhost:5080`. L’adresse `127.0.0.1:5088` qui apparaît dans l’historique était une instance de test temporaire, et non le port normal du profil Visual Studio.

### Back-office WPF — Hotel.Admin

1. Démarrer `Hotel.Admin` dans Visual Studio ou depuis la solution.
2. À la première installation seulement, si aucun administrateur n’existe, l’écran de création du premier administrateur s’affiche.
3. Se connecter avec l’email et le mot de passe de l’administrateur. Les champs secrets ne doivent pas être projetés ni inscrits dans un rapport.
4. L’écran principal s’intitule **HotelReservation - Administration**. Il présente les comptes de l’équipe et le menu des modules.

| Bouton / zone | Ce qu’on peut y faire |
|---|---|
| **Comptes de l’équipe** (grille de l’écran principal) | Rechercher, filtrer par rôle et activité, trier et paginer les utilisateurs ; créer, modifier, activer/désactiver, réinitialiser un mot de passe ou supprimer selon les règles d’historique. |
| **Tableau de bord** | Voir l’occupation, les paiements du mois, les réservations par état, les arrivées/départs du jour, les soldes dus et les types les plus demandés. |
| **Disponibilités** | Rechercher les chambres disponibles selon période, capacité et filtres proposés. |
| **Clients** | Gérer les fiches, rechercher et consulter l’historique des réservations. |
| **Chambres** | Ouvrir l’écran **Types et chambres** : gérer types, capacités, tarifs, chambres physiques, états et images. Les images sélectionnées sont stockées dans la base pour être affichées par le site. |
| **Réservations** | Rechercher, trier et filtrer les réservations, consulter leur état/historique, créer ou modifier une réservation confirmée, gérer arrivée/départ et produire le bon PDF selon les commandes disponibles. |
| **Paiements** | Choisir une réservation, enregistrer un acompte ou un solde, consulter total payé, reste dû et historique. La devise affichée est le dirham marocain (MAD). |
| **Import / Export** | Importer des clients ou chambres depuis CSV/Excel et exporter clients, réservations ou paiements en CSV/Excel. |
| **Mon mot de passe** | Changer le mot de passe de l’administrateur connecté après contrôle de l’ancien mot de passe et de la confirmation. |
| **Déconnexion** | Fermer la session administrative et revenir à la connexion. |

Dans les grilles, cliquer une première fois sur un en-tête pour trier et une deuxième fois pour inverser le sens. Les colonnes prises en charge, la flèche, la recherche, les filtres et la pagination sont documentés dans la tâche BO-15.

### Front-office Web — Hotel.Web

Dans la barre en haut du site, un visiteur non connecté voit **Chambres**, **Connexion** et **Créer un compte**. Après connexion, les liens deviennent **Chambres**, **Mes réservations**, **Mon profil** et **Mot de passe**, puis **Déconnexion**.

Parcours client :

1. **Chambres** affiche le catalogue avec les photos, descriptions, capacités et prix en MAD.
2. **Détails** ouvre une fiche de type, sa galerie et le formulaire de recherche/réservation.
3. La recherche par dates et nombre de personnes ne montre que les types ayant une chambre libre.
4. **Créer un compte** demande identité, email, téléphone, mot de passe et confirmation. La politique de code demande au moins 10 caractères, une lettre et un chiffre.
5. Après connexion, **Réserver** affiche le récapitulatif et le prix avant confirmation. Le client choisit un type, pas le numéro de chambre ; le système attribue une chambre disponible.
6. **Mes réservations** liste les réservations du compte connecté, permet recherche/filtre/tri/pagination, téléchargement du PDF et annulation autorisée avant l’arrivée.
7. **Mon profil** modifie les informations personnelles ; **Mot de passe** permet de changer le secret du client.

Le site ne débite pas de carte et ne traite pas de paiement en ligne. Le paiement est enregistré au comptoir dans Hotel.Admin, conformément au périmètre V6.

## 2. Fonctionnalités présentes, état et preuves

### Back-office — exigences BO

| Code | Fonction | État observé et limites |
|---|---|---|
| BO-01 | Connexion Admin, déconnexion et changement personnel de mot de passe | **Partielle.** Code de connexion et de changement sécurisé présent ; l’historique mentionne 32 assertions techniques T05. Les tests manuels détaillés du changement ont ensuite été sautés à la demande de l’étudiante ; ne pas les présenter comme refaits sur le dernier binaire. |
| BO-02 | Comptes Admin/Employé : gestion et réinitialisation | **Partielle.** Écrans et services présents ; la création d’un compte fictif Employé a été rapportée réussie. L’accès back-office reste réservé à Admin, comme prévu par V6. Le CRUD intégral n’a pas été validé en régression finale. |
| BO-03 | Fiches clients et historique | **Partielle.** Écrans, recherche, services de création/modification/activation et historique présents ; couverture automatisée de cas représentatifs. Parcours complet à refaire à T12. |
| BO-04 | Types, descriptions, capacité, tarifs et images | **Partielle.** Le code gère types, plusieurs images et image principale. Deux images de données fictives ont été visibles dans l’écran Types et chambres ; la sélection des fichiers a d’abord posé une difficulté et l’ajout visuel complet reste à reconfirmer. |
| BO-05 | Chambres physiques, type, étage, état | **Partielle.** Gestion et recherche/tri/pagination présentes ; les services couvrent unicité et règles de maintenance. Le scénario complet de maintenance est à valider visuellement. |
| BO-06 | Disponibilités par dates et capacité | **Confirmée sur quelques scénarios.** Recherche et filtres sont codés. Le site a affiché seulement la Suite pour une recherche de quatre personnes, et aucun type pour cinq personnes, sans erreur, selon le retour utilisateur. Cela ne valide pas tous les cas de dates/capacité ni toute la vue WPF. |
| BO-07 | Réservations, prix, code, états, arrivée/départ | **Partielle.** Les services contrôlent disponibilité, prix, transitions et mise à jour ; les tests couvrent des règles métier et la concurrence. Le parcours complet de réservation au comptoir n’a pas été confirmé à la régression finale. |
| BO-08 | Paiements partiels, solde, historique | **Partielle avec retour visuel antérieur positif.** Calculs et contrôles de dépassement existent ; tests d’intégration couvrent paiement partiel/complet et concurrence. L’utilisatrice a confirmé que l’écran Paiements et son historique correspondaient et affichaient MAD. Il reste à rejouer les cas complets/invalides dans la régression finale. |
| BO-09 | Alertes : arrivées, départs et soldes dus | **Implémentée, validation partielle.** Le tableau de bord contient ces zones. Une capture antérieure montrait les soldes dus ; les indicateurs doivent être comparés à des données de test lors de T12. |
| BO-10 | Import/export clients et chambres en CSV/Excel ; exports clients/réservations/paiements | **Partielle.** Les quatre imports et trois exports existent dans `ImportExportService`. Les tests automatisés couvrent surtout l’import CSV clients et la neutralisation des formules en export ; imports Excel/chambres et tous les exports doivent encore être essayés avec fichiers fictifs. |
| BO-11 | QR Code de réservation | **Code présent, validation externe à faire.** Généré à partir du code unique ; lecture avec un décodeur QR indépendant non consignée. |
| BO-12 | Bon PDF avec données et QR | **Code présent et génération couverte ; contrôle visuel incomplet.** PDF généré par le service partagé ; valider en T12 le contenu, l’ouverture, les dates, MAD et le QR décodé. |
| BO-13 | Email de confirmation/annulation asynchrone et logs d’échec | **Partielle.** MailKit et async/await sont branchés aux réservations et annulations côté WPF et Web. Les 6 tests T09 incluent un puits SMTP local qui vérifie destinataire/objet/PDF ; aucun email externe n’a été envoyé. Un relais SMTP réel, TLS, l’annulation et les erreurs de transport restent à tester. |
| BO-14 | Occupation, revenus, statuts, types demandés | **Partielle.** Tableau de bord implémenté. L’étudiante a confirmé l’affichage corrigé en MAD sur la carte de paiements du mois et le graphique mensuel ; les calculs de tous les indicateurs doivent encore être vérifiés avec une fixture cohérente. |
| BO-15 | Recherche, filtres, tri et pagination dans les listes | **Techniquement bien couvert, visuels historiques.** 109 assertions de tri, contrôles d’async/concurrence supplémentaires et retours visuels des grilles existent dans les rapports T04. Cela ne prouve pas tous les champs de chaque grille sur le binaire de livraison. |

### Front-office — exigences FO

| Code | Fonction | État observé et limites |
|---|---|---|
| FO-01 | Inscription client et activation d’une fiche créée au comptoir | **Partielle.** Formulaire et services présents ; tests couvrent la création/activation sans doublon. Champs et règle du mot de passe ont été vus ; un compte fictif a été créé en test, mais la connexion à ce compte n’a pas été validée ensuite. |
| FO-02 | Connexion, déconnexion et retour vers la page demandée | **À valider en parcours complet.** Contrôleur et cookie d’authentification présents, tests de service/roles disponibles ; la connexion navigateur d’un compte client n’a pas été confirmée de bout en bout. |
| FO-03 | Catalogue, photos, recherche de disponibilité, prix, tri et pagination | **Confirmée visuellement pour le catalogue et quelques recherches.** L’utilisatrice a vu trois types de test, deux photos et 150 MAD pour le Confort ; capacité 4 → seule Suite, capacité 5 → liste vide sans erreur. Tri/pagination mobile et tous les filtres restent à couvrir. |
| FO-04 | Réservation en ligne et attribution automatique d’une chambre | **Code et tests métier présents, parcours visuel à valider.** Aucun paiement n’est pris en ligne. La confirmation finale par le client n’est pas certifiée dans les éléments de T12. |
| FO-05 | Email de confirmation avec bon PDF | **Partielle.** Code async et test par puits SMTP local ; envoi vers une boîte réelle non testé. |
| FO-06 | Mes réservations, détail, annulation et protection de propriété | **Partielle.** Recherche, filtres, pagination et annulation du compte connecté implémentés ; tests d’accès/historique existent, mais l’ensemble du parcours Web doit être rejoué. |
| FO-07 | Télécharger le bon PDF/QR | **Code présent, téléchargement et lecture QR à vérifier dans le navigateur.** |

### Règles métier et qualités

Les services couvrent les dates, capacité, chevauchements et réservation concurrente (RG1–RG3), le prix figé (RG4), la maintenance (RG5/RG14), l’email unique et l’activation client (RG6/RG15), le hash (RG7), les paiements sans dépassement (RG8), l’annulation et la conservation des paiements (RG9), le code unique (RG10), la propriété des réservations Web (RG11), les rôles (RG12) et la conservation de l’historique (RG13). La matrice `Hotel.Tests/MATRICE-TESTS.md` recense explicitement les cas encore manquants, notamment l’annulation après arrivée, l’état EnCours lors d’une mise en maintenance et certains parcours de commande.

Les interfaces utilisent le français du Maroc (`fr-MA`) et les montants en MAD. Le CSS Web contient des règles de responsive pour petits écrans, mais aucun résultat de test complet sur appareil mobile n’est documenté.

## 3. Architecture et outils utilisés

| Domaine | Technologie réellement référencée | Rôle |
|---|---|---|
| IDE et poste | Visual Studio 2026, Windows 11 (environnement déclaré) | Édition et lancement de la solution ; les versions exactes doivent être confirmées sur le poste de remise. |
| Langage/runtime | C#, .NET SDK 10.0.402, `net10.0` / `net10.0-windows` | Code commun, site Web et application WPF. Version SDK épinglée dans `global.json`. |
| Back-office | WPF, MVVM, XAML | Fenêtres et ViewModels, commandes asynchrones, DataGrid. |
| Site client | ASP.NET Core MVC, contrôleurs, modèles de vue, Razor, CSS | Pages Web client, validation, cookie d’authentification et responsive CSS. |
| Base de données | MySQL Server 8.4 | Données partagées par Admin et Web. |
| ORM/migrations | EF Core 9.0.0, Pomelo 9.0.0, MySqlConnector 2.6.2 | Requêtes LINQ, mappings et migration `InitialCreate`; une seule migration initiale est recensée. |
| Identifiants et secrets | Table utilisateur commune, hash PBKDF2-SHA256 (210 000 itérations, sel aléatoire) | Authentification Admin/Client ; les mots de passe ne sont pas conservés en clair dans la base. |
| Emails | MailKit 5.0.0 et SMTP asynchrone | Confirmations et annulations avec PDF. Pas de relais réel certifié. |
| PDF/QR | QuestPDF 2026.9.2, QRCoder 1.6.0 | Bon de réservation et QR fondé sur le code unique. |
| Excel/CSV | ClosedXML 0.105.1 et CsvHelper 33.1.0 | Import/export Excel et lecture/écriture CSV via des bibliothèques dédiées. La compilation est confirmée ; les scénarios d’import/export restent à couvrir dans la campagne finale. |
| Logs | Serilog.AspNetCore 10.0.0, Serilog.Extensions.Logging 10.0.0, Serilog.Sinks.File 8.0.0 | Journalisation dans `%LOCALAPPDATA%\HotelReservation\Logs` avec masquage des champs sensibles. La compilation est confirmée ; présence, rotation et contenu réel des fichiers restent à vérifier à T12. |
| Graphiques | OxyPlot.Wpf 2.2.0 | Graphique horizontal des revenus mensuels du tableau de bord WPF, valeurs formatées en MAD. Compilation confirmée ; affichage et interactions restent à valider visuellement. |
| Tests | xUnit 2.9.3, Microsoft.NET.Test.Sdk 18.12.0, runner 4.0.2 | Tests unitaires et d’intégration MySQL, isolés sur `HotelReservationDB_Test`. |
| Versionnement | Git local, GitHub privé | Le remote `origin` pointe sur le dépôt renommé. Au 11/12/2026, aucun code local n’a été poussé ; le dépôt distant est vide. |

V6 propose LiveCharts ou OxyPlot pour les graphiques ; OxyPlot est désormais référencé et utilisé pour les revenus mensuels du tableau de bord. Le choix de ClosedXML, CsvHelper, MailKit, QuestPDF, QRCoder et Serilog suit également les outils prévus dans la consigne.

### Structure de la solution

- `Hotel.Data` : entités, DbContext, migration, résolveurs de configuration et services métier partagés.
- `Hotel.Admin` : interface WPF/MVVM pour l’administrateur.
- `Hotel.Web` : interface ASP.NET Core MVC pour les clients.
- `Hotel.Tests` : tests xUnit.

Les entités principales sont `Utilisateur`, `Client`, `TypeChambre`, `ImageChambre`, `Chambre`, `Reservation` et `Paiement`. Les services métier partagés évitent de dupliquer les règles de disponibilité et de prix dans les deux applications.

## 4. Respect des consignes du professeur (V6)

| Consigne V6 | État de conformité | Explication |
|---|---|---|
| Deux applications : Admin Desktop et Front Office | **Conforme au choix prévu** | WPF pour l’administration, ASP.NET Core MVC pour le site client. |
| Base de données commune, choix libre | **Conforme au choix prévu** | MySQL et EF Core Code First/Pomelo ; migration existante. L’état des données dépend de la base locale configurée. |
| Authentification, rôles, mots de passe hachés | **Implémenté, parcours à compléter** | Table utilisateur partagée, règles de rôle, hash PBKDF2 ; la régression de tous les rôles/endpoints reste nécessaire. |
| Recherche, filtres, tri et pagination | **Implémenté, couverture partielle** | Tri/pagination côté serveur pour plusieurs listes ; les tests et historiques visuels ne couvrent pas chaque colonne et chaque page actuelle. |
| Email asynchrone | **Partiellement validé** | MailKit async et test avec puits local ; aucun relais réel/TLS n’a été validé. |
| Fichiers de logs | **Implémenté, résultat opérationnel à vérifier** | Serilog écrit des fichiers quotidiens avec rétention et masquage de secrets. Inspecter un fichier réellement produit et vérifier la rotation à T12. |
| Import/export Excel et CSV | **Implémenté partiellement validé** | Les fonctionnalités existent ; V6 autorise des bibliothèques « ou équivalentes ». Plusieurs formats et types de données restent à tester. |
| PDF et QR | **Implémentés, vérification finale manquante** | Génération et tests présents ; ouverture PDF et décodage QR indépendants à consigner. |
| Responsive sur navigateurs courants | **CSS prévu, non démontré complètement** | Des media queries existent ; pas de campagne mobile/navigateurs documentée. |
| GitHub et travail d’équipe à quatre | **Non clôturé** | Le dépôt est bien créé et privé, mais vide. Les sources ne sont pas publiées ; branches par fonctionnalité, Pull Requests et travail à quatre ne sont donc pas prouvés sur ce dépôt. |

**Conclusion de conformité :** les choix architecturaux principaux suivent le cahier V6 et la majorité des modules fonctionnels existe dans les sources. Il serait inexact d’annoncer une conformité finale complète : les validations de plusieurs parcours, l’email réel ou relais dédié, la lecture indépendante du QR, la couverture des imports/exports, le responsive et surtout le dépôt GitHub publié restent à clôturer. Le paiement en ligne, les remboursements et l’application mobile sont explicitement hors périmètre, et ne sont donc pas des manques.

### État des tâches de la roadmap

| Tâches | État de référence |
|---|---|
| T01–T06 | Déclarées clôturées au fil du projet : T01 configuration MySQL, T02 audit de la base, T03 initialisation/démarrage, T04 tri BO-15, T05 changement du mot de passe Admin et T06 correction RG1. Les preuves détaillées restent dans les rapports antérieurs. |
| T07 | Suite xUnit en place ; dernier résultat enregistré : 35/35 réussis le 10 décembre 2026. |
| T08 | Plusieurs scénarios visuels Web ont été confirmés par l’utilisatrice ; inscription, réservation client, compte et protections doivent encore être régressés dans leur ensemble. |
| T09 | PDF/QR, SMTP et logs implémentés ; validation SMTP externe/TLS, décodage QR et vérification des journaux restent à faire. |
| T10 | Palette fr-MA et MAD appliquées ; retours visuels historiques positifs, mais couverture mobile/navigateurs non documentée. |
| T11 | Dépôt renommé, remote configuré et documentation préparée. Dépôt GitHub encore vide : publication, branches d’équipe et PR en attente. |
| T12 | Campagne de régression et soutenance non clôturées ; suivre la checklist sans marquer d’avance les contrôles. |

Le cahier V6 conserve les champs « [Nom Prénom] » et « [Nom du professeur] » comme valeurs d’exemple. Ils doivent être remplacés par les vrais noms de l’équipe et de l’encadrant avant la remise si ces informations sont exigées.

## 5. Dossier et navigation dans les preuves

- `README.md` : installation, configuration MySQL/SMTP, lancement et dépôt GitHub.
- `GUIDE-DEMONSTRATION.md` : parcours de démonstration proposé.
- `RAPPORT-TECHNIQUE.md` : architecture, données, sécurité et limites.
- `Hotel.Tests/MATRICE-TESTS.md` : exigences V6 et couverture de tests.
- `T12-CHECKLIST-REGRESSION.md` : campagne finale et cases de contrôle à compléter.
- `LIVRABLES-INDEX.md` : inventaire des livrables et points de remise.
- Cahier de référence : `C:\Users\pc\Downloads\Cahier de charge V6.docx`.

Avant une soutenance, utiliser des comptes et réservations fictifs, vérifier la base affichée par la configuration, ne pas montrer de mots de passe et ne pas projeter des données personnelles. Des mots de passe ont été partagés précédemment dans la conversation : ne pas les recopier dans les documents ou captures, et remplacer tout mot de passe encore utilisé ailleurs.

## 6. Priorités avant de dire que le projet est terminé

1. Finaliser la publication GitHub après approbation explicite et contrôle du contenu ; le dépôt est privé et vide à ce jour.
2. Suivre `T12-CHECKLIST-REGRESSION.md` sur `HotelReservationDB_Test` et noter les résultats réellement observés.
3. Compléter import/export CSV et Excel, PDF et lecture QR, journaux effectifs, et les parcours Web/Admin qui restent ouverts.
4. Tester le site sur une largeur mobile et les navigateurs visés par l’équipe.
5. Confirmer avec le professeur le format des livrables académiques attendus (rapport, présentation, captures ou archive) ; le cahier V6 ne donne pas de gabarit de remise précis.

Ne déclarer un module « fonctionnel et validé » qu’après un résultat observé et consigné, pas seulement parce qu’il compile.
