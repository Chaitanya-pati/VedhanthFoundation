-- Adds the Expense Management module to an existing VedhanthFoundation database.
-- Run in SSMS against the VedhanthFoundation database: F5, whole file.
-- Safe to re-run: it skips anything that already exists.

USE [VedhanthFoundation];
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'[dbo].[ExpenseCategories]', N'U') IS NULL
BEGIN
    CREATE TABLE [ExpenseCategories] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(80) NOT NULL,
        [Description] nvarchar(300) NULL,
        [DisplayOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_ExpenseCategories] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END;

IF OBJECT_ID(N'[dbo].[Expenses]', N'U') IS NULL
BEGIN
    CREATE TABLE [Expenses] (
        [Id] uniqueidentifier NOT NULL,
        [VoucherNumber] nvarchar(40) NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [PayeeName] nvarchar(200) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Currency] nvarchar(3) NOT NULL,
        [PaymentMethod] int NOT NULL,
        [PaymentReference] nvarchar(120) NULL,
        [IncurredOnUtc] datetime2 NOT NULL,
        [Status] int NOT NULL,
        [CampaignId] uniqueidentifier NULL,
        [Notes] nvarchar(1000) NULL,
        [RecordedByUserId] nvarchar(450) NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [PaidByUserId] nvarchar(450) NULL,
        [PaidAtUtc] datetime2 NULL,
        [RejectionReason] nvarchar(500) NULL,
        [VoidReason] nvarchar(500) NULL,
        [VoidedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_Expenses] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_Expenses_ExpenseCategories_CategoryId] FOREIGN KEY ([CategoryId])
            REFERENCES [ExpenseCategories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Expenses_FundraisingCampaigns_CampaignId] FOREIGN KEY ([CampaignId])
            REFERENCES [FundraisingCampaigns] ([Id]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_ExpenseCategories_Name' AND [object_id] = OBJECT_ID(N'[dbo].[ExpenseCategories]'))
BEGIN
    CREATE UNIQUE INDEX [IX_ExpenseCategories_Name] ON [ExpenseCategories] ([Name]) WHERE [IsDeleted] = 0;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_ExpenseCategories_IsActive_DisplayOrder' AND [object_id] = OBJECT_ID(N'[dbo].[ExpenseCategories]'))
BEGIN
    CREATE INDEX [IX_ExpenseCategories_IsActive_DisplayOrder] ON [ExpenseCategories] ([IsActive], [DisplayOrder]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_VoucherNumber' AND [object_id] = OBJECT_ID(N'[dbo].[Expenses]'))
BEGIN
    CREATE UNIQUE INDEX [IX_Expenses_VoucherNumber] ON [Expenses] ([VoucherNumber]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_CategoryId' AND [object_id] = OBJECT_ID(N'[dbo].[Expenses]'))
BEGIN
    CREATE INDEX [IX_Expenses_CategoryId] ON [Expenses] ([CategoryId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_CampaignId' AND [object_id] = OBJECT_ID(N'[dbo].[Expenses]'))
BEGIN
    CREATE INDEX [IX_Expenses_CampaignId] ON [Expenses] ([CampaignId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_Status' AND [object_id] = OBJECT_ID(N'[dbo].[Expenses]'))
BEGIN
    CREATE INDEX [IX_Expenses_Status] ON [Expenses] ([Status]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_IncurredOnUtc' AND [object_id] = OBJECT_ID(N'[dbo].[Expenses]'))
BEGIN
    CREATE INDEX [IX_Expenses_IncurredOnUtc] ON [Expenses] ([IncurredOnUtc]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_Status_IncurredOnUtc' AND [object_id] = OBJECT_ID(N'[dbo].[Expenses]'))
BEGIN
    CREATE INDEX [IX_Expenses_Status_IncurredOnUtc] ON [Expenses] ([Status], [IncurredOnUtc]);
END;

IF NOT EXISTS (SELECT 1 FROM [dbo].[ExpenseCategories])
BEGIN
    INSERT INTO [dbo].[ExpenseCategories]
        ([Id], [Name], [Description], [DisplayOrder], [IsActive], [IsDeleted], [CreatedAtUtc])
    VALUES
        ('11111111-1111-1111-1111-111111111001', N'Medical & Health', N'Medicines, camps, treatment support and health checks.', 10, 1, 0, SYSUTCDATETIME()),
        ('11111111-1111-1111-1111-111111111002', N'Education & Scholarships', N'School kits, tuition support and learning materials.', 20, 1, 0, SYSUTCDATETIME()),
        ('11111111-1111-1111-1111-111111111003', N'Relief & Welfare', N'Emergency relief and direct family welfare support.', 30, 1, 0, SYSUTCDATETIME()),
        ('11111111-1111-1111-1111-111111111004', N'Food & Nutrition', N'Ration kits, meals and nutrition programmes.', 40, 1, 0, SYSUTCDATETIME()),
        ('11111111-1111-1111-1111-111111111005', N'Operations & Administration', N'Office, travel, communication and statutory costs.', 50, 1, 0, SYSUTCDATETIME()),
        ('11111111-1111-1111-1111-111111111006', N'Awareness & Outreach', N'Community awareness drives and volunteer outreach.', 60, 1, 0, SYSUTCDATETIME());
END;

COMMIT;
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
SELECT N'20261218120000_AddExpenseManagement', N'8.0.11'
WHERE NOT EXISTS (
    SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261218120000_AddExpenseManagement'
);
GO
