# 4AURAS — Index des livrables du projet HotelReservation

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
| Diagrammes | `DIAGRAMMES.md` | Diagramme de classes, séquence de réservation et séquence de paiement, liés au code actuel. |
| Guide utilisateur et conformité | `GUIDE-FONCTIONNALITES-ET-OUTILS.md` | Parcours des écrans, fonctions existantes, outils techniques et comparaison V6. |
| Traçabilité des exigences | `Hotel.Tests/MATRICE-TESTS.md` | État de couverture et vérifications restantes. |
| Plan de régression finale | `T12-CHECKLIST-REGRESSION.md` | Résultats observés, garde-fous et limites restantes. |

## Vérifications établies

- Le 13 décembre 2026, `dotnet test Hotel.Tests/Hotel.Tests.csproj --no-restore` a réussi : **35 tests, 0 échec, 0 ignoré**, durée **6 s**, sur `HotelReservationDB_Test`. La fixture vérifie `SELECT DATABASE()` avant les écritures.
- Après le correctif de sécurité et de marque, MSBuild 18.11.1 a compilé les quatre projets en Release avec le code de sortie **0**. Le build Debug a rencontré des DLL verrouillées dans les sorties `Hotel.Admin` et `Hotel.Web`; aucune application n’a été fermée de force.
- Le contrôle NuGet en lecture seule du 13 décembre n’a signalé aucune vulnérabilité connue dans les quatre projets.
- L’utilisateur a confirmé visuellement l’historique du paiement (300 MAD total, 100 MAD payés, 200 MAD dus) et le bon de réservation avec QR Code. L’historique du paiement affiche la ligne de 100 MAD.
- MySQL Workbench a affiché les deux schémas, `hotelreservationdb` et `hotelreservationdb_test`, sur `localhost:3306`, avec les tables du projet. Les commandes utilisées étaient `USE`, `SELECT` et `SHOW TABLES`.
- L’activation Web d’un compte client créé au comptoir est désormais refusée hors localhost. Le test d’intégration vérifie qu’un refus ne change pas le hash et que l’activation locale autorisée continue de fonctionner.
- Les configurations locales `appsettings.Local.json`, `work/`, `.vs/`, `bin/`, `obj/` et `TestResults/` sont exclus par `.gitignore`; aucune configuration locale n’est suivie par Git ni trouvée dans l’historique consulté.
- Au moment du contrôle préalable, le dépôt distant ne retournait aucune branche. La version finale a depuis été publiée sur `origin/master` après revue de l’index.

- La compilation finale Release du 13 décembre a réussi avec MSBuild 18.11.1 sur les quatre projets. `dotnet test Hotel.Tests/Hotel.Tests.csproj --no-restore` a réussi avec 35 tests, 0 échec et 0 ignoré.
- Le dernier build Debug a été bloqué par des DLL verrouillées dans les dossiers de sortie d’Admin/Web; aucune application n’a été terminée de force. Recompiler en Debug après fermeture manuelle des applications si les binaires Debug sont nécessaires.
- Le code PDF a été testé, et l’utilisateur a confirmé visuellement le bon PDF/QR et l’historique de paiement. Cette validation utilisateur n’équivaut pas à un décodage QR indépendant.
- Le test SMTP utilise un puits local, sans envoi externe. Un relais réel et TLS n’ont pas été validés.
- Le dépôt Git local n’inclut pas les configurations locales ni les fichiers de travail. Le commit final `8f18c2b` a été poussé sur la branche `master` du dépôt GitHub privé; la branche suit maintenant `origin/master`.

## À terminer avant le dépôt final

- Configurer et tester un relais SMTP dédié si l’envoi réel de courriels est exigé; aucun email réel n’a été envoyé pendant ces contrôles.
- Les imports Excel/chambres, certains exports et toutes les règles RG ne sont pas certifiés par la suite actuelle; consulter `Hotel.Tests/MATRICE-TESTS.md` et présenter le système comme une démonstration locale.
- Le modèle ER est inclus dans `RAPPORT-TECHNIQUE.md`; les noms des membres d’équipe et les exigences de présentation PowerPoint ne sont pas présents dans le cahier fourni et n’ont pas été inventés.
- Le cahier V6 ne définit pas de fichier PowerPoint autonome dans la liste des fonctions; le scénario de sept minutes et les réponses techniques sont fournis dans `GUIDE-DEMONSTRATION.md`. Si l’enseignant impose un diaporama ou la liste des noms, ces informations restent à ajouter.
- Vérifier les fichiers indexés, créer le commit final puis publier sur la branche principale du dépôt privé existant.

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
