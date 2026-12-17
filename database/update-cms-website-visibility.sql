/* ==========================================================================
   Update an existing VedhanthFoundation database for the CMS website
   visibility + ordering feature.

   Run once in SSMS (F5) against the VedhanthFoundation database, or:
       sqlcmd -S <server> -d VedhanthFoundation -i database/update-cms-website-visibility.sql

   Adds [ShowOnWebsite] (default 1 = shown) to FundraisingCampaigns and
   WelfareDrives, plus an index for the website listing query. Ordering
   reuses the existing [DisplayOrder] column. Safe to run more than once.
   ========================================================================== */

USE [VedhanthFoundation];
GO

/* 1. FundraisingCampaigns.ShowOnWebsite ---------------------------------- */
IF COL_LENGTH(N'dbo.FundraisingCampaigns', N'ShowOnWebsite') IS NULL
BEGIN
    ALTER TABLE [dbo].[FundraisingCampaigns]
        ADD [ShowOnWebsite] bit NOT NULL
            CONSTRAINT [DF_FundraisingCampaigns_ShowOnWebsite] DEFAULT CAST(1 AS bit);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE [name] = N'IX_FundraisingCampaigns_ShowOnWebsite_DisplayOrder'
                 AND [object_id] = OBJECT_ID(N'[dbo].[FundraisingCampaigns]'))
BEGIN
    CREATE INDEX [IX_FundraisingCampaigns_ShowOnWebsite_DisplayOrder]
        ON [dbo].[FundraisingCampaigns] ([ShowOnWebsite], [DisplayOrder]);
END;
GO

/* 2. WelfareDrives.ShowOnWebsite ----------------------------------------- */
IF COL_LENGTH(N'dbo.WelfareDrives', N'ShowOnWebsite') IS NULL
BEGIN
    ALTER TABLE [dbo].[WelfareDrives]
        ADD [ShowOnWebsite] bit NOT NULL
            CONSTRAINT [DF_WelfareDrives_ShowOnWebsite] DEFAULT CAST(1 AS bit);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE [name] = N'IX_WelfareDrives_ShowOnWebsite_DisplayOrder'
                 AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDrives]'))
BEGIN
    CREATE INDEX [IX_WelfareDrives_ShowOnWebsite_DisplayOrder]
        ON [dbo].[WelfareDrives] ([ShowOnWebsite], [DisplayOrder]);
END;
GO

/* 3. EF migration history marker (optional; keeps __EFMigrationsHistory
      in step with the model so future `dotnet ef database update` runs
      do not try to add the columns again). -------------------------------- */
IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM [dbo].[__EFMigrationsHistory]
                   WHERE [MigrationId] = N'20261217064825_AddWebsiteVisibility')
BEGIN
    INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217064825_AddWebsiteVisibility', N'8.0.11');
END;
GO

/* 4. Verification: should list ShowOnWebsite on both tables --------------- */
SELECT t.name AS TableName, c.name AS ColumnName, c.is_nullable, dc.definition AS DefaultValue
FROM sys.tables t
JOIN sys.columns c ON c.object_id = t.object_id
LEFT JOIN sys.default_constraints dc ON dc.object_id = c.default_object_id
WHERE t.name IN (N'FundraisingCampaigns', N'WelfareDrives')
  AND c.name = N'ShowOnWebsite'
ORDER BY t.name;
GO
