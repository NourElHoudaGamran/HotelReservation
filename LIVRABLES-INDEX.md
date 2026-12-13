# 4AURAS — Index des livrables du projet HotelReservation

> Les résultats ci-dessous retracent les essais antérieurs. Le bilan de clôture et les confirmations finales sont dans RAPPORT-TECHNIQUE.md et Hotel.Tests/MATRICE-TESTS.md.

État mis à jour le **13 décembre 2026** pour le mini-projet .NET 2026–2027.

## Contenu remis

| Élément | Fichier / dossier | État |
|---|---|---|
| Solution Visual Studio | `HotelReservation.sln` | Présente; les quatre projets compilent. |
| Back-office | `Hotel.Admin/` | WPF/MVVM, configuration locale non versionnée. |
| Front-office | `Hotel.Web/` | ASP.NET Core MVC, configuration locale non versionnée. |
| Couche métier et données | `Hotel.Data/` | Services, entités, configuration EF Core et migration existante. |
| Tests automatisés | `Hotel.Tests/` | Projet xUnit et matrice de traçabilité V6 présents; la suite actuelle passe avec 35 tests réussis. |
| Installation et configuration | `README.md` | Prérequis, lancement, MySQL, SMTP et protections locales. |
| Parcours de démonstration | `GUIDE-DEMONSTRATION.md` | Scénarios Admin et client, précautions de démonstration. |
| Architecture et limites | `RAPPORT-TECHNIQUE.md` | Architecture, modèle de données, sécurité et limites de validation. |
| Diagrammes | `DIAGRAMMES.md` | Diagramme de cas d’utilisation, diagramme de classes, séquences de réservation et de paiement, liés au code actuel. |
| Guide utilisateur et conformité | `GUIDE-FONCTIONNALITES-ET-OUTILS.md` | Parcours des écrans, fonctions existantes, outils techniques et comparaison V6. |
| Traçabilité des exigences | `Hotel.Tests/MATRICE-TESTS.md` | État de couverture et vérifications restantes. |
| Plan de régression finale | `T12-CHECKLIST-REGRESSION.md` | Résultats observés, garde-fous et limites restantes. |

## Vérifications établies

- Le 13 décembre 2026, `dotnet test Hotel.Tests/Hotel.Tests.csproj --no-restore --configuration Release` a réussi : **35 tests, 0 échec, 0 ignoré**, durée **9 s**, sur `HotelReservationDB_Test`. La fixture vérifie `SELECT DATABASE()` avant les écritures.
- Après le correctif de sécurité et de marque, MSBuild 18.11.1 a compilé les quatre projets en Release avec le code de sortie **0**. Au dernier essai Debug, Data/Admin/Tests compilent séparément; Web reste bloqué par une DLL verrouillée par un processus non identifié. Aucune application n’a été terminée de force.
- Le contrôle NuGet en lecture seule du 13 décembre n’a signalé aucune vulnérabilité connue dans les quatre projets.
- L’utilisateur a confirmé visuellement l’historique du paiement (300 MAD total, 100 MAD payés, 200 MAD dus) et le bon de réservation avec QR Code. L’historique du paiement affiche la ligne de 100 MAD.
- MySQL Workbench a affiché les deux schémas, `hotelreservationdb` et `hotelreservationdb_test`, sur `localhost:3306`, avec les tables du projet. Les commandes utilisées étaient `USE`, `SELECT` et `SHOW TABLES`.
- L’activation Web d’un compte client créé au comptoir est désormais refusée hors localhost. Le test d’intégration vérifie qu’un refus ne change pas le hash et que l’activation locale autorisée continue de fonctionner.
- Les configurations locales `appsettings.Local.json`, `work/`, `.vs/`, `bin/`, `obj/` et `TestResults/` sont exclus par `.gitignore`; aucune configuration locale n’est suivie par Git ni trouvée dans l’historique consulté.
- Au moment du contrôle préalable, le dépôt distant ne retournait aucune branche. La version finale a depuis été publiée sur `origin/master` après revue de l’index.

- La compilation finale Release du 13 décembre a réussi avec MSBuild 18.11.1 sur les quatre projets. `dotnet test Hotel.Tests/Hotel.Tests.csproj --no-restore` a réussi avec 35 tests, 0 échec et 0 ignoré.
- Le build Debug complet n’est pas encore confirmé : Web échoue à copier `Hotel.Data.dll` verrouillée; recompiler après identification et arrêt normal du processus détenteur.
- Le PDF de test a été rendu localement et son QR décodé par ZXing.Net indépendamment; le payload correspond exactement au code de réservation. Aucun fichier contenant des données client n’a été transmis à un service externe.
- Le test SMTP utilise un puits local, sans envoi externe. Un relais réel et TLS n’ont pas été validés.
- 10 assertions ciblées CSV/XLSX ont réussi dans les services d’import/export sur `HotelReservationDB_Test`; les imports ont été annulés par rollback et n’ont laissé aucune ligne.
- Le dépôt Git local n’inclut pas les configurations locales ni les fichiers de travail. La branche `master` est publiée sur le dépôt privé et suit `origin/master`; la référence distante a été vérifiée avant cette mise à jour finale.

## Réserves de clôture académique

- Décompte strict établi dans `Hotel.Tests/MATRICE-TESTS.md` : 22 exigences fonctionnelles validées sur 37; 15 restent partielles selon les preuves disponibles.
- SMTP réel et emails de confirmation/PDF et d’annulation non testés faute de réglage local; le relais doit être configuré avant une validation de bout en bout.
- Le décodage indépendant du QR a réussi pour la réservation de test; les emails et l’envoi SMTP réel restent à valider.
- Les services CSV/XLSX ont passé 10 assertions ciblées sur MySQL de test; les dialogues WPF de sélection/enregistrement de fichiers restent à valider visuellement. Certains cas RG restent partiels; voir la matrice détaillée.
- Le modèle ER/MCD est dans `RAPPORT-TECHNIQUE.md`; le modèle relationnel est matérialisé par la migration et `InitialCreate.sql`. Le diagramme de cas d’utilisation, le diagramme de classes et les séquences sont dans `DIAGRAMMES.md`. V6 mentionne le PowerPoint dans la répartition d’équipe, mais pas comme exigence BO/FO ni avec un format/livrable détaillé; aucun fichier PowerPoint n’est inclus dans le dépôt. À confirmer avec l’enseignant si une présentation distincte est exigée.
- Le dépôt GitHub privé est publié et synchronisé sur `master`; aucune visibilité n’a été modifiée.

## Roadmap officielle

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
