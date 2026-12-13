# T12 — Checklist de régression finale et de soutenance

> Les résultats ci-dessous retracent les essais antérieurs. Le bilan de clôture et les confirmations finales sont dans RAPPORT-TECHNIQUE.md et Hotel.Tests/MATRICE-TESTS.md.

Cette checklist suit la campagne finale. **Mise à jour du 13 décembre 2026 :** le build Release passe (4 projets, 0 erreur/avertissement) et les tests Release donnent 35/35. Au nouvel essai, la commande de solution Debug retourne le code 1 sans diagnostic MSBuild (0 erreur et 0 avertissement affichés). Les builds Debug de `Hotel.Data`, `Hotel.Admin` et `Hotel.Tests` réussissent à 0/0; `Hotel.Web` échoue avec 2 erreurs MSB3027/MSB3021 et 10 avertissements MSB3026 car `Hotel.Web/bin/Debug/net10.0/Hotel.Data.dll` est toujours verrouillé par un processus. L’identité de ce processus n’a pas pu être récupérée via CIM; aucun processus n’a été arrêté de force. Les services CSV/XLSX import/export ont passé 10 assertions sur la base de test, dans une transaction annulée; les dialogues WPF restent à parcourir. Le décodage QR indépendant a réussi; SMTP réel non exécuté.

## 1. Garde-fous avant les tests

- [ ] Confirmer que `HotelReservationDB_Test` existe et contient le schéma nécessaire.
- [ ] Vérifier la cible de chaque connexion d’écriture avec `SELECT DATABASE();`; elle doit retourner exactement `HotelReservationDB_Test`.
- [ ] Vérifier que la configuration locale et les variables de processus de test ne pointent pas vers `HotelReservationDB`.
- [ ] Ne pas modifier ni réinitialiser la base principale pendant la campagne.
- [ ] Garder les fichiers locaux, journaux, exports, captures contenant des informations personnelles et `work/` hors du dépôt.
- [ ] Utiliser des comptes et données fictifs. Ne jamais copier les mots de passe dans le rapport ou les captures.
- [ ] Noter le commit testé, le SDK, la version MySQL, la date et la configuration d’exécution sans inclure de secret.

## 2. Compilation et tests automatisés

Depuis le dossier contenant `HotelReservation.sln` :

```powershell
dotnet build HotelReservation.sln --no-restore --maxcpucount:1
dotnet test Hotel.Tests/Hotel.Tests.csproj --no-build --logger "trx;LogFileName=T12-tests.trx"
```

Exécuter les tests MySQL uniquement après le contrôle de base cible ci-dessus. La suite doit utiliser `HotelReservationDB_Test`; ses fixtures sont limitées à des identifiants créés par chaque test. Ne pas lancer de migration ni modifier les tests pour contourner un échec. Pour chaque commande, consigner le code de sortie, le nombre de tests réussis/échoués/ignorés et le message d’erreur utile, sans données sensibles.

### Résultats automatisés — 10 décembre 2026

- `dotnet test Hotel.Tests/Hotel.Tests.csproj --no-build --logger "console;verbosity=minimal"` : code de sortie **0**, **29 réussis**, **0 échoué**, **0 ignoré**, durée **17 s**.
- Après le premier ajout SMTP/logs, le groupe ciblé a réussi avec **5 réussis, 0 échec** et la suite complète avec **34 réussis, 0 échec, 0 ignoré**.
- Après ajout du puits SMTP local, les **6 tests ciblés T09** ont réussi; le dernier build a réussi avec **0 erreur, 0 avertissement**, puis la suite complète a réussi avec **35 réussis, 0 échec, 0 ignoré**, code de sortie **0**, durée **9 s**.
- La fixture d’intégration force `HotelReservationDB_Test`; elle vérifie `SELECT DATABASE()` et interrompt l’écriture si la base active n’est pas la base de test. Aucun test ne cible `HotelReservationDB`.
- `dotnet build HotelReservation.sln --no-restore` le 11 décembre après l’intégration CsvHelper/Serilog/OxyPlot et l’ajout du message d’absence de résultat : build réussi pour les quatre projets, **0 erreur**, **0 avertissement**.
- Le 11 décembre, après les changements listés ci-dessus, `dotnet test Hotel.Tests/Hotel.Tests.csproj --no-restore --logger "console;verbosity=minimal"` a réussi : **35 réussis, 0 échoué, 0 ignoré**, code de sortie **0**, durée **13 s**. La fixture force `HotelReservationDB_Test`, vérifie `SELECT DATABASE()` avant les écritures et limite le nettoyage aux identifiants créés par les tests.
- Confirmation de clôture le 11 décembre : la même commande a été relancée avec accès au service MySQL local et a réussi : **35 réussis, 0 échoué, 0 ignoré**, code de sortie **0**, durée **7 s**. Un premier lancement dans le sandbox a expiré sur l’accès local MySQL avant les écritures; il n'est pas compté comme réussite.
- Le test `ReservationPdf_IsGeneratedForOwnerAndDeniedToAnotherUser` vérifie que le document est un PDF et contient l’image du QR. En complément, un décodeur ZXing.Net indépendant a lu le QR du PDF généré pour la réservation de test et obtenu exactement le code attendu. Traitement local; aucun PDF ni donnée client n’a quitté l’ordinateur.
- Contrôle final du formulaire de réservation : après correction, un bouton GET « Vérifier la disponibilité et le tarif » recalcule le devis; toute modification date/voyageurs désactive la confirmation jusqu’à une nouvelle vérification valide. La requête GET ne contient pas de jeton antifalsification; le formulaire de confirmation POST le conserve. Console navigateur : **0 erreur** pendant le contrôle. Le parcours client a créé une réservation fictive dans `HotelReservationDB_Test` (Confort, 3 personnes, une nuit, 150 MAD); aucune notification email n’a été envoyée. La suite a ensuite réussi avec **35/35**, et le build séquentiel complet avec 0 erreur/0 avertissement. Le nouveau message distinctif PDF/email est compilé mais n’a pas été revérifié sur une seconde réservation.
- Contrôle final : après fermeture de l’instance Admin lancée pour les tests, les builds individuels `Hotel.Admin`, `Hotel.Web` et `Hotel.Tests` réussissent à 0 erreur/0 avertissement. `dotnet build HotelReservation.sln --no-restore --maxcpucount:1` réussit sur les quatre projets à 0 erreur/0 avertissement. La commande exacte sans `--maxcpucount:1` retourne encore le code 1 au stade `_GetProjectReferenceTargetFrameworkProperties` de `Hotel.Admin`, sans diagnostic MSBuild affiché; ce comportement reste à investiguer, mais le code des quatre projets compile individuellement.
- Le build séquentiel final après le contrôle PDF/QR a réussi sur les quatre projets : **0 erreur**, **0 avertissement**. L’application Web a été lancée sur la base de test et le message de résultat vide a été vérifié visuellement en affichage mobile. La connexion Admin Test et l’affichage du tableau de bord ont été confirmés par l’utilisateur et observés dans l’arbre d’accessibilité; ces vérifications ne couvrent pas les parcours fonctionnels complets sur les binaires finaux.
- Le test SMTP utilise un serveur factice sur 127.0.0.1, vérifie l’objet et la pièce jointe PDF, et n’envoie aucun email externe. Il ne valide pas un relais réel, TLS, l’annulation SMTP ni les erreurs d’un relais réel. Le QR a depuis été décodé indépendamment comme indiqué ci-dessus.

## Confirmations visuelles antérieures

Les éléments suivants ont été confirmés par l’utilisateur pendant T04-C, T05 et T08; ils ne sont pas présentés comme réexécutés sur les binaires de cette campagne : tri/recherche/filtres dans les grilles Admin, affichage des montants en MAD après les corrections, écrans de réservations/paiements/historiques/images, parcours de changement de mot de passe Admin, catalogue Web, détails avec deux photos, recherche de disponibilité et formulaire d’inscription. Les cases de la section suivante restent décochées tant qu’un contrôle correspondant n’a pas été refait et observé à T12.

## 3. Parcours fonctionnels Admin

- [ ] Connexion, refus d’identifiants incorrects, déconnexion et reconnexion.
- [ ] Comptes de l’équipe : création/édition/activation selon les rôles; recherche, filtres, tris dans les deux sens et pagination.
- [ ] Clients : recherche, filtre, tri, pagination, profil et historique.
- [ ] Types de chambres et images : tarifs en MAD, ajout d’images fictives, affichage et image principale.
- [ ] Chambres : association au type, état, recherche/tri et règles de maintenance.
- [ ] Disponibilités : dates valides/invalides, capacité, résultats et tri.
- [ ] Réservations : création, prix figé, dates, transitions d’état, filtres, recherche, tri et historique.
- [ ] Paiements : partiel, complet, dépassement refusé, solde exact et historique; montants affichés en MAD.
- [ ] Tableau de bord : occupation, recettes, statuts, arrivées/départs et soldes dus cohérents avec les fixtures.
- [ ] Import/export : fichiers fictifs, lignes acceptées/refusées, contenu CSV/XLSX et absence de formule active.
- [ ] Changement personnel du mot de passe : validations négatives et changement accepté; ne pas conserver les mots de passe dans les résultats.

## 4. Parcours fonctionnels Web

- [ ] Catalogue, détails, photos et tarifs en MAD.
- [ ] Recherche par période/capacité, périodes invalides, absence de disponibilité et pagination.
- [ ] Inscription/activation d’un client fictif, connexion, profil et changement du mot de passe.
- [ ] Réservation client avec validation des dates, capacité, disponibilité et montant.
- [ ] Historique limité au client connecté, téléchargement de son PDF, refus d’accès au PDF d’un autre client et annulation autorisée.
- [ ] Contrôler les formulaires, messages français, navigation clavier, tailles bureau/mobile et absence de débordement horizontal.

## 5. PDF, QR Code, SMTP et journaux

- [ ] Générer un bon PDF fictif, vérifier ses données, la devise MAD, son ouverture et la présence du QR Code.
- [ ] Décoder le QR Code avec un lecteur local et confirmer que le code correspond à la réservation fictive.
- [ ] Tester le SMTP avec un relais et une boîte de test dédiés ou un puits SMTP local. Vérifier configuration invalide, TLS, confirmation avec PDF, annulation, indisponibilité du relais et retour d’erreur visible.
- [ ] Ne jamais utiliser une adresse de client réel ni envoyer de courriel réel pendant la soutenance.
- [ ] Inspecter les journaux générés : présence des événements utiles, absence de mots de passe/jetons/chaînes de connexion et absence de secret dans les exceptions.
- [ ] Si aucun relais/puits SMTP isolé n’est disponible, marquer le test SMTP **non exécuté** au lieu de le simuler.

## 6. Livraison et soutenance

- [ ] Recompiler la solution après les éventuelles corrections et rejouer la suite automatisée.
- [ ] Vérifier `git status`, les fichiers ignorés et le contenu exact de l’archive ou du dépôt distant.
- [ ] Vérifier que `appsettings.Local.json`, `work/`, les journaux, dumps, exports et données sensibles ne sont ni suivis ni publiés.
- [ ] Publier seulement après vérification du dépôt GitHub cible, de sa visibilité et de l’accès de l’équipe.
- [ ] Préparer le jeu de démonstration fictif, les captures anonymisées et les explications des règles métier.
- [ ] Reporter tous les résultats observés dans `Hotel.Tests/MATRICE-TESTS.md` et `RAPPORT-TECHNIQUE.md`; conserver les anomalies ouvertes avec leur impact.

## 7. Rapport de résultat à compléter

| Contrôle | Résultat observé | Preuve / référence | Anomalies |
|---|---|---|---|
| Base de test et garde-fous | Tests limités à `HotelReservationDB_Test`; la fixture vérifie le nom avant écriture. Aucune opération de test sur `HotelReservationDB`. | `Hotel.Tests/Integration/MySqlTestDatabase.cs`; sortie des tests du 11/12 | La base principale n’a pas été modifiée par cette campagne |
| Build final | Release : quatre projets, code 0, 0 erreur/avertissement. Debug solution : code 1 sans diagnostics affichés; builds Data/Admin/Tests individuels passent, Web échoue à copier Hotel.Data.dll verrouillée (2 erreurs, 10 avertissements). | Sorties `dotnet build` du 13/12 | Identifier puis libérer normalement le processus tenant la DLL; relancer Debug |
| Tests automatisés | 35 réussis le 13/12/2026, 0 échoué, 0 ignoré; code 0, 6 s, y compris le contrôle local-only d’activation | Sortie de `dotnet test Hotel.Tests/Hotel.Tests.csproj --no-restore` | Les cas manuels/externes listés ci-dessous restent à faire |
| Parcours Admin | Connexion au compte Admin Test confirmée par l’utilisateur; l’arbre d’accessibilité de l’instance de test affichait le tableau de bord, les recettes en MAD, les réservations dues et la grille des comptes. L’instance a été fermée ensuite pour libérer les DLL. | Confirmation utilisateur et lecture UI du 11/12; sortie de session locale | Les parcours fonctionnels complets Admin doivent encore être repris à T12 sur les binaires finaux |
| Parcours Web | Connexion client et création d’une réservation fictive vérifiées sur `HotelReservationDB_Test`; Confort, 3 personnes, une nuit, total 150 MAD. Le contrôle du devis après modification des voyageurs fonctionne; le GET n’expose pas le jeton antifalsification. Le catalogue/détails et la recherche publique avaient été vérifiés auparavant. | Écran Mes réservations et formulaire après recompilation; build et tests du 11/12 | Profil, changement de mot de passe, téléchargement PDF par le client, annulation, responsive complet et console navigateur restent à valider; le message email/PDF corrigé nécessite un nouveau contrôle visuel |
| PDF et QR | Test d’intégration vérifie le PDF, l’accès propriétaire et l’image du QR; décodage indépendant du PDF généré retournant exactement le code de réservation. | `ReservationPdf_IsGeneratedForOwnerAndDeniedToAnotherUser`; harness local isolé `work/T12QrCheck` | Envoi SMTP réel avec PDF non testé; aucune donnée client envoyée à un service externe |
| SMTP isolé | Puits local couvert par test unitaire; aucun courriel externe envoyé | `Hotel.Tests/Unit/EmailAndLoggingSafetyTests.cs`; matrice T07 | Relais réel/TLS/erreurs transport non testés |
| Journaux et secrets | Config Serilog et masquage couverts au code/tests; aucun fichier journal trouvé après le parcours Web client (connexion, réservation, PDF) dans le dossier attendu | `Hotel.Data/Logging/HotelLogging.cs`; test sécurité; contrôle local après usage réel | La génération runtime des fichiers et la rotation restent à diagnostiquer; aucun contenu de journal à inspecter |
| Dépôt/livrables | Branche `master` publiée; cette mise à jour documentaire est incluse dans la publication finale | `git ls-remote origin refs/heads/master`; index de livrables | Relecture académique et archive si l’établissement l’exige |

**Décision de clôture :** T12 reste partielle : SMTP réel et emails de bout en bout, dialogues WPF d’import/export et build Debug sont non validés. Release, 35 tests, 10 assertions de service import/export, le décodage QR indépendant et la publication GitHub sont confirmés. L’arrêt normal de Hotel.Web reste nécessaire avant un nouvel essai Debug. Un build réussi ne vaut pas validation fonctionnelle.
