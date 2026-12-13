# Guide de démonstration — HotelReservation

Ce guide présente les parcours utiles pour la démonstration académique. Utiliser un jeu de données fictif et la base de test pour les manipulations; ne pas afficher ni inclure de mots de passe dans les captures ou les livrables.

## 1. Préparer la démonstration

1. Vérifier que MySQL 8.4 est démarré et que la base choisie est la base de démonstration prévue.
2. Configurer la chaîne `HotelDb` dans `appsettings.Local.json` ou la variable `HOTELRESERVATION_CONNECTION`. Ces valeurs restent locales et ne doivent jamais être commitées.
3. Vérifier que la base de démonstration possède le schéma attendu par la migration existante. Ne pas lancer une migration sur la base principale pendant la soutenance.
4. Compiler la solution depuis la racine : `dotnet build HotelReservation.sln --no-restore --maxcpucount:1`.
5. Lancer `Hotel.Admin` depuis Visual Studio ou avec `dotnet run --project Hotel.Admin`.
6. Lancer le site depuis Visual Studio ou avec `dotnet run --project Hotel.Web`, puis ouvrir l’adresse affichée par le profil de lancement.

## 2. Parcours back-office — Hotel.Admin

1. Se connecter avec un compte administrateur de démonstration.
2. Présenter le tableau de bord : occupation, paiements du mois, réservations par état, arrivées/départs et soldes dus.
3. Ouvrir **Comptes de l’équipe** : montrer la recherche, le filtre d’activité, le tri des colonnes dans les deux sens et la pagination.
4. Ouvrir **Clients** : montrer la recherche, les filtres, le tri et l’historique d’un client.
5. Ouvrir **Types et chambres** : présenter les types, les tarifs en MAD, les chambres physiques et la gestion des images.
6. Ouvrir **Disponibilités** : choisir une période et une capacité, rechercher, puis présenter les résultats.
7. Ouvrir **Réservations** : présenter les informations du séjour, les actions disponibles, l’historique et le bon PDF/QR lorsqu’il est prévu par le parcours.
8. Ouvrir **Paiements** : sélectionner une réservation, présenter les montants payés et dus en MAD, puis l’historique des paiements.
9. Présenter **Import / Export** uniquement avec des fichiers fictifs préparés pour la démonstration.
10. Si la fonctionnalité BO-01 est demandée, ouvrir **Mon mot de passe**; saisir les valeurs uniquement en local et ne pas les projeter.

## 3. Parcours front-office — Hotel.Web

1. Ouvrir le catalogue et présenter les tarifs en MAD.
2. Ouvrir la fiche d’un type de chambre et montrer sa capacité, ses photos et son tarif par nuit.
3. Rechercher des chambres par dates et nombre de personnes; montrer le filtrage par disponibilité et capacité.
4. Créer ou utiliser un compte Client de démonstration, puis se connecter.
5. Démarrer une réservation et vérifier le récapitulatif avant confirmation.
6. Ouvrir **Mes réservations** : présenter le statut, la recherche, les filtres, le téléchargement du PDF et l’annulation lorsque les règles métier l’autorisent.
7. Présenter **Mon profil** et le changement de mot de passe sans afficher les champs saisis.

## 4. Présentation technique

- `Hotel.Admin` est le back-office WPF avec MVVM.
- `Hotel.Web` est le front-office ASP.NET Core MVC.
- `Hotel.Data` regroupe les entités EF Core, la configuration MySQL et les services métier partagés.
- `Hotel.Tests` contient les tests xUnit et la matrice de traçabilité V6.
- Les montants sont présentés en dirhams marocains (MAD).
- Les reçus PDF comprennent les informations de réservation et le QR Code associé au code de réservation.

## 5. Limites connues à annoncer

- La compilation ne vaut pas validation de tous les parcours métier; la suite de tests et la régression finale doivent être exécutées à la dernière étape du projet.
- L’envoi SMTP réel nécessite une configuration locale et une boîte de test dédiée. Ne pas promettre la réception d’un courriel tant que ce scénario n’a pas été validé.
- Les configurations locales, mots de passe, exports temporaires, journaux et fichiers de `work/` ne font pas partie des livrables GitHub.

## 6. Liste de contrôle avant la soutenance

- [ ] Choisir explicitement la base de démonstration et vérifier son nom avant toute manipulation.
- [ ] Préparer des comptes et données fictifs; ne pas utiliser ni projeter de vrais secrets.
- [ ] Vérifier que les deux applications démarrent avec la configuration prévue.
- [ ] Préparer une réservation et un paiement fictifs pour illustrer les montants en MAD.
- [ ] Garder le PDF/QR de démonstration disponible localement.

## 7. Déroulé conseillé en 7 minutes

| Temps | Démonstration |
|---|---|
| 0:00–0:45 | Présenter 4AURAS, le besoin et les deux applications. |
| 0:45–1:30 | Montrer l’architecture WPF/MVC, Hotel.Data et MySQL partagé. |
| 1:30–2:30 | Côté Web, rechercher une chambre par dates et capacité, consulter les photos et le tarif en MAD. |
| 2:30–3:30 | Confirmer une réservation fictive et montrer son code et son bon PDF/QR. |
| 3:30–4:30 | Côté Admin, retrouver la réservation, enregistrer un acompte et afficher le solde et son historique. |
| 4:30–5:30 | Présenter le tableau de bord et un écran de gestion de chambres ou d’images. |
| 5:30–6:15 | Montrer les tests xUnit et expliquer que leurs écritures sont limitées à `HotelReservationDB_Test`. |
| 6:15–7:00 | Présenter le dépôt GitHub et les limites connues, dont le SMTP réel non configuré. |

### Questions techniques à préparer

- **Pourquoi trois projets applicatifs ?** `Hotel.Data` centralise les entités, l’accès EF Core et les règles métier utilisées par WPF et MVC.
- **Comment évitez-vous deux réservations qui se chevauchent ?** Le service métier vérifie les périodes au niveau de la chambre physique avant l’enregistrement; la règle est testée sur la base isolée.
- **Comment les mots de passe sont-ils conservés ?** Sous forme de hash PBKDF2 salé; ils ne sont jamais stockés en clair.
- **Pourquoi les montants sont-ils en MAD ?** L’application est destinée à un hôtel marocain et utilise le format `fr-MA`.
- **Comment sont générés le PDF et le QR ?** QuestPDF compose le bon, QRCoder encode le code unique de réservation.
- **Comment protégez-vous les secrets ?** Les fichiers `appsettings.Local.json` sont ignorés par Git; les exemples versionnés ne contiennent que des valeurs fictives.
- **Quelles limites reste-t-il ?** Le relais SMTP réel n’a pas été testé et l’activation des comptes créés au comptoir est réservée à une démonstration locale jusqu’à l’ajout d’une vérification email.
- [ ] Exécuter la suite automatisée et la régression finale uniquement pendant T12.
- [ ] Vérifier le contenu GitHub et les fichiers ignorés avant tout envoi vers un dépôt distant.
