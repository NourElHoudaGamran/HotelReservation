CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
    `MigrationId` varchar(150) CHARACTER SET utf8mb4 NOT NULL,
    `ProductVersion` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK___EFMigrationsHistory` PRIMARY KEY (`MigrationId`)
) CHARACTER SET=utf8mb4;

START TRANSACTION;
ALTER DATABASE CHARACTER SET utf8mb4;

CREATE TABLE `TypesChambre` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Nom` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
    `Description` varchar(2000) CHARACTER SET utf8mb4 NULL,
    `Capacite` int NOT NULL,
    `TarifParNuit` decimal(10,2) NOT NULL,
    CONSTRAINT `PK_TypesChambre` PRIMARY KEY (`Id`),
    CONSTRAINT `CK_TypesChambre_Capacite` CHECK (`Capacite` > 0),
    CONSTRAINT `CK_TypesChambre_Tarif` CHECK (`TarifParNuit` >= 0)
) CHARACTER SET=utf8mb4;

CREATE TABLE `Utilisateurs` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Nom` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
    `Prenom` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
    `Email` varchar(254) CHARACTER SET utf8mb4 NOT NULL,
    `MotDePasseHash` varchar(255) CHARACTER SET utf8mb4 NULL,
    `Role` varchar(20) CHARACTER SET utf8mb4 NOT NULL,
    `Actif` tinyint(1) NOT NULL,
    `DateCreation` datetime(6) NOT NULL,
    CONSTRAINT `PK_Utilisateurs` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `Chambres` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Numero` varchar(10) CHARACTER SET utf8mb4 NOT NULL,
    `Etage` int NOT NULL,
    `Etat` varchar(20) CHARACTER SET utf8mb4 NOT NULL,
    `TypeChambreId` int NOT NULL,
    CONSTRAINT `PK_Chambres` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Chambres_TypesChambre_TypeChambreId` FOREIGN KEY (`TypeChambreId`) REFERENCES `TypesChambre` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

CREATE TABLE `ImagesChambre` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `ContenuImage` mediumblob NOT NULL,
    `NomFichier` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `EstImagePrincipale` tinyint(1) NOT NULL,
    `TypeChambreId` int NOT NULL,
    CONSTRAINT `PK_ImagesChambre` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_ImagesChambre_TypesChambre_TypeChambreId` FOREIGN KEY (`TypeChambreId`) REFERENCES `TypesChambre` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE `Clients` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `UtilisateurId` int NOT NULL,
    `Telephone` varchar(30) CHARACTER SET utf8mb4 NULL,
    `NumeroPieceIdentite` varchar(50) CHARACTER SET utf8mb4 NULL,
    `DateCreation` datetime(6) NOT NULL,
    CONSTRAINT `PK_Clients` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Clients_Utilisateurs_UtilisateurId` FOREIGN KEY (`UtilisateurId`) REFERENCES `Utilisateurs` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

CREATE TABLE `Reservations` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Code` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
    `ClientId` int NOT NULL,
    `ChambreId` int NOT NULL,
    `DateArrivee` date NOT NULL,
    `DateDepart` date NOT NULL,
    `NombrePersonnes` int NOT NULL,
    `PrixTotal` decimal(10,2) NOT NULL,
    `Statut` varchar(20) CHARACTER SET utf8mb4 NOT NULL,
    `DateCreation` datetime(6) NOT NULL,
    `CreeParUtilisateurId` int NOT NULL,
    CONSTRAINT `PK_Reservations` PRIMARY KEY (`Id`),
    CONSTRAINT `CK_Reservations_Dates` CHECK (`DateDepart` > `DateArrivee`),
    CONSTRAINT `CK_Reservations_Personnes` CHECK (`NombrePersonnes` > 0),
    CONSTRAINT `CK_Reservations_PrixTotal` CHECK (`PrixTotal` >= 0),
    CONSTRAINT `FK_Reservations_Chambres_ChambreId` FOREIGN KEY (`ChambreId`) REFERENCES `Chambres` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Reservations_Clients_ClientId` FOREIGN KEY (`ClientId`) REFERENCES `Clients` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Reservations_Utilisateurs_CreeParUtilisateurId` FOREIGN KEY (`CreeParUtilisateurId`) REFERENCES `Utilisateurs` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

CREATE TABLE `Paiements` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `ReservationId` int NOT NULL,
    `Montant` decimal(10,2) NOT NULL,
    `ModePaiement` varchar(20) CHARACTER SET utf8mb4 NOT NULL,
    `DatePaiement` datetime(6) NOT NULL,
    `EnregistreParUtilisateurId` int NOT NULL,
    CONSTRAINT `PK_Paiements` PRIMARY KEY (`Id`),
    CONSTRAINT `CK_Paiements_Montant` CHECK (`Montant` > 0),
    CONSTRAINT `FK_Paiements_Reservations_ReservationId` FOREIGN KEY (`ReservationId`) REFERENCES `Reservations` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Paiements_Utilisateurs_EnregistreParUtilisateurId` FOREIGN KEY (`EnregistreParUtilisateurId`) REFERENCES `Utilisateurs` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

CREATE INDEX `IX_Chambres_Etage` ON `Chambres` (`Etage`);

CREATE INDEX `IX_Chambres_Etat` ON `Chambres` (`Etat`);

CREATE INDEX `IX_Chambres_TypeChambreId` ON `Chambres` (`TypeChambreId`);

CREATE UNIQUE INDEX `UX_Chambres_Numero` ON `Chambres` (`Numero`);

CREATE INDEX `IX_Clients_Telephone` ON `Clients` (`Telephone`);

CREATE UNIQUE INDEX `UX_Clients_UtilisateurId` ON `Clients` (`UtilisateurId`);

CREATE INDEX `IX_ImagesChambre_Type_Principale` ON `ImagesChambre` (`TypeChambreId`, `EstImagePrincipale`);

CREATE INDEX `IX_Paiements_DatePaiement` ON `Paiements` (`DatePaiement`);

CREATE INDEX `IX_Paiements_EnregistreParUtilisateurId` ON `Paiements` (`EnregistreParUtilisateurId`);

CREATE INDEX `IX_Paiements_ReservationId` ON `Paiements` (`ReservationId`);

CREATE INDEX `IX_Reservations_Chambre_Statut_Dates` ON `Reservations` (`ChambreId`, `Statut`, `DateArrivee`, `DateDepart`);

CREATE INDEX `IX_Reservations_ClientId` ON `Reservations` (`ClientId`);

CREATE INDEX `IX_Reservations_CreeParUtilisateurId` ON `Reservations` (`CreeParUtilisateurId`);

CREATE INDEX `IX_Reservations_DateArrivee` ON `Reservations` (`DateArrivee`);

CREATE INDEX `IX_Reservations_DateDepart` ON `Reservations` (`DateDepart`);

CREATE INDEX `IX_Reservations_Statut` ON `Reservations` (`Statut`);

CREATE UNIQUE INDEX `UX_Reservations_Code` ON `Reservations` (`Code`);

CREATE INDEX `IX_TypesChambre_Nom` ON `TypesChambre` (`Nom`);

CREATE INDEX `IX_Utilisateurs_Role` ON `Utilisateurs` (`Role`);

CREATE UNIQUE INDEX `UX_Utilisateurs_Email` ON `Utilisateurs` (`Email`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261205181608_InitialCreate', '9.0.0');

COMMIT;

