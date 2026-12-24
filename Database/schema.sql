SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF OBJECT_ID('dbo.Categories') IS NULL
CREATE TABLE dbo.Categories (
    IdCategorie int IDENTITY PRIMARY KEY,
    Nom nvarchar(100) COLLATE French_100_CI_AS NOT NULL,
    Description nvarchar(255) NULL
);
IF OBJECT_ID('dbo.MM_Categories_0') IS NULL ALTER TABLE dbo.Categories ADD CONSTRAINT MM_Categories_0 UNIQUE (Nom);
IF OBJECT_ID('dbo.MM_Categories_1') IS NULL ALTER TABLE dbo.Categories ADD CONSTRAINT MM_Categories_1 CHECK (LEN(Nom)>0 AND DATALENGTH(Nom)=DATALENGTH(TRIM(Nom)) AND Nom NOT LIKE N'%  %');

IF OBJECT_ID('dbo.Depenses') IS NULL
CREATE TABLE dbo.Depenses (
    IdDepense int IDENTITY PRIMARY KEY,
    Titre nvarchar(150) NOT NULL,
    Montant decimal(12,2) NOT NULL,
    DateDepense date NOT NULL,
    ModePaiement nvarchar(50) NOT NULL,
    Description nvarchar(500) NULL,
    IdCategorie int NOT NULL
);
IF OBJECT_ID('dbo.MM_Depenses_0') IS NULL ALTER TABLE dbo.Depenses ADD CONSTRAINT MM_Depenses_0 FOREIGN KEY (IdCategorie) REFERENCES dbo.Categories(IdCategorie);
IF OBJECT_ID('dbo.MM_Depenses_1') IS NULL ALTER TABLE dbo.Depenses ADD CONSTRAINT MM_Depenses_1 CHECK (LEN(Titre)>0);
IF OBJECT_ID('dbo.MM_Depenses_2') IS NULL ALTER TABLE dbo.Depenses ADD CONSTRAINT MM_Depenses_2 CHECK (ModePaiement IN (N'Espèces',N'Carte bancaire',N'Virement',N'Autre'));
IF OBJECT_ID('dbo.MM_Depenses_3') IS NULL ALTER TABLE dbo.Depenses ADD CONSTRAINT MM_Depenses_3 CHECK (Montant>0);

IF OBJECT_ID('dbo.Revenus') IS NULL
CREATE TABLE dbo.Revenus (
    IdRevenu int IDENTITY PRIMARY KEY,
    Source nvarchar(150) NOT NULL,
    Montant decimal(12,2) NOT NULL,
    DateRevenu date NOT NULL,
    Description nvarchar(500) NULL
);
IF OBJECT_ID('dbo.MM_Revenus_0') IS NULL ALTER TABLE dbo.Revenus ADD CONSTRAINT MM_Revenus_0 CHECK (LEN(Source)>0);
IF OBJECT_ID('dbo.MM_Revenus_1') IS NULL ALTER TABLE dbo.Revenus ADD CONSTRAINT MM_Revenus_1 CHECK (Montant>0);

IF OBJECT_ID('dbo.Budgets') IS NULL
CREATE TABLE dbo.Budgets (
    IdBudget int IDENTITY PRIMARY KEY,
    Mois int NOT NULL,
    Annee int NOT NULL,
    MontantLimite decimal(12,2) NOT NULL,
    IdCategorie int NULL
);
IF OBJECT_ID('dbo.MM_Budgets_0') IS NULL ALTER TABLE dbo.Budgets ADD CONSTRAINT MM_Budgets_0 FOREIGN KEY (IdCategorie) REFERENCES dbo.Categories(IdCategorie);
IF OBJECT_ID('dbo.MM_Budgets_1') IS NULL ALTER TABLE dbo.Budgets ADD CONSTRAINT MM_Budgets_1 CHECK (Mois BETWEEN 1 AND 12);
IF OBJECT_ID('dbo.MM_Budgets_2') IS NULL ALTER TABLE dbo.Budgets ADD CONSTRAINT MM_Budgets_2 CHECK (Annee BETWEEN 1 AND 9999);
IF OBJECT_ID('dbo.MM_Budgets_3') IS NULL ALTER TABLE dbo.Budgets ADD CONSTRAINT MM_Budgets_3 CHECK (MontantLimite>0);

IF OBJECT_ID('dbo.Objectifs') IS NULL
CREATE TABLE dbo.Objectifs (
    IdObjectif int IDENTITY PRIMARY KEY,
    Nom nvarchar(150) NOT NULL,
    TypeProjet nvarchar(50) NOT NULL,
    MontantCible decimal(12,2) NOT NULL,
    DateDebut date NOT NULL,
    DateFin date NOT NULL,
    Priorite nvarchar(20) NOT NULL,
    Description nvarchar(500) NULL,
    Statut nvarchar(30) NOT NULL,
    IdDepenseRealisation int NULL
);
IF OBJECT_ID('dbo.MM_Objectifs_0') IS NULL ALTER TABLE dbo.Objectifs ADD CONSTRAINT MM_Objectifs_0 FOREIGN KEY (IdDepenseRealisation) REFERENCES dbo.Depenses(IdDepense);
IF OBJECT_ID('dbo.MM_Objectifs_1') IS NULL ALTER TABLE dbo.Objectifs ADD CONSTRAINT MM_Objectifs_1 CHECK (LEN(Nom)>0 AND LEN(TypeProjet)>0);
IF OBJECT_ID('dbo.MM_Objectifs_2') IS NULL ALTER TABLE dbo.Objectifs ADD CONSTRAINT MM_Objectifs_2 CHECK (DateFin>DateDebut);
IF OBJECT_ID('dbo.MM_Objectifs_3') IS NULL ALTER TABLE dbo.Objectifs ADD CONSTRAINT MM_Objectifs_3 CHECK (Priorite IN (N'Faible',N'Moyenne',N'Haute'));
IF OBJECT_ID('dbo.MM_Objectifs_4') IS NULL ALTER TABLE dbo.Objectifs ADD CONSTRAINT MM_Objectifs_4 CHECK ((Statut=N'Réalisé' AND IdDepenseRealisation IS NOT NULL) OR (Statut IN (N'En cours',N'Atteint',N'Annulé') AND IdDepenseRealisation IS NULL));
IF OBJECT_ID('dbo.MM_Objectifs_5') IS NULL ALTER TABLE dbo.Objectifs ADD CONSTRAINT MM_Objectifs_5 CHECK (MontantCible>0);

IF OBJECT_ID('dbo.Versements') IS NULL
CREATE TABLE dbo.Versements (
    IdVersement int IDENTITY PRIMARY KEY,
    Montant decimal(12,2) NOT NULL,
    DateVersement date NOT NULL,
    IdObjectif int NOT NULL
);
IF OBJECT_ID('dbo.MM_Versements_0') IS NULL ALTER TABLE dbo.Versements ADD CONSTRAINT MM_Versements_0 FOREIGN KEY (IdObjectif) REFERENCES dbo.Objectifs(IdObjectif);
IF OBJECT_ID('dbo.MM_Versements_1') IS NULL ALTER TABLE dbo.Versements ADD CONSTRAINT MM_Versements_1 CHECK (Montant>0);

IF OBJECT_ID('dbo.AchatsEnvisages') IS NULL
CREATE TABLE dbo.AchatsEnvisages (
    IdAchat int IDENTITY PRIMARY KEY,
    Nom nvarchar(150) NOT NULL,
    Prix decimal(12,2) NOT NULL,
    NatureAchat nvarchar(30) NOT NULL,
    DateAjout datetime2 NOT NULL,
    DateDecision datetime2 NULL,
    Statut nvarchar(30) NOT NULL,
    Description nvarchar(500) NULL,
    IdCategorie int NOT NULL,
    IdDepense int NULL
);
IF OBJECT_ID('dbo.MM_AchatsEnvisages_0') IS NULL ALTER TABLE dbo.AchatsEnvisages ADD CONSTRAINT MM_AchatsEnvisages_0 FOREIGN KEY (IdCategorie) REFERENCES dbo.Categories(IdCategorie);
IF OBJECT_ID('dbo.MM_AchatsEnvisages_1') IS NULL ALTER TABLE dbo.AchatsEnvisages ADD CONSTRAINT MM_AchatsEnvisages_1 FOREIGN KEY (IdDepense) REFERENCES dbo.Depenses(IdDepense);
IF OBJECT_ID('dbo.MM_AchatsEnvisages_2') IS NULL ALTER TABLE dbo.AchatsEnvisages ADD CONSTRAINT MM_AchatsEnvisages_2 CHECK (LEN(Nom)>0);
IF OBJECT_ID('dbo.MM_AchatsEnvisages_3') IS NULL ALTER TABLE dbo.AchatsEnvisages ADD CONSTRAINT MM_AchatsEnvisages_3 CHECK (NatureAchat IN (N'Essentiel',N'Facultatif'));
IF OBJECT_ID('dbo.MM_AchatsEnvisages_4') IS NULL ALTER TABLE dbo.AchatsEnvisages ADD CONSTRAINT MM_AchatsEnvisages_4 CHECK (DateDecision IS NULL OR DateDecision>=DateAjout);
IF OBJECT_ID('dbo.MM_AchatsEnvisages_5') IS NULL ALTER TABLE dbo.AchatsEnvisages ADD CONSTRAINT MM_AchatsEnvisages_5 CHECK ((Statut=N'Confirmé' AND IdDepense IS NOT NULL) OR (Statut IN (N'En réflexion',N'Reporté',N'Abandonné') AND IdDepense IS NULL));
IF OBJECT_ID('dbo.MM_AchatsEnvisages_6') IS NULL ALTER TABLE dbo.AchatsEnvisages ADD CONSTRAINT MM_AchatsEnvisages_6 CHECK (Prix>0);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Budgets') AND name='IX_Budgets_Annee_Mois')
CREATE UNIQUE INDEX IX_Budgets_Annee_Mois ON dbo.Budgets(Annee,Mois) WHERE IdCategorie IS NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Budgets') AND name='IX_Budgets_Annee_Mois_IdCategorie')
CREATE UNIQUE INDEX IX_Budgets_Annee_Mois_IdCategorie ON dbo.Budgets(Annee,Mois,IdCategorie) WHERE IdCategorie IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Objectifs') AND name='IX_Objectifs_IdDepenseRealisation')
CREATE UNIQUE INDEX IX_Objectifs_IdDepenseRealisation ON dbo.Objectifs(IdDepenseRealisation) WHERE IdDepenseRealisation IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.AchatsEnvisages') AND name='IX_AchatsEnvisages_IdDepense')
CREATE UNIQUE INDEX IX_AchatsEnvisages_IdDepense ON dbo.AchatsEnvisages(IdDepense) WHERE IdDepense IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Depenses') AND name='IX_Depenses_DateDepense_IdCategorie')
CREATE INDEX IX_Depenses_DateDepense_IdCategorie ON dbo.Depenses(DateDepense,IdCategorie);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Revenus') AND name='IX_Revenus_DateRevenu')
CREATE INDEX IX_Revenus_DateRevenu ON dbo.Revenus(DateRevenu);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Versements') AND name='IX_Versements_IdObjectif')
CREATE INDEX IX_Versements_IdObjectif ON dbo.Versements(IdObjectif);
