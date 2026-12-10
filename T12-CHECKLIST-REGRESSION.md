# T12 — Checklist de régression finale et de soutenance

Cette checklist prépare et suit la campagne finale. La suite automatisée a maintenant été exécutée; les parcours manuels, la vérification SMTP isolée et la clôture de livraison restent à effectuer. Reporter les résultats observés, y compris les échecs, avant de conclure.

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
dotnet build HotelReservation.sln --no-restore
dotnet test Hotel.Tests/Hotel.Tests.csproj --no-build --logger "trx;LogFileName=T12-tests.trx"
```

Exécuter les tests MySQL uniquement après le contrôle de base cible ci-dessus. La suite doit utiliser `HotelReservationDB_Test`; ses fixtures sont limitées à des identifiants créés par chaque test. Ne pas lancer de migration ni modifier les tests pour contourner un échec. Pour chaque commande, consigner le code de sortie, le nombre de tests réussis/échoués/ignorés et le message d’erreur utile, sans données sensibles.

### Résultats automatisés — 10 décembre 2026

- `dotnet test Hotel.Tests/Hotel.Tests.csproj --no-build --logger "console;verbosity=minimal"` : code de sortie **0**, **29 réussis**, **0 échoué**, **0 ignoré**, durée **17 s**.
- Après le premier ajout SMTP/logs, le groupe ciblé a réussi avec **5 réussis, 0 échec** et la suite complète avec **34 réussis, 0 échec, 0 ignoré**.
- Après ajout du puits SMTP local, les **6 tests ciblés T09** ont réussi; le dernier build a réussi avec **0 erreur, 0 avertissement**, puis la suite complète a réussi avec **35 réussis, 0 échec, 0 ignoré**, code de sortie **0**, durée **9 s**.
- La fixture d’intégration force `HotelReservationDB_Test`; elle vérifie `SELECT DATABASE()` et interrompt l’écriture si la base active n’est pas la base de test. Aucun test ne cible `HotelReservationDB`.
- `dotnet build HotelReservation.sln --no-restore` après le correctif SMTP : build final réussi pour les quatre projets, **0 erreur**, **0 avertissement**. Un essai antérieur a échoué à cause du verrou du processus de démonstration PID 17200; après son arrêt, le build a réussi.
- Le test SMTP utilise un serveur factice sur 127.0.0.1, vérifie l’objet et la pièce jointe PDF, et n’envoie aucun email externe. Il ne valide pas un relais réel, TLS, l’annulation SMTP, les écrans manuels, le décodage externe du QR code ni la publication GitHub.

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
| Base de test et garde-fous | À compléter | À compléter | À compléter |
| Build final | À compléter | À compléter | À compléter |
| Tests automatisés | 35 réussis, 0 échoué, 0 ignoré; code 0 | Sortie VSTest du 10/12/2026 | Aucun échec observé |
| Parcours Admin | À compléter | À compléter | À compléter |
| Parcours Web | À compléter | À compléter | À compléter |
| PDF et QR | À compléter | À compléter | À compléter |
| SMTP isolé | À compléter | À compléter | À compléter |
| Journaux et secrets | À compléter | À compléter | À compléter |
| Dépôt/livrables | À compléter | Commit / URL / archive | À compléter |

**Décision de clôture :** T12 reste ouverte tant que les contrôles applicables ne sont pas exécutés et documentés. Un build réussi ne vaut pas validation fonctionnelle.
