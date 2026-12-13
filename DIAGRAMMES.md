# Diagrammes de l’application 4AURAS

Ces diagrammes résument le modèle présent dans les entités EF Core et deux parcours métier existants. Les noms techniques restent ceux du code source.

## Diagramme de classes du modèle

```mermaid
classDiagram
    class Utilisateur {
        int Id
        string Nom
        string Prenom
        string Email
        string MotDePasseHash
        RoleUtilisateur Role
        bool Actif
    }
    class Client {
        int Id
        int UtilisateurId
        string Telephone
        string NumeroPieceIdentite
    }
    class TypeChambre {
        int Id
        string Nom
        string Description
        int Capacite
        decimal TarifParNuit
    }
    class ImageChambre {
        int Id
        byte[] ContenuImage
        string NomFichier
        bool EstImagePrincipale
    }
    class Chambre {
        int Id
        string Numero
        int Etage
        EtatChambre Etat
    }
    class Reservation {
        int Id
        string Code
        DateOnly DateArrivee
        DateOnly DateDepart
        int NombrePersonnes
        decimal PrixTotal
        StatutReservation Statut
    }
    class Paiement {
        int Id
        decimal Montant
        ModePaiement ModePaiement
        DateTime DatePaiement
    }
    Utilisateur "1" --> "0..1" Client : profil
    TypeChambre "1" --> "0..*" Chambre : classe
    TypeChambre "1" --> "0..*" ImageChambre : illustre
    Client "1" --> "0..*" Reservation : effectue
    Chambre "1" --> "0..*" Reservation : concerne
    Utilisateur "1" --> "0..*" Reservation : cree
    Reservation "1" --> "0..*" Paiement : recoit
    Utilisateur "1" --> "0..*" Paiement : enregistre
```

## Séquence de réservation Web

```mermaid
sequenceDiagram
    actor Client
    participant MVC as CatalogController
    participant Service as ReservationManagementService
    participant DB as HotelDbContext/MySQL
    Client->>MVC: Vérifier dates, capacité et tarif
    MVC->>Service: GetQuoteAsync / FindAvailableTypesPageAsync
    Service->>DB: Lire types, chambres et réservations
    DB-->>Service: Résultats disponibles
    Service-->>MVC: Devis et choix de chambre
    MVC-->>Client: Afficher le prix en MAD
    Client->>MVC: Confirmer la réservation
    MVC->>Service: CreateAsync
    Service->>DB: Revalider disponibilité, enregistrer réservation
    DB-->>Service: Réservation persistée
    Service-->>MVC: Code et total
    MVC-->>Client: Confirmation et accès au bon PDF/QR
```

## Séquence de paiement au back-office

```mermaid
sequenceDiagram
    actor Admin
    participant UI as Hotel.Admin (MVVM)
    participant Service as PaymentManagementService
    participant DB as HotelDbContext/MySQL
    Admin->>UI: Sélectionner réservation et saisir montant
    UI->>Service: AddPaymentAsync
    Service->>DB: Vérifier solde et enregistrer paiement
    DB-->>Service: Paiement persisté
    Service-->>UI: Total payé et reste dû
    UI->>Service: GetHistoryPageAsync
    Service->>DB: Lire historique de paiement
    DB-->>Service: Paiements liés à la réservation
    Service-->>UI: Historique et soldes en MAD
    UI-->>Admin: Afficher résultat
```
