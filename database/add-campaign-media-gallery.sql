-- Adds the campaign photo gallery (multi-image upload) to an existing database.
-- Run in SSMS against the VedhanthFoundation database: F5, whole file.
-- Safe to re-run: it skips anything that already exists.

USE [VedhanthFoundation];
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'[dbo].[FundraisingCampaignMedia]', N'U') IS NULL
BEGIN
    CREATE TABLE [FundraisingCampaignMedia] (
        [Id] uniqueidentifier NOT NULL,
        [CampaignId] uniqueidentifier NOT NULL,
        [MediaAssetId] uniqueidentifier NOT NULL,
        [Caption] nvarchar(300) NULL,
        [DisplayOrder] int NOT NULL,
        [ShowsIdentifiablePeople] bit NOT NULL,
        [IncludesMinors] bit NOT NULL,
        [PublicationConsentVerified] bit NOT NULL,
        [ConsentReference] nvarchar(200) NULL,
        [ConsentVerifiedAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_FundraisingCampaignMedia] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_FundraisingCampaignMedia_FundraisingCampaigns_CampaignId] FOREIGN KEY ([CampaignId])
            REFERENCES [FundraisingCampaigns] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_FundraisingCampaignMedia_MediaAssets_MediaAssetId] FOREIGN KEY ([MediaAssetId])
            REFERENCES [MediaAssets] ([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_FundraisingCampaignMedia_CampaignId] ON [FundraisingCampaignMedia] ([CampaignId] ASC);
    CREATE INDEX [IX_FundraisingCampaignMedia_MediaAssetId] ON [FundraisingCampaignMedia] ([MediaAssetId] ASC);
END;

COMMIT;
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
SELECT N'20261217074347_AddCampaignMediaGallery', N'8.0.11'
WHERE NOT EXISTS (
    SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261217074347_AddCampaignMediaGallery'
);
GO
