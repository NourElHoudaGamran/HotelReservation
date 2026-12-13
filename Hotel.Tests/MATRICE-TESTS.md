# Matrice de traçabilité V6 — T07

Les mentions « testé » désignent les cas présents dans `Hotel.Tests`; elles ne remplacent pas les validations visuelles de T04-C/T05 ni les parcours complets prévus par T08/T09. La suite a été relancée le 13 décembre 2026 après le correctif d’activation locale : **35 réussis, 0 échoué, 0 ignoré**.

| Exigence V6 | Couverture automatisée permanente | Reste à valider |
|---|---|---|
| BO-01 / FO-02, RG7 | Connexion administrateur, rôle, compte inactif, vérification du hash, changement personnel de mot de passe et refus de l'ancien | Parcours visuels T05 rapportés réussis par l’utilisateur; les redirections navigateur restent à reprendre si le code d’authentification change |
| BO-02, RG6, RG12 | Réinitialisation mot de passe; création et listing paginé d'employés; email partagé refusé entre rôles | CRUD complet et autorisation UI |
| BO-03, RG6, RG13, RG15 | Activation d'une fiche comptoir sans doublon; refus de création sans email; suppression avec réservation historique désactive le compte | CRUD, recherche et désactivation UI |
| BO-04, RG4 | Validation de tarif, image principale unique, prix figé, recherche/tri/pagination des types | Gestion complète des descriptions/images sur l'écran |
| BO-05, RG5, RG13, RG14 | Unicité numéro chambre, filtre/tri/pagination des chambres, maintenance bloquée si séjour à venir, conservation d'une chambre avec historique; le service inclut les statuts confirmés et EnCours dans le contrôle de maintenance | Rejouer le cas EnCours et valider visuellement les filtres |
| BO-06, RG1–RG3 | Disponibilité, capacité, chevauchement et arrivée au jour de départ | Calendrier/présentation WPF et filtre complet |
| BO-07, RG1–RG4, RG10 | Création, modification du prix/dates, transitions d'état, périodes, capacité, chevauchement, course concurrente et historique client/admin paginé | Workflow complet et statut UI |
| BO-08, RG8–RG9 | Paiement partiel/complet, dépassement, solde, historique conservé après annulation, deux paiements concurrents sans dépassement et refus métier propre du perdant; validation visuelle le 13/12 : 300 MAD total, 100 MAD payés, 200 MAD dus, ligne historique 100 MAD | Cas visuels de dépassement et filtres par dates non rejoués lors de la clôture rapide |
| BO-09, BO-14 | Écarts avant/après fixture pour revenus, occupation, arrivée du jour et reste dû | Vérification de tous les indicateurs et de l'affichage (T08) |
| BO-10 | Import CSV clients : lignes acceptées/refusées, création de compte comptoir sans mot de passe; CSV formule neutralisée et XLSX conservé comme texte | Import Excel, import des chambres et exports réservations/paiements |
| BO-11–BO-12, FO-07, RG10 | Génération PDF réelle, refus d'un PDF client pour un autre compte, code de réservation dans le résultat; l’utilisateur confirme visuellement le bon PDF et le QR le 13/12 | Aucun décodage indépendant du payload QR n’a été fait pendant cette clôture |
| BO-13, FO-05 | Configuration SMTP et refus des adresses/configurations invalides; confirmation MIME avec pièce jointe vérifiée via un puits SMTP de boucle locale; aucun email réel envoyé | Vérifier TLS, annulation et erreurs de transport avec un puits dédié; aucun relais SMTP réel n’a été contacté (T12) |
| BO-15 | Tri et pagination sur types, chambres, clients, employés, réservations et paiements; égalités, répétabilité, recherche, filtre statut/état/date et pages sans doublon | Grilles WPF déjà testées visuellement en T04-C; pas encore tous les champs de chaque grille en test automatisé |
| FO-01, RG6–RG7 | Création d’un compte client et activation locale d’un compte de comptoir; la suite confirme que l’activation distante est refusée sans modification du hash | Une vérification email reste nécessaire avant toute mise en production publique; les essais en ligne doivent rester locaux avec des comptes fictifs |
| FO-03 | Disponibilité/tri partiellement vérifiés par services et BO-15 paiement | Catalogue, photos, recherche, capacité et pagination du site (T08) |
| FO-04, FO-06, RG9, RG11 | Réservation Web créée et retrouvée dans Admin; paiement Admin répercuté dans l’historique client; contrôle d’accès et règles métier couverts par tests | Les parcours d’annulation client et tous les cas de dates restent non rejoués en clôture rapide |
| RG2 | Dates inversées et dates passées refusées | — |
| RG3 | Nombre de personnes au-delà de capacité refusé | — |
| RG5 | Chambre liée à un séjour à venir ne peut passer en maintenance; état maintenance exclu de disponibilité | — |
| RG6 | Doublon email refusé entre Admin, Employé et Client; activation client existant sans doublon, limitée à localhost | Course entre créations simultanées à couvrir ultérieurement; la vérification de propriété par email n’est pas implémentée |
| RG8 | Montant zéro, paiement partiel, complet et excédentaire | Paiements concurrents extrêmes à ajouter si requis |
| RG9 | Annulation client future, conservation du paiement, libération de la chambre, refus d'annulation par un autre client; le service refuse toute annulation en ligne si la date d'arrivée est atteinte ou dépassée | Rejouer les cas jour d'arrivée, après arrivée et statut EnCours |
| RG10 | Codes uniques générés; le PDF affiche le QR correspondant selon le contrôle visuel utilisateur | Décodage indépendant du QR non effectué pendant cette clôture |
| RG11 | Lecture de l'historique d'un autre utilisateur vide | Autorisation de chaque endpoint web à valider en T08 |
| RG12 | Rôle requis et compte inactif refusés à l'authentification | Restriction de chaque commande UI |
| RG13 | Client et chambre avec historique conservés/désactivés; nettoyage des fixtures strictement limité aux IDs suivis | Historique lié d'un employé et parcours complet du type de chambre à compléter |
| RG14 | Le service bloque la maintenance si une réservation Confirmée ou EnCours n'est pas terminée | Exécuter les deux états avec des données de test |
| RG15 | Fixture créée avec email obligatoire | Rejet d'email absent dans chaque flux client à ajouter |
| Section 6 (logs, SMTP asynchrone) | Test unitaire vérifiant le masquage des valeurs de mot de passe/jeton dans un message et une exception; configuration invalide refusée; confirmation MIME/PDF acceptée par un puits local | Vérifier les journaux d’exécution et TLS contre un puits SMTP dédié; aucun email réel |
