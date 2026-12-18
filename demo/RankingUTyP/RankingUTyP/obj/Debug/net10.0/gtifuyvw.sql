CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
    `MigrationId` varchar(150) NOT NULL,
    `ProductVersion` varchar(32) NOT NULL,
    PRIMARY KEY (`MigrationId`)
);

START TRANSACTION;
CREATE TABLE `Disciplinas` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Nombre` longtext NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `Ediciones` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Nombre` longtext NOT NULL,
    `Anio` int NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `Universidades` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Nombre` longtext NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `ResultadosEncuentro` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `EdicionId` int NOT NULL,
    `DisciplinaId` int NOT NULL,
    `UniversidadId` int NOT NULL,
    `Posicion` int NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_ResultadosEncuentro_Posicion` CHECK (Posicion > 0),
    CONSTRAINT `FK_ResultadosEncuentro_Disciplinas_DisciplinaId` FOREIGN KEY (`DisciplinaId`) REFERENCES `Disciplinas` (`Id`),
    CONSTRAINT `FK_ResultadosEncuentro_Ediciones_EdicionId` FOREIGN KEY (`EdicionId`) REFERENCES `Ediciones` (`Id`),
    CONSTRAINT `FK_ResultadosEncuentro_Universidades_UniversidadId` FOREIGN KEY (`UniversidadId`) REFERENCES `Universidades` (`Id`)
);

CREATE INDEX `IX_ResultadosEncuentro_DisciplinaId` ON `ResultadosEncuentro` (`DisciplinaId`);

CREATE UNIQUE INDEX `IX_ResultadosEncuentro_EdicionId_DisciplinaId_UniversidadId` ON `ResultadosEncuentro` (`EdicionId`, `DisciplinaId`, `UniversidadId`);

CREATE INDEX `IX_ResultadosEncuentro_UniversidadId` ON `ResultadosEncuentro` (`UniversidadId`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261216194230_CreacionInicial', '10.0.14');

COMMIT;

