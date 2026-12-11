# Index des livrables — HotelReservation

État préparé le **11 décembre 2026** pour le mini-projet .NET 2026–2027.

## Contenu remis

| Élément | Fichier / dossier | État |
|---|---|---|
| Solution Visual Studio | `HotelReservation.sln` | Présente; les quatre projets compilent. |
| Back-office | `Hotel.Admin/` | WPF/MVVM, configuration locale non versionnée. |
| Front-office | `Hotel.Web/` | ASP.NET Core MVC, configuration locale non versionnée. |
| Couche métier et données | `Hotel.Data/` | Services, entités, configuration EF Core et migration existante. |
| Tests automatisés | `Hotel.Tests/` | Projet xUnit et matrice de traçabilité V6 présents; exécution globale réservée à T12. |
| Installation et configuration | `README.md` | Prérequis, lancement, MySQL, SMTP et protections locales. |
| Parcours de démonstration | `GUIDE-DEMONSTRATION.md` | Scénarios Admin et client, précautions de démonstration. |
| Architecture et limites | `RAPPORT-TECHNIQUE.md` | Architecture, modèle de données, sécurité et limites de validation. |
| Guide utilisateur et conformité | `GUIDE-FONCTIONNALITES-ET-OUTILS.md` | Parcours des écrans, fonctions existantes, outils techniques et comparaison V6. |
| Traçabilité des exigences | `Hotel.Tests/MATRICE-TESTS.md` | État de couverture et vérifications restantes. |
| Plan de régression finale | `T12-CHECKLIST-REGRESSION.md` | Ordre des contrôles, garde-fous et tableau de résultats; aucun test n’est marqué exécuté par avance. |

## Vérifications établies

- Le **11 décembre 2026**, après l’ajout des outils demandés par V6, `dotnet build HotelReservation.sln --no-restore` a compilé les quatre projets avec **0 erreur et 0 avertissement**.
- Ce build n’exécute pas les tests xUnit ni les parcours fonctionnels. Lors du contrôle final du 11 décembre, chacun des projets et le build solution séquentiel (`--maxcpucount:1`) compilent avec 0 erreur et 0 avertissement. La commande demandée sans option parallèle retourne code 1 sans diagnostic MSBuild exploitable au stade de résolution des références WPF. L’instance de test a été fermée avant le build final; le verrou n’est plus actif.
- La suite automatisée a été relancée le 11 décembre : **35 tests réussis, 0 échec, 0 ignoré**, code de sortie 0, sur `HotelReservationDB_Test` après autorisation d’accès au service MySQL local.
- Le contrôle PDF/QR ciblé confirme l’en-tête PDF et la présence d’une image incorporée; la suite complète après cette assertion reste à **35/35**. Le décodage du QR et l’ouverture manuelle du bon restent des contrôles de soutenance.
- Les envois SMTP réels ne sont pas certifiés; ils exigent une boîte de test dédiée et une configuration locale.
- Le dépôt Git local ne suit pas `appsettings.Local.json` ni `work/`. Les fichiers de configuration locaux et les journaux ne font pas partie des livrables.
- Un commit local de préparation existe. Le remote local `origin` pointe vers le dépôt GitHub privé `NourElHoudaGamran/HotelReservation`; le dépôt distant est encore vide et aucun contenu n’y a été publié.

## À terminer avant le dépôt final

- Terminer les parcours manuels et SMTP isolé à T12, puis reporter les résultats réels dans la matrice et le rapport.
- Compléter les vérifications SMTP/PDF/QR et les scénarios Admin/Web qui restent non validés.
- Le dépôt privé `https://github.com/NourElHoudaGamran/HotelReservation` est créé et renommé. Contrôler une dernière fois les fichiers inclus avant toute publication des sources.
- Préparer les captures et données fictives de soutenance sans exposer de secrets ni de données personnelles.
- Vérifier auprès de l’établissement les livrables académiques exigés (rapport, présentation, captures ou archive) avant la remise.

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
