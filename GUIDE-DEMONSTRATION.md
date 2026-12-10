# Guide de démonstration — HotelReservation

Ce guide présente les parcours utiles pour la démonstration académique. Utiliser un jeu de données fictif et la base de test pour les manipulations; ne pas afficher ni inclure de mots de passe dans les captures ou les livrables.

## 1. Préparer la démonstration

1. Vérifier que MySQL 8.4 est démarré et que la base choisie est la base de démonstration prévue.
2. Configurer la chaîne `HotelDb` dans `appsettings.Local.json` ou la variable `HOTELRESERVATION_CONNECTION`. Ces valeurs restent locales et ne doivent jamais être commitées.
3. Vérifier que la base de démonstration possède le schéma attendu par la migration existante. Ne pas lancer une migration sur la base principale pendant la soutenance.
4. Compiler la solution depuis la racine : `dotnet build HotelReservation.sln --no-restore`.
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
- [ ] Exécuter la suite automatisée et la régression finale uniquement pendant T12.
- [ ] Vérifier le contenu GitHub et les fichiers ignorés avant tout envoi vers un dépôt distant.
