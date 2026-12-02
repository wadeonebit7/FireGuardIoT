-- FireGuard IoT - esquema inicial MySQL 8
-- El contenedor oficial selecciona MYSQL_DATABASE antes de ejecutar este archivo.
-- Solo se ejecuta al crear un volumen de datos vacío.

ALTER DATABASE CHARACTER SET utf8mb4;

CREATE TABLE `AspNetRoles` (
    `Id` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `Name` varchar(256) CHARACTER SET utf8mb4 NULL,
    `NormalizedName` varchar(256) CHARACTER SET utf8mb4 NULL,
    `ConcurrencyStamp` longtext CHARACTER SET utf8mb4 NULL,
    CONSTRAINT `PK_AspNetRoles` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `AspNetUsers` (
    `Id` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `DisplayName` varchar(80) CHARACTER SET utf8mb4 NOT NULL,
    `UserName` varchar(256) CHARACTER SET utf8mb4 NULL,
    `NormalizedUserName` varchar(256) CHARACTER SET utf8mb4 NULL,
    `Email` varchar(256) CHARACTER SET utf8mb4 NULL,
    `NormalizedEmail` varchar(256) CHARACTER SET utf8mb4 NULL,
    `EmailConfirmed` tinyint(1) NOT NULL,
    `PasswordHash` longtext CHARACTER SET utf8mb4 NULL,
    `SecurityStamp` longtext CHARACTER SET utf8mb4 NULL,
    `ConcurrencyStamp` longtext CHARACTER SET utf8mb4 NULL,
    `PhoneNumber` longtext CHARACTER SET utf8mb4 NULL,
    `PhoneNumberConfirmed` tinyint(1) NOT NULL,
    `TwoFactorEnabled` tinyint(1) NOT NULL,
    `LockoutEnd` datetime(6) NULL,
    `LockoutEnabled` tinyint(1) NOT NULL,
    `AccessFailedCount` int NOT NULL,
    CONSTRAINT `PK_AspNetUsers` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `AuditLogs` (
    `Id` bigint NOT NULL AUTO_INCREMENT,
    `OccurredAtUtc` datetime(6) NOT NULL,
    `Actor` varchar(160) CHARACTER SET utf8mb4 NOT NULL,
    `Action` varchar(80) CHARACTER SET utf8mb4 NOT NULL,
    `DeviceId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
    `Detail` varchar(500) CHARACTER SET utf8mb4 NOT NULL,
    `CommandId` varchar(64) CHARACTER SET utf8mb4 NULL,
    CONSTRAINT `PK_AuditLogs` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `ControlConfigurations` (
    `Id` bigint NOT NULL AUTO_INCREMENT,
    `DeviceId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
    `PumpMode` int NOT NULL,
    `TemperatureSimulationEnabled` tinyint(1) NOT NULL,
    `SimulatedTemperatureC` double NOT NULL,
    `SmokeSimulationEnabled` tinyint(1) NOT NULL,
    `SimulatedSmokeAdc` int NOT NULL,
    `TemperatureThresholdC` double NOT NULL,
    `SmokeThresholdAdc` int NOT NULL,
    `WaterLowThresholdAdc` int NOT NULL,
    `WaterEmptyAdc` int NOT NULL,
    `WaterFullAdc` int NOT NULL,
    `UpdatedAtUtc` datetime(6) NOT NULL,
    CONSTRAINT `PK_ControlConfigurations` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `DeviceCommands` (
    `Id` bigint NOT NULL AUTO_INCREMENT,
    `CommandId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
    `DeviceId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
    `IssuedAtUtc` datetime(6) NOT NULL,
    `ExpiresAtUtc` datetime(6) NOT NULL,
    `Kind` varchar(40) CHARACTER SET utf8mb4 NOT NULL,
    `PayloadJson` longtext CHARACTER SET utf8mb4 NOT NULL,
    `AcknowledgedAtUtc` datetime(6) NULL,
    `Status` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK_DeviceCommands` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `DeviceStates` (
    `Id` bigint NOT NULL AUTO_INCREMENT,
    `DeviceId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
    `BootId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
    `Sequence` bigint unsigned NOT NULL,
    `ReceivedAtUtc` datetime(6) NOT NULL,
    `RawTemperatureC` double NULL,
    `EffectiveTemperatureC` double NULL,
    `HumidityPercent` double NULL,
    `RawSmokeAdc` int NOT NULL,
    `EffectiveSmokeAdc` int NOT NULL,
    `RawWaterAdc` int NOT NULL,
    `WaterPercent` double NOT NULL,
    `TemperatureSimulated` tinyint(1) NOT NULL,
    `SmokeSimulated` tinyint(1) NOT NULL,
    `DhtValid` tinyint(1) NOT NULL,
    `SmokeReady` tinyint(1) NOT NULL,
    `Emergency` tinyint(1) NOT NULL,
    `PumpOn` tinyint(1) NOT NULL,
    `AlarmOn` tinyint(1) NOT NULL,
    `WaterLow` tinyint(1) NOT NULL,
    `RssiDbm` int NOT NULL,
    `UptimeMs` bigint unsigned NOT NULL,
    `FirmwareVersion` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
    `PumpMode` varchar(40) CHARACTER SET utf8mb4 NOT NULL,
    `LastCommandId` varchar(64) CHARACTER SET utf8mb4 NULL,
    CONSTRAINT `PK_DeviceStates` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `Events` (
    `Id` bigint NOT NULL AUTO_INCREMENT,
    `DeviceId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
    `OccurredAtUtc` datetime(6) NOT NULL,
    `Type` varchar(40) CHARACTER SET utf8mb4 NOT NULL,
    `Severity` varchar(20) CHARACTER SET utf8mb4 NOT NULL,
    `Message` varchar(500) CHARACTER SET utf8mb4 NOT NULL,
    `MetadataJson` longtext CHARACTER SET utf8mb4 NULL,
    CONSTRAINT `PK_Events` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `TelemetryBuckets` (
    `Id` bigint NOT NULL AUTO_INCREMENT,
    `DeviceId` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
    `BucketStartUtc` datetime(6) NOT NULL,
    `SampleCount` int NOT NULL,
    `TemperatureMin` double NULL,
    `TemperatureMax` double NULL,
    `TemperatureAverage` double NULL,
    `HumidityMin` double NULL,
    `HumidityMax` double NULL,
    `HumidityAverage` double NULL,
    `SmokeMin` int NOT NULL,
    `SmokeMax` int NOT NULL,
    `SmokeAverage` double NOT NULL,
    `WaterMin` double NOT NULL,
    `WaterMax` double NOT NULL,
    `WaterAverage` double NOT NULL,
    `Emergency` tinyint(1) NOT NULL,
    `PumpOn` tinyint(1) NOT NULL,
    CONSTRAINT `PK_TelemetryBuckets` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `AspNetRoleClaims` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `RoleId` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `ClaimType` longtext CHARACTER SET utf8mb4 NULL,
    `ClaimValue` longtext CHARACTER SET utf8mb4 NULL,
    CONSTRAINT `PK_AspNetRoleClaims` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_AspNetRoleClaims_AspNetRoles_RoleId` FOREIGN KEY (`RoleId`) REFERENCES `AspNetRoles` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE `AspNetUserClaims` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `UserId` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `ClaimType` longtext CHARACTER SET utf8mb4 NULL,
    `ClaimValue` longtext CHARACTER SET utf8mb4 NULL,
    CONSTRAINT `PK_AspNetUserClaims` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_AspNetUserClaims_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE `AspNetUserLogins` (
    `LoginProvider` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `ProviderKey` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `ProviderDisplayName` longtext CHARACTER SET utf8mb4 NULL,
    `UserId` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK_AspNetUserLogins` PRIMARY KEY (`LoginProvider`, `ProviderKey`),
    CONSTRAINT `FK_AspNetUserLogins_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE `AspNetUserRoles` (
    `UserId` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `RoleId` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK_AspNetUserRoles` PRIMARY KEY (`UserId`, `RoleId`),
    CONSTRAINT `FK_AspNetUserRoles_AspNetRoles_RoleId` FOREIGN KEY (`RoleId`) REFERENCES `AspNetRoles` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_AspNetUserRoles_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE `AspNetUserTokens` (
    `UserId` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `LoginProvider` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `Name` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `Value` longtext CHARACTER SET utf8mb4 NULL,
    CONSTRAINT `PK_AspNetUserTokens` PRIMARY KEY (`UserId`, `LoginProvider`, `Name`),
    CONSTRAINT `FK_AspNetUserTokens_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE INDEX `IX_AspNetRoleClaims_RoleId` ON `AspNetRoleClaims` (`RoleId`);
CREATE UNIQUE INDEX `RoleNameIndex` ON `AspNetRoles` (`NormalizedName`);
CREATE INDEX `IX_AspNetUserClaims_UserId` ON `AspNetUserClaims` (`UserId`);
CREATE INDEX `IX_AspNetUserLogins_UserId` ON `AspNetUserLogins` (`UserId`);
CREATE INDEX `IX_AspNetUserRoles_RoleId` ON `AspNetUserRoles` (`RoleId`);
CREATE INDEX `EmailIndex` ON `AspNetUsers` (`NormalizedEmail`);
CREATE UNIQUE INDEX `UserNameIndex` ON `AspNetUsers` (`NormalizedUserName`);
CREATE INDEX `IX_AuditLogs_OccurredAtUtc` ON `AuditLogs` (`OccurredAtUtc`);
CREATE UNIQUE INDEX `IX_ControlConfigurations_DeviceId` ON `ControlConfigurations` (`DeviceId`);
CREATE UNIQUE INDEX `IX_DeviceCommands_CommandId` ON `DeviceCommands` (`CommandId`);
CREATE UNIQUE INDEX `IX_DeviceStates_DeviceId` ON `DeviceStates` (`DeviceId`);
CREATE INDEX `IX_Events_OccurredAtUtc` ON `Events` (`OccurredAtUtc`);
CREATE UNIQUE INDEX `IX_TelemetryBuckets_DeviceId_BucketStartUtc` ON `TelemetryBuckets` (`DeviceId`, `BucketStartUtc`);
