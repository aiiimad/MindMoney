-- Marqueur persistant pour respecter les renommages et suppressions volontaires.
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'MindMoneySeed')
BEGIN
 INSERT INTO dbo.Categories(Nom)
 SELECT Nom FROM (VALUES (N'Alimentation'),(N'Transport'),(N'Logement'),(N'Santé'),(N'Études'),
 (N'Loisirs'),(N'Shopping'),(N'Abonnements'),(N'Autres')) AS initial(Nom)
 WHERE NOT EXISTS (SELECT 1 FROM dbo.Categories c WHERE c.Nom=initial.Nom);
 EXEC sys.sp_addextendedproperty @name=N'MindMoneySeed', @value=1;
END;
