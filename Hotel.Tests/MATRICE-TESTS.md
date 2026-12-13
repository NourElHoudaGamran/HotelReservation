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
| BO-10 | Les services CSV/Excel clients et chambres ainsi que les exports CSV/Excel clients, réservations et paiements ont passé 10 assertions ciblées sur MySQL de test; les imports étaient dans une transaction annulée | Dialogues de sélection/enregistrement WPF et parcours complet de l’écran non validés visuellement |
| BO-11–BO-12, FO-07, RG10 | Génération PDF réelle, propriété du PDF et rendu QR confirmés; le décodage ZXing.Net du QR dans le PDF produit correspond exactement au code de réservation. Les deux parcours de création déclenchent la génération du PDF/QR juste après la création. | Le contenu du QR et son moment de génération sont maintenant vérifiés; la livraison SMTP réelle reste partielle |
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
| RG10 | Code unique généré; le QR du PDF de test a été décodé indépendamment et son payload est strictement égal au code de réservation | Aucun défaut identifié dans ce scénario; conserver ce contrôle dans la régression |
| RG11 | Lecture de l'historique d'un autre utilisateur vide | Autorisation de chaque endpoint web à valider en T08 |
| RG12 | Rôle requis et compte inactif refusés à l'authentification | Restriction de chaque commande UI |
| RG13 | Client et chambre avec historique conservés/désactivés; nettoyage des fixtures strictement limité aux IDs suivis | Historique lié d'un employé et parcours complet du type de chambre à compléter |
| RG14 | Le service bloque la maintenance si une réservation Confirmée ou EnCours n'est pas terminée | Exécuter les deux états avec des données de test |
| RG15 | Fixture créée avec email obligatoire | Rejet d'email absent dans chaque flux client à ajouter |
| Section 6 (logs, SMTP asynchrone) | Test unitaire vérifiant le masquage des valeurs de mot de passe/jeton dans un message et une exception; configuration invalide refusée; confirmation MIME/PDF acceptée par un puits local | Vérifier les journaux d’exécution et TLS contre un puits SMTP dédié; aucun email réel |

## Décompte individuel de clôture V6 — 13 décembre 2026

Méthode : une exigence est comptée « Validée » seulement si un test automatisé ou une confirmation visuelle précise couvre son parcours principal. Elle reste « Partielle » si un sous-cas obligatoire ou le test demandé ci-dessous manque. Le score porte sur les **37 exigences fonctionnelles** BO-01–15, FO-01–07 et RG1–15; les exigences techniques et livrables sont signalés après le tableau.

| ID | Exigence | État | Preuve disponible / limite précise |
|---|---|---|---|
| BO-01 | Authentification et changement du mot de passe Admin | Validée | Tests d’authentification/hash et parcours T05 confirmé par l’utilisateur. |
| BO-02 | Gestion des utilisateurs et employés | Partielle | Création/listing/tri couverts; CRUD complet et restrictions d’autorisation UI non tous vérifiés. |
| BO-03 | Gestion des clients | Partielle | Services et historique couverts; parcours CRUD complet non démontré. |
| BO-04 | Types, images et tarifs | Partielle | MAD, images et choix d’image principale vus; toutes les opérations et validations ne sont pas certifiées. |
| BO-05 | Gestion des chambres physiques | Partielle | Unicité, états et tri couverts; parcours complet restant à vérifier. |
| BO-06 | Disponibilité des chambres | Validée | Recherches par dates/capacité et grilles Admin confirmées; règles de dates et capacité couvertes par tests. |
| BO-07 | Gestion et suivi des réservations | Partielle | Réservation Web retrouvée dans Admin; toutes les transitions et actions Admin n’ont pas été rejouées. |
| BO-08 | Enregistrement et suivi des paiements | Validée | Paiement visuel de 100 MAD sur 300 MAD; solde 200 MAD et historique confirmés; tests de dépassement. |
| BO-09 | Alertes | Partielle | Soldes dus visibles; l’ensemble des alertes et cas d’échéance n’est pas certifié. |
| BO-10 | Import/export CSV et Excel | Partielle | 10 assertions ciblées réussies sur les services : 4 imports (clients/chambres en CSV/XLSX) et 6 exports (clients/réservations/paiements en CSV/XLSX), imports annulés par rollback. Dialogues WPF non vus. |
| BO-11 | QR Code de réservation | Validée | Les parcours de création Admin et Web déclenchent la génération du PDF et du QR; ZXing.Net 0.16.11 décode le PDF local et retourne exactement le code stocké de la réservation Test. |
| BO-12 | Bon de réservation PDF avec QR | Validée | PDF généré et confirmé visuellement; test d’accès propriétaire disponible; contenu QR décodé et comparé au code. SMTP avec pièce jointe reste BO-13/FO-05. |
| BO-13 | Notifications email asynchrones | Partielle | MIME/PDF accepté par puits SMTP local; aucun relais réel ni email d’annulation reçu. |
| BO-14 | Tableaux de bord | Partielle | Indicateurs vus, dont revenus et soldes; toutes les métriques et mises à jour ne sont pas certifiées. |
| BO-15 | Tri, recherche, filtres et pagination | Validée | T04-A/B/C officiellement clôturées; tests techniques et confirmations visuelles rapportés. |
| FO-01 | Création de compte client | Validée | Inscription de test et validations couvertes; l’activation à distance d’un compte comptoir est refusée par garde-fou. |
| FO-02 | Connexion client | Validée | Connexion au compte de test confirmée; règles de rôle/hash couvertes par tests. |
| FO-03 | Consulter les chambres | Validée | Catalogue, détails/photos, tarifs, recherche par dates et capacité confirmés visuellement. |
| FO-04 | Réserver une chambre | Validée | Devis 300 MAD et réservation de test créée, puis retrouvée dans Admin. |
| FO-05 | Email de confirmation | Partielle | Aucun relais SMTP réel configuré/testé; email reçu avec pièce jointe non vérifié. |
| FO-06 | Mes réservations et annulation | Partielle | Historique confirmé; parcours d’annulation client et notification non rejoués en clôture. |
| FO-07 | Télécharger le bon PDF client | Validée | Tests PDF/propriété et confirmation visuelle de téléchargement disponibles; le test indépendant QR reste séparé. |
| RG1 | Absence de chevauchement, départ=nouvelle arrivée permis | Validée | Correction T06 et assertions d’intégration/régression rapportées réussies. |
| RG2 | Dates cohérentes et sans passé | Validée | Cas de dates couvert par tests de service. |
| RG3 | Capacité maximale | Validée | Refus au-delà de la capacité couvert par tests et recherche visuelle. |
| RG4 | Total calculé et figé à la création | Validée | Calcul et conservation du prix couverts par tests d’intégration. |
| RG5 | Chambre en maintenance exclue | Validée | Règle couverte par tests de disponibilité/maintenance. |
| RG6 | Email unique entre rôles | Validée | Doublons cross-rôles refusés; garde-fou d’activation locale couvert par test. |
| RG7 | Hash des mots de passe | Validée | Tests de hachage/connexion et changement de mot de passe disponibles. |
| RG8 | Paiements positifs, cumul inférieur ou égal au total | Validée | Tests partiel/complet/dépassement/concurrence et solde visuel disponibles. |
| RG9 | Annulation autorisée, avant arrivée, historique conservé | Partielle | Propriété, conservation et annulation future testées; cas arrivée/EnCours reste à rejouer. |
| RG10 | Code unique relié au QR | Validée | Code unique déjà couvert; payload QR lu indépendamment depuis le rendu de la page PDF et égal au code de réservation exact. |
| RG11 | Un client ne voit que ses réservations | Validée | Tests d’accès propriétaire et refus d’un autre utilisateur. |
| RG12 | Droits par rôle | Validée | Authentification Admin/client et compte inactif/role couvertes par tests. |
| RG13 | Conservation/désactivation des données historiques | Partielle | Historique client/chambre préservé; tous les cas employé/type avec dépendances ne sont pas testés. |
| RG14 | Maintenance interdite avec séjour confirmé/en cours à venir | Partielle | Garde présente; validation des deux états en données non vides non achevée. |
| RG15 | Email obligatoire pour un client | Partielle | Modèle/fixtures imposent l’email; refus de champ absent dans chaque flux non prouvé. |

**Décompte strict : 22 Validées / 37; 15 Partiellement validées / 37. Aucune des 37 n’est déclarée non développée sur la seule base de ce décompte.** Les exigences techniques V6 ne font pas partie des 37 : le code en couches, .NET/WPF/ASP.NET Core MVC, EF Core/MySQL, logs et dépôt sont présents; en revanche, l’exigence de branches Git par fonctionnalité n’est pas matérialisée dans l’historique publié (branche `master` seulement). L’activation par loopback est une restriction de démonstration locale, pas une vérification d’adresse email.

### Résultats de clôture du 13 décembre 2026

- Release : `dotnet build HotelReservation.sln --no-restore --configuration Release --maxcpucount:1`, code 0, 0 erreur, 0 avertissement.
- Tests Release : 35 réussis, 0 échec, 0 ignoré, sur la base isolée vérifiée `HotelReservationDB_Test`.
- Imports/exports : 10 assertions temporaires réussies sur `HotelReservationDB_Test`, couvrant import CSV/XLSX de clients et chambres, export CSV/XLSX des clients, réservations et paiements. Les imports ont été annulés par rollback; aucune ligne de ces essais n’a été conservée. Les dialogues WPF ne sont pas couverts.
- Debug : solution complète code 1 sans diagnostic; builds individuels Data/Admin/Tests passent à 0/0. Hotel.Web échoue (2 erreurs, 10 avertissements) car `Hotel.Web/bin/Debug/net10.0/Hotel.Data.dll` est verrouillée; le détenteur n’a pas pu être identifié lors du dernier relevé et aucun processus n’a été tué.
- SMTP : non vérifié en réel. Aucun bloc `Email` n’est configuré dans les deux `appsettings.Local.json` et aucune variable SMTP n’était présente dans l’environnement de test. L’adresse de réception autorisée a été fournie, mais les paramètres et identifiants de relais n’ont pas été saisis.
- QR : PDF de la réservation de test généré depuis `HotelReservationDB_Test`, rendu localement en PPM et décodé par ZXing.Net 0.16.11 dans le banc temporaire `work/T12QrCheck`. Payload obtenu : `RES-2026-0C37BFCB54CE481093AD`; égalité exacte au code de réservation : réussie. Aucun PDF ni donnée client n’a quitté l’ordinateur.
- Publication : `master` local et distant étaient identiques à `89ce11f` lors de la vérification réseau. L’arbre Git était propre avant cette mise à jour documentaire.
