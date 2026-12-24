-- Ancien import sqlcmd : octets UTF-8 interprétés en Windows-1252.
-- Exécuter dans la même transaction que schema.sql qui rétablit les CHECK.
SET QUOTED_IDENTIFIER ON;
DECLARE @aigu nvarchar(2) = NCHAR(195) + NCHAR(169);
DECLARE @grave nvarchar(2) = NCHAR(195) + NCHAR(168);
DECLARE @maj nvarchar(2) = NCHAR(195) + NCHAR(8240);

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID('dbo.Depenses')
           AND name = 'MM_Depenses_2' AND CHARINDEX(N'Esp'+@grave+N'ces', definition COLLATE Latin1_General_100_BIN2) > 0)
BEGIN
    ALTER TABLE dbo.Depenses DROP CONSTRAINT MM_Depenses_2;
    UPDATE dbo.Depenses SET ModePaiement=N'Espèces'
    WHERE ModePaiement COLLATE Latin1_General_100_BIN2=N'Esp'+@grave+N'ces';
END;

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID('dbo.Objectifs')
           AND name = 'MM_Objectifs_4' AND CHARINDEX(N'Annul'+@aigu, definition COLLATE Latin1_General_100_BIN2) > 0)
BEGIN
    ALTER TABLE dbo.Objectifs DROP CONSTRAINT MM_Objectifs_4;
    UPDATE dbo.Objectifs SET Statut=REPLACE(Statut COLLATE Latin1_General_100_BIN2,@aigu,N'é')
    WHERE Statut COLLATE Latin1_General_100_BIN2 IN (N'Annul'+@aigu,N'R'+@aigu+N'alis'+@aigu);
END;

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID('dbo.AchatsEnvisages')
           AND name = 'MM_AchatsEnvisages_5' AND CHARINDEX(N'Confirm'+@aigu, definition COLLATE Latin1_General_100_BIN2) > 0)
BEGIN
    ALTER TABLE dbo.AchatsEnvisages DROP CONSTRAINT MM_AchatsEnvisages_5;
    UPDATE dbo.AchatsEnvisages SET Statut=REPLACE(Statut COLLATE Latin1_General_100_BIN2,@aigu,N'é')
    WHERE Statut COLLATE Latin1_General_100_BIN2 IN
        (N'Confirm'+@aigu,N'Report'+@aigu,N'Abandonn'+@aigu,N'En r'+@aigu+N'flexion');
END;

IF OBJECT_ID('dbo.Categories') IS NOT NULL
BEGIN
    UPDATE dbo.Categories SET Nom=N'Santé'
    WHERE Nom COLLATE Latin1_General_100_BIN2=N'Sant'+@aigu
      AND NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Nom=N'Santé');
    UPDATE dbo.Categories SET Nom=N'Études'
    WHERE Nom COLLATE Latin1_General_100_BIN2=@maj+N'tudes'
      AND NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Nom=N'Études');
END;
