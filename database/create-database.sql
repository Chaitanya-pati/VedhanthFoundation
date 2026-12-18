/* ==========================================================================
   Vedhanth Janseva Foundation - full database creation script
   Generated from the EF Core model (ApplicationDbContext + entity configs).
   Idempotent and safe to re-run: every table, index and seed row is checked
   before it is created. No transaction spans GO batches, so a single failure
   cannot roll back the whole script or leave an open transaction.
   Run in SSMS (F5 / Execute) or:  sqlcmd -S <server> -i create-database.sql
   ========================================================================== */
SET NOCOUNT ON;
GO

IF DB_ID(N'VedhanthFoundation') IS NULL
    CREATE DATABASE [VedhanthFoundation];
GO
USE [VedhanthFoundation];
GO

IF OBJECT_ID(N'[__EFMigrationsHistory]', N'U') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

IF OBJECT_ID(N'[dbo].[AuditLogs]', N'U') IS NULL
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NULL,
        [UserDisplayName] nvarchar(200) NULL,
        [Action] int NOT NULL,
        [EntityType] nvarchar(120) NOT NULL,
        [EntityId] nvarchar(120) NULL,
        [Summary] nvarchar(2000) NULL,
        [ChangesJson] nvarchar(max) NULL,
        [IpAddress] nvarchar(200) NULL,
        [UserAgent] nvarchar(500) NULL,
        [Outcome] int NOT NULL,
        [CorrelationId] nvarchar(64) NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[ContentRevisions]', N'U') IS NULL
BEGIN
    CREATE TABLE [ContentRevisions] (
        [Id] uniqueidentifier NOT NULL,
        [EntityType] nvarchar(120) NOT NULL,
        [EntityId] uniqueidentifier NOT NULL,
        [EditedByUserId] nvarchar(450) NULL,
        [EditedByName] nvarchar(160) NULL,
        [ChangeSummary] nvarchar(2000) NULL,
        [SnapshotJson] nvarchar(max) NULL,
        [RevisionNumber] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_ContentRevisions] PRIMARY KEY ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[Donors]', N'U') IS NULL
BEGIN
    CREATE TABLE [Donors] (
        [Id] uniqueidentifier NOT NULL,
        [DisplayName] nvarchar(200) NOT NULL,
        [Email] nvarchar(200) NULL,
        [Phone] nvarchar(40) NULL,
        [AddressLine] nvarchar(300) NULL,
        [City] nvarchar(120) NULL,
        [State] nvarchar(120) NULL,
        [PostalCode] nvarchar(20) NULL,
        [PanNumber] nvarchar(40) NULL,
        [IsAnonymous] bit NOT NULL,
        [WantsUpdates] bit NOT NULL,
        [IsRecurringDonor] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_Donors] PRIMARY KEY ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[ImpactStatistics]', N'U') IS NULL
BEGIN
    CREATE TABLE [ImpactStatistics] (
        [Id] uniqueidentifier NOT NULL,
        [Label] nvarchar(120) NOT NULL,
        [Value] nvarchar(60) NOT NULL,
        [Suffix] nvarchar(40) NULL,
        [Context] nvarchar(200) NULL,
        [VerifiedOnUtc] datetime2 NULL,
        [SourceReference] nvarchar(200) NULL,
        [IsVerified] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        [Status] int NOT NULL,
        [PublishedAtUtc] datetime2 NULL,
        [PublishedByUserId] nvarchar(max) NULL,
        [IsFeatured] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        [SeoTitle] nvarchar(max) NULL,
        [SeoDescription] nvarchar(max) NULL,
        [Slug] nvarchar(max) NULL,
        CONSTRAINT [PK_ImpactStatistics] PRIMARY KEY ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[MediaAssets]', N'U') IS NULL
BEGIN
    CREATE TABLE [MediaAssets] (
        [Id] uniqueidentifier NOT NULL,
        [FileName] nvarchar(300) NOT NULL,
        [RelativePath] nvarchar(500) NOT NULL,
        [Title] nvarchar(160) NULL,
        [AltText] nvarchar(400) NULL,
        [MimeType] nvarchar(120) NULL,
        [SizeBytes] bigint NOT NULL,
        [Width] int NULL,
        [Height] int NULL,
        [Kind] int NOT NULL,
        [Credit] nvarchar(300) NULL,
        [CreditUrl] nvarchar(300) NULL,
        [IsApprovedForPublicUse] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_MediaAssets] PRIMARY KEY ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[NavigationItems]', N'U') IS NULL
BEGIN
    CREATE TABLE [NavigationItems] (
        [Id] uniqueidentifier NOT NULL,
        [Label] nvarchar(120) NOT NULL,
        [Url] nvarchar(300) NOT NULL,
        [Area] nvarchar(60) NOT NULL,
        [ParentId] uniqueidentifier NULL,
        [DisplayOrder] int NOT NULL,
        [IsVisible] bit NOT NULL,
        [OpenInNewTab] bit NOT NULL,
        [IconName] nvarchar(60) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_NavigationItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_NavigationItems_NavigationItems_ParentId] FOREIGN KEY ([ParentId]) REFERENCES [NavigationItems] ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[OrganizationProfiles]', N'U') IS NULL
BEGIN
    CREATE TABLE [OrganizationProfiles] (
        [Id] uniqueidentifier NOT NULL,
        [LegalName] nvarchar(200) NOT NULL,
        [DisplayName] nvarchar(200) NULL,
        [RegistrationNumber] nvarchar(100) NULL,
        [TaxExemptionReference] nvarchar(100) NULL,
        [FoundedNote] nvarchar(200) NULL,
        [MissionStatement] nvarchar(2000) NULL,
        [VisionStatement] nvarchar(2000) NULL,
        [AboutSummary] nvarchar(4000) NULL,
        [AddressLine1] nvarchar(300) NULL,
        [AddressLine2] nvarchar(300) NULL,
        [City] nvarchar(120) NULL,
        [State] nvarchar(120) NULL,
        [PostalCode] nvarchar(20) NULL,
        [Country] nvarchar(120) NULL,
        [PrimaryPhone] nvarchar(40) NULL,
        [SecondaryPhone] nvarchar(40) NULL,
        [PublicEmail] nvarchar(200) NULL,
        [MapEmbedUrl] nvarchar(500) NULL,
        [OfficeHours] nvarchar(300) NULL,
        [LastReviewedAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_OrganizationProfiles] PRIMARY KEY ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[PaymentWebhookEvents]', N'U') IS NULL
BEGIN
    CREATE TABLE [PaymentWebhookEvents] (
        [Id] uniqueidentifier NOT NULL,
        [Provider] nvarchar(80) NOT NULL,
        [EventId] nvarchar(200) NOT NULL,
        [EventType] nvarchar(120) NULL,
        [PayloadHash] nvarchar(max) NULL,
        [SignatureVerified] bit NOT NULL,
        [ReceivedAtUtc] datetime2 NOT NULL,
        [ProcessedAtUtc] datetime2 NULL,
        [ProcessingResult] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_PaymentWebhookEvents] PRIMARY KEY ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[Roles]', N'U') IS NULL
BEGIN
    CREATE TABLE [Roles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[SeoMetadata]', N'U') IS NULL
BEGIN
    CREATE TABLE [SeoMetadata] (
        [Id] uniqueidentifier NOT NULL,
        [RouteKey] nvarchar(300) NOT NULL,
        [Title] nvarchar(200) NULL,
        [Description] nvarchar(400) NULL,
        [Keywords] nvarchar(400) NULL,
        [OpenGraphImageUrl] nvarchar(500) NULL,
        [NoIndex] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_SeoMetadata] PRIMARY KEY ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[SiteSettings]', N'U') IS NULL
BEGIN
    CREATE TABLE [SiteSettings] (
        [Id] uniqueidentifier NOT NULL,
        [Key] nvarchar(120) NOT NULL,
        [Value] nvarchar(4000) NOT NULL,
        [Description] nvarchar(300) NULL,
        [ValueType] nvarchar(40) NOT NULL,
        [IsPublic] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_SiteSettings] PRIMARY KEY ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[Users]', N'U') IS NULL
BEGIN
    CREATE TABLE [Users] (
        [Id] uniqueidentifier NOT NULL,
        [FullName] nvarchar(200) NOT NULL,
        [Designation] nvarchar(300) NULL,
        [PhoneSecondary] nvarchar(40) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [LastLoginAtUtc] datetime2 NULL,
        [LastLoginIp] nvarchar(200) NULL,
        [MustChangePassword] bit NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[CertificationDocuments]', N'U') IS NULL
BEGIN
    CREATE TABLE [CertificationDocuments] (
        [Id] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [ReferenceNumber] nvarchar(120) NULL,
        [IssuingAuthority] nvarchar(200) NULL,
        [ValidFromUtc] datetime2 NULL,
        [ValidToUtc] datetime2 NULL,
        [DocumentMediaId] uniqueidentifier NULL,
        [BadgeLabel] nvarchar(120) NULL,
        [IsVerified] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        [Status] int NOT NULL,
        [PublishedAtUtc] datetime2 NULL,
        [PublishedByUserId] nvarchar(max) NULL,
        [IsFeatured] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        [SeoTitle] nvarchar(max) NULL,
        [SeoDescription] nvarchar(max) NULL,
        [Slug] nvarchar(max) NULL,
        CONSTRAINT [PK_CertificationDocuments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CertificationDocuments_MediaAssets_DocumentMediaId] FOREIGN KEY ([DocumentMediaId]) REFERENCES [MediaAssets] ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[FundraisingCampaigns]', N'U') IS NULL
BEGIN
    CREATE TABLE [FundraisingCampaigns] (
        [Id] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Tagline] nvarchar(300) NULL,
        [Story] nvarchar(max) NULL,
        [ShortDescription] nvarchar(2000) NULL,
        [CoverMediaId] uniqueidentifier NULL,
        [TargetAmount] decimal(18,2) NOT NULL,
        [RaisedAmount] decimal(18,2) NOT NULL,
        [Currency] nvarchar(3) NOT NULL,
        [DonorCount] int NOT NULL,
        [CampaignState] int NOT NULL,
        [StartsAtUtc] datetime2 NULL,
        [EndsAtUtc] datetime2 NULL,
        [IsUrgent] bit NOT NULL,
        [DonationsEnabled] bit NOT NULL,
        [ShowOnWebsite] bit NOT NULL CONSTRAINT [DF_FundraisingCampaigns_ShowOnWebsite] DEFAULT CAST(1 AS bit),
        [OwnerUserId] nvarchar(450) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        [Status] int NOT NULL,
        [PublishedAtUtc] datetime2 NULL,
        [PublishedByUserId] nvarchar(max) NULL,
        [IsFeatured] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        [SeoTitle] nvarchar(max) NULL,
        [SeoDescription] nvarchar(max) NULL,
        [Slug] nvarchar(450) NULL,
        CONSTRAINT [PK_FundraisingCampaigns] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FundraisingCampaigns_MediaAssets_CoverMediaId] FOREIGN KEY ([CoverMediaId]) REFERENCES [MediaAssets] ([Id])
    );
END;
GO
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
        CONSTRAINT [PK_FundraisingCampaignMedia] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FundraisingCampaignMedia_FundraisingCampaigns_CampaignId] FOREIGN KEY ([CampaignId]) REFERENCES [FundraisingCampaigns] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_FundraisingCampaignMedia_MediaAssets_MediaAssetId] FOREIGN KEY ([MediaAssetId]) REFERENCES [MediaAssets] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[HeroContents]', N'U') IS NULL
BEGIN
    CREATE TABLE [HeroContents] (
        [Id] uniqueidentifier NOT NULL,
        [Heading] nvarchar(200) NOT NULL,
        [Subheading] nvarchar(300) NULL,
        [Description] nvarchar(600) NULL,
        [PrimaryCtaLabel] nvarchar(80) NULL,
        [PrimaryCtaUrl] nvarchar(300) NULL,
        [SecondaryCtaLabel] nvarchar(80) NULL,
        [SecondaryCtaUrl] nvarchar(300) NULL,
        [BackgroundMediaId] uniqueidentifier NULL,
        [TrustNote] nvarchar(300) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        [Status] int NOT NULL,
        [PublishedAtUtc] datetime2 NULL,
        [PublishedByUserId] nvarchar(max) NULL,
        [IsFeatured] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        [SeoTitle] nvarchar(max) NULL,
        [SeoDescription] nvarchar(max) NULL,
        [Slug] nvarchar(max) NULL,
        CONSTRAINT [PK_HeroContents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HeroContents_MediaAssets_BackgroundMediaId] FOREIGN KEY ([BackgroundMediaId]) REFERENCES [MediaAssets] ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[Testimonials]', N'U') IS NULL
BEGIN
    CREATE TABLE [Testimonials] (
        [Id] uniqueidentifier NOT NULL,
        [Quote] nvarchar(2000) NOT NULL,
        [AuthorName] nvarchar(160) NULL,
        [AuthorRole] nvarchar(160) NULL,
        [ConsentReference] nvarchar(300) NULL,
        [PhotoMediaId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        [Status] int NOT NULL,
        [PublishedAtUtc] datetime2 NULL,
        [PublishedByUserId] nvarchar(max) NULL,
        [IsFeatured] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        [SeoTitle] nvarchar(max) NULL,
        [SeoDescription] nvarchar(max) NULL,
        [Slug] nvarchar(max) NULL,
        CONSTRAINT [PK_Testimonials] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Testimonials_MediaAssets_PhotoMediaId] FOREIGN KEY ([PhotoMediaId]) REFERENCES [MediaAssets] ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[TransparencyDocuments]', N'U') IS NULL
BEGIN
    CREATE TABLE [TransparencyDocuments] (
        [Id] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Category] nvarchar(200) NULL,
        [Summary] nvarchar(2000) NULL,
        [DocumentMediaId] uniqueidentifier NULL,
        [PeriodFromUtc] datetime2 NULL,
        [PeriodToUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        [Status] int NOT NULL,
        [PublishedAtUtc] datetime2 NULL,
        [PublishedByUserId] nvarchar(max) NULL,
        [IsFeatured] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        [SeoTitle] nvarchar(max) NULL,
        [SeoDescription] nvarchar(max) NULL,
        [Slug] nvarchar(max) NULL,
        CONSTRAINT [PK_TransparencyDocuments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TransparencyDocuments_MediaAssets_DocumentMediaId] FOREIGN KEY ([DocumentMediaId]) REFERENCES [MediaAssets] ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[Trustees]', N'U') IS NULL
BEGIN
    CREATE TABLE [Trustees] (
        [Id] uniqueidentifier NOT NULL,
        [FullName] nvarchar(160) NOT NULL,
        [Role] nvarchar(160) NULL,
        [Biography] nvarchar(2000) NULL,
        [PhotoMediaId] uniqueidentifier NULL,
        [LinkedInUrl] nvarchar(200) NULL,
        [IsLeadership] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        [Status] int NOT NULL,
        [PublishedAtUtc] datetime2 NULL,
        [PublishedByUserId] nvarchar(max) NULL,
        [IsFeatured] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        [SeoTitle] nvarchar(max) NULL,
        [SeoDescription] nvarchar(max) NULL,
        [Slug] nvarchar(max) NULL,
        CONSTRAINT [PK_Trustees] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Trustees_MediaAssets_PhotoMediaId] FOREIGN KEY ([PhotoMediaId]) REFERENCES [MediaAssets] ([Id]) ON DELETE SET NULL
    );
END;
GO
IF OBJECT_ID(N'[dbo].[WelfareDrives]', N'U') IS NULL
BEGIN
    CREATE TABLE [WelfareDrives] (
        [Id] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Tagline] nvarchar(300) NULL,
        [Story] nvarchar(max) NULL,
        [Summary] nvarchar(4000) NULL,
        [Location] nvarchar(300) NULL,
        [StartedAtUtc] datetime2 NULL,
        [EndsAtUtc] datetime2 NULL,
        [CompletedAtUtc] datetime2 NULL,
        [DriveState] int NOT NULL,
        [CoverMediaId] uniqueidentifier NULL,
        [Category] int NULL,
        [RequiresSafeguarding] bit NOT NULL,
        [ShowOnWebsite] bit NOT NULL CONSTRAINT [DF_WelfareDrives_ShowOnWebsite] DEFAULT CAST(1 AS bit),
        [InternalNotes] nvarchar(4000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        [Status] int NOT NULL,
        [PublishedAtUtc] datetime2 NULL,
        [PublishedByUserId] nvarchar(max) NULL,
        [IsFeatured] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        [SeoTitle] nvarchar(max) NULL,
        [SeoDescription] nvarchar(max) NULL,
        [Slug] nvarchar(450) NULL,
        CONSTRAINT [PK_WelfareDrives] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WelfareDrives_MediaAssets_CoverMediaId] FOREIGN KEY ([CoverMediaId]) REFERENCES [MediaAssets] ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[WelfareServices]', N'U') IS NULL
BEGIN
    CREATE TABLE [WelfareServices] (
        [Id] uniqueidentifier NOT NULL,
        [Title] nvarchar(160) NOT NULL,
        [Tagline] nvarchar(200) NULL,
        [Summary] nvarchar(4000) NULL,
        [Description] nvarchar(max) NULL,
        [IconName] nvarchar(60) NULL,
        [AccentColor] nvarchar(20) NULL,
        [CoverMediaId] uniqueidentifier NULL,
        [CtaLabel] nvarchar(300) NULL,
        [CtaUrl] nvarchar(300) NULL,
        [Category] int NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        [Status] int NOT NULL,
        [PublishedAtUtc] datetime2 NULL,
        [PublishedByUserId] nvarchar(max) NULL,
        [IsFeatured] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        [SeoTitle] nvarchar(max) NULL,
        [SeoDescription] nvarchar(max) NULL,
        [Slug] nvarchar(450) NULL,
        CONSTRAINT [PK_WelfareServices] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WelfareServices_MediaAssets_CoverMediaId] FOREIGN KEY ([CoverMediaId]) REFERENCES [MediaAssets] ([Id]) ON DELETE SET NULL
    );
END;
GO
IF OBJECT_ID(N'[dbo].[RoleClaims]', N'U') IS NULL
BEGIN
    CREATE TABLE [RoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_RoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RoleClaims_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[HelpRequests]', N'U') IS NULL
BEGIN
    CREATE TABLE [HelpRequests] (
        [Id] uniqueidentifier NOT NULL,
        [ReferenceNumber] nvarchar(40) NOT NULL,
        [TrackingTokenHash] nvarchar(200) NOT NULL,
        [ApplicantName] nvarchar(300) NOT NULL,
        [ApplicantPhone] nvarchar(40) NOT NULL,
        [ApplicantEmail] nvarchar(200) NULL,
        [ApplicantAge] int NULL,
        [Gender] int NOT NULL,
        [GuardianName] nvarchar(300) NULL,
        [GuardianPhone] nvarchar(40) NULL,
        [GuardianRelation] nvarchar(300) NULL,
        [AddressLine1] nvarchar(300) NULL,
        [City] nvarchar(120) NULL,
        [State] nvarchar(120) NULL,
        [PostalCode] nvarchar(20) NULL,
        [Category] int NOT NULL,
        [Urgency] int NOT NULL,
        [RequestSummary] nvarchar(4000) NOT NULL,
        [HouseholdDetails] nvarchar(max) NULL,
        [AssistanceRequired] nvarchar(max) NULL,
        [PreferredContact] int NOT NULL,
        [Status] int NOT NULL,
        [ConsentGiven] bit NOT NULL,
        [ConsentAtUtc] datetime2 NULL,
        [AssignedCoordinatorId] uniqueidentifier NULL,
        [SubmittedAtUtc] datetime2 NULL,
        [ClosedAtUtc] datetime2 NULL,
        [PublicMessage] nvarchar(120) NULL,
        [IsDuplicateSuspect] bit NOT NULL,
        [SubmissionCount] int NOT NULL,
        [SourceChannel] nvarchar(80) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_HelpRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HelpRequests_Users_AssignedCoordinatorId] FOREIGN KEY ([AssignedCoordinatorId]) REFERENCES [Users] ([Id]) ON DELETE SET NULL
    );
END;
GO
IF OBJECT_ID(N'[dbo].[Notifications]', N'U') IS NULL
BEGIN
    CREATE TABLE [Notifications] (
        [Id] uniqueidentifier NOT NULL,
        [RecipientUserId] uniqueidentifier NULL,
        [Title] nvarchar(200) NOT NULL,
        [Message] nvarchar(1000) NOT NULL,
        [Type] int NOT NULL,
        [LinkUrl] nvarchar(300) NULL,
        [IsRead] bit NOT NULL,
        [ReadAtUtc] datetime2 NULL,
        [RelatedEntityType] nvarchar(120) NULL,
        [RelatedEntityId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Notifications_Users_RecipientUserId] FOREIGN KEY ([RecipientUserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[UserClaims]', N'U') IS NULL
BEGIN
    CREATE TABLE [UserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_UserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserClaims_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[UserLogins]', N'U') IS NULL
BEGIN
    CREATE TABLE [UserLogins] (
        [LoginProvider] nvarchar(128) NOT NULL,
        [ProviderKey] nvarchar(128) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_UserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_UserLogins_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[UserRoles]', N'U') IS NULL
BEGIN
    CREATE TABLE [UserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_UserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_UserRoles_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_UserRoles_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[UserTokens]', N'U') IS NULL
BEGIN
    CREATE TABLE [UserTokens] (
        [UserId] uniqueidentifier NOT NULL,
        [LoginProvider] nvarchar(128) NOT NULL,
        [Name] nvarchar(128) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_UserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_UserTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[Volunteers]', N'U') IS NULL
BEGIN
    CREATE TABLE [Volunteers] (
        [Id] uniqueidentifier NOT NULL,
        [ReferenceNumber] nvarchar(40) NOT NULL,
        [FullName] nvarchar(200) NOT NULL,
        [Email] nvarchar(200) NULL,
        [Phone] nvarchar(40) NOT NULL,
        [City] nvarchar(120) NULL,
        [State] nvarchar(120) NULL,
        [Age] int NULL,
        [Gender] int NOT NULL,
        [Occupation] nvarchar(160) NULL,
        [Motivation] nvarchar(2000) NULL,
        [PreferredServiceArea] nvarchar(300) NULL,
        [ConsentGiven] bit NOT NULL,
        [ConsentAtUtc] datetime2 NULL,
        [ParticipationMethod] int NOT NULL,
        [AvailabilityNote] nvarchar(500) NULL,
        [SafeguardingCleared] bit NOT NULL,
        [SafeguardingClearedAtUtc] datetime2 NULL,
        [SafeguardingClearedByUserId] nvarchar(450) NULL,
        [SafeguardingNote] nvarchar(1000) NULL,
        [Status] int NOT NULL,
        [AppliedAtUtc] datetime2 NOT NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [CoordinatorId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_Volunteers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Volunteers_Users_CoordinatorId] FOREIGN KEY ([CoordinatorId]) REFERENCES [Users] ([Id]) ON DELETE SET NULL
    );
END;
GO
IF OBJECT_ID(N'[dbo].[Donations]', N'U') IS NULL
BEGIN
    CREATE TABLE [Donations] (
        [Id] uniqueidentifier NOT NULL,
        [ReceiptNumber] nvarchar(40) NOT NULL,
        [DonorId] uniqueidentifier NULL,
        [CampaignId] uniqueidentifier NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Currency] nvarchar(3) NOT NULL,
        [Status] int NOT NULL,
        [Purpose] nvarchar(60) NULL,
        [DedicationNote] nvarchar(2000) NULL,
        [IsAnonymous] bit NOT NULL,
        [Wants80GReceipt] bit NOT NULL,
        [ReceivedAtUtc] datetime2 NULL,
        [RecordedByUserId] nvarchar(450) NULL,
        [ReversedAtUtc] datetime2 NULL,
        [ReversalReason] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_Donations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Donations_Donors_DonorId] FOREIGN KEY ([DonorId]) REFERENCES [Donors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Donations_FundraisingCampaigns_CampaignId] FOREIGN KEY ([CampaignId]) REFERENCES [FundraisingCampaigns] ([Id]) ON DELETE NO ACTION
    );
END;
GO
IF OBJECT_ID(N'[dbo].[WelfareDriveCoordinators]', N'U') IS NULL
BEGIN
    CREATE TABLE [WelfareDriveCoordinators] (
        [Id] uniqueidentifier NOT NULL,
        [DriveId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NULL,
        [DisplayName] nvarchar(200) NOT NULL,
        [ContactEmail] nvarchar(200) NULL,
        [Responsibility] nvarchar(100) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_WelfareDriveCoordinators] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WelfareDriveCoordinators_WelfareDrives_DriveId] FOREIGN KEY ([DriveId]) REFERENCES [WelfareDrives] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[WelfareDriveImpacts]', N'U') IS NULL
BEGIN
    CREATE TABLE [WelfareDriveImpacts] (
        [Id] uniqueidentifier NOT NULL,
        [DriveId] uniqueidentifier NOT NULL,
        [Metric] nvarchar(200) NOT NULL,
        [Value] nvarchar(60) NOT NULL,
        [Unit] nvarchar(40) NULL,
        [SourceReference] nvarchar(300) NULL,
        [IsVerified] bit NOT NULL,
        [CountsTowardTotals] bit NOT NULL,
        [DeduplicationKey] nvarchar(100) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_WelfareDriveImpacts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WelfareDriveImpacts_WelfareDrives_DriveId] FOREIGN KEY ([DriveId]) REFERENCES [WelfareDrives] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[WelfareDriveMedia]', N'U') IS NULL
BEGIN
    CREATE TABLE [WelfareDriveMedia] (
        [Id] uniqueidentifier NOT NULL,
        [DriveId] uniqueidentifier NOT NULL,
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
        CONSTRAINT [PK_WelfareDriveMedia] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WelfareDriveMedia_MediaAssets_MediaAssetId] FOREIGN KEY ([MediaAssetId]) REFERENCES [MediaAssets] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_WelfareDriveMedia_WelfareDrives_DriveId] FOREIGN KEY ([DriveId]) REFERENCES [WelfareDrives] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[AdmissionRecords]', N'U') IS NULL
BEGIN
    CREATE TABLE [AdmissionRecords] (
        [Id] uniqueidentifier NOT NULL,
        [HelpRequestId] uniqueidentifier NOT NULL,
        [AdmissionNumber] nvarchar(40) NOT NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [AdmissionScheduledAtUtc] datetime2 NULL,
        [AdmissionCompletedAtUtc] datetime2 NULL,
        [FacilityName] nvarchar(300) NULL,
        [DecisionNotes] nvarchar(2000) NULL,
        [RejectionReason] nvarchar(2000) NULL,
        [ReferralDestination] nvarchar(300) NULL,
        [CompletionSummary] nvarchar(2000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_AdmissionRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AdmissionRecords_HelpRequests_HelpRequestId] FOREIGN KEY ([HelpRequestId]) REFERENCES [HelpRequests] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[HelpRequestDocuments]', N'U') IS NULL
BEGIN
    CREATE TABLE [HelpRequestDocuments] (
        [Id] uniqueidentifier NOT NULL,
        [HelpRequestId] uniqueidentifier NOT NULL,
        [FileName] nvarchar(300) NOT NULL,
        [StoragePath] nvarchar(500) NOT NULL,
        [MimeType] nvarchar(120) NULL,
        [SizeBytes] bigint NOT NULL,
        [DocumentType] nvarchar(120) NULL,
        [UploadedByUserId] nvarchar(450) NULL,
        [IsSensitive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_HelpRequestDocuments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HelpRequestDocuments_HelpRequests_HelpRequestId] FOREIGN KEY ([HelpRequestId]) REFERENCES [HelpRequests] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[HelpRequestStatusHistories]', N'U') IS NULL
BEGIN
    CREATE TABLE [HelpRequestStatusHistories] (
        [Id] uniqueidentifier NOT NULL,
        [HelpRequestId] uniqueidentifier NOT NULL,
        [FromStatus] int NOT NULL,
        [ToStatus] int NOT NULL,
        [PublicNote] nvarchar(1200) NULL,
        [InternalNote] nvarchar(2000) NULL,
        [ChangedByUserId] nvarchar(450) NULL,
        [ChangedAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_HelpRequestStatusHistories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HelpRequestStatusHistories_HelpRequests_HelpRequestId] FOREIGN KEY ([HelpRequestId]) REFERENCES [HelpRequests] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[InternalCaseNotes]', N'U') IS NULL
BEGIN
    CREATE TABLE [InternalCaseNotes] (
        [Id] uniqueidentifier NOT NULL,
        [HelpRequestId] uniqueidentifier NOT NULL,
        [Note] nvarchar(4000) NOT NULL,
        [AuthorUserId] nvarchar(450) NOT NULL,
        [AuthorName] nvarchar(160) NULL,
        [IsPinned] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_InternalCaseNotes] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InternalCaseNotes_HelpRequests_HelpRequestId] FOREIGN KEY ([HelpRequestId]) REFERENCES [HelpRequests] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[VolunteerAssignments]', N'U') IS NULL
BEGIN
    CREATE TABLE [VolunteerAssignments] (
        [Id] uniqueidentifier NOT NULL,
        [VolunteerId] uniqueidentifier NOT NULL,
        [DriveId] uniqueidentifier NULL,
        [Title] nvarchar(300) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [ScheduledAtUtc] datetime2 NULL,
        [Status] int NOT NULL,
        [AssignedByUserId] nvarchar(450) NULL,
        [CompletionNotes] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_VolunteerAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VolunteerAssignments_Volunteers_VolunteerId] FOREIGN KEY ([VolunteerId]) REFERENCES [Volunteers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_VolunteerAssignments_WelfareDrives_DriveId] FOREIGN KEY ([DriveId]) REFERENCES [WelfareDrives] ([Id])
    );
END;
GO
IF OBJECT_ID(N'[dbo].[VolunteerAvailabilities]', N'U') IS NULL
BEGIN
    CREATE TABLE [VolunteerAvailabilities] (
        [Id] uniqueidentifier NOT NULL,
        [VolunteerId] uniqueidentifier NOT NULL,
        [DayOfWeek] nvarchar(20) NOT NULL,
        [FromTime] time NULL,
        [ToTime] time NULL,
        [IsFlexible] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_VolunteerAvailabilities] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VolunteerAvailabilities_Volunteers_VolunteerId] FOREIGN KEY ([VolunteerId]) REFERENCES [Volunteers] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[VolunteerSkills]', N'U') IS NULL
BEGIN
    CREATE TABLE [VolunteerSkills] (
        [Id] uniqueidentifier NOT NULL,
        [VolunteerId] uniqueidentifier NOT NULL,
        [SkillName] nvarchar(120) NOT NULL,
        [ProficiencyLevel] nvarchar(40) NULL,
        [Notes] nvarchar(200) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_VolunteerSkills] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VolunteerSkills_Volunteers_VolunteerId] FOREIGN KEY ([VolunteerId]) REFERENCES [Volunteers] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[VolunteerStatusHistories]', N'U') IS NULL
BEGIN
    CREATE TABLE [VolunteerStatusHistories] (
        [Id] uniqueidentifier NOT NULL,
        [VolunteerId] uniqueidentifier NOT NULL,
        [FromStatus] int NOT NULL,
        [ToStatus] int NOT NULL,
        [Note] nvarchar(1000) NULL,
        [ChangedByUserId] nvarchar(450) NULL,
        [ChangedAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_VolunteerStatusHistories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VolunteerStatusHistories_Volunteers_VolunteerId] FOREIGN KEY ([VolunteerId]) REFERENCES [Volunteers] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[WelfareDriveParticipations]', N'U') IS NULL
BEGIN
    CREATE TABLE [WelfareDriveParticipations] (
        [Id] uniqueidentifier NOT NULL,
        [DriveId] uniqueidentifier NOT NULL,
        [VolunteerId] uniqueidentifier NULL,
        [HelpRequestId] uniqueidentifier NULL,
        [ParticipantLabel] nvarchar(200) NULL,
        [Role] nvarchar(40) NULL,
        [ParticipatedAtUtc] datetime2 NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_WelfareDriveParticipations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WelfareDriveParticipations_HelpRequests_HelpRequestId] FOREIGN KEY ([HelpRequestId]) REFERENCES [HelpRequests] ([Id]),
        CONSTRAINT [FK_WelfareDriveParticipations_Volunteers_VolunteerId] FOREIGN KEY ([VolunteerId]) REFERENCES [Volunteers] ([Id]),
        CONSTRAINT [FK_WelfareDriveParticipations_WelfareDrives_DriveId] FOREIGN KEY ([DriveId]) REFERENCES [WelfareDrives] ([Id]) ON DELETE CASCADE
    );
END;
GO
IF OBJECT_ID(N'[dbo].[DonationReceipts]', N'U') IS NULL
BEGIN
    CREATE TABLE [DonationReceipts] (
        [Id] uniqueidentifier NOT NULL,
        [DonationId] uniqueidentifier NOT NULL,
        [ReceiptNumber] nvarchar(40) NOT NULL,
        [IssuedToName] nvarchar(300) NULL,
        [IssuedAtUtc] datetime2 NOT NULL,
        [PdfPath] nvarchar(500) NULL,
        [Is80G] bit NOT NULL,
        [IsVoided] bit NOT NULL,
        [VoidReason] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_DonationReceipts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DonationReceipts_Donations_DonationId] FOREIGN KEY ([DonationId]) REFERENCES [Donations] ([Id]) ON DELETE NO ACTION
    );
END;
GO
IF OBJECT_ID(N'[dbo].[PaymentTransactions]', N'U') IS NULL
BEGIN
    CREATE TABLE [PaymentTransactions] (
        [Id] uniqueidentifier NOT NULL,
        [DonationId] uniqueidentifier NOT NULL,
        [Provider] nvarchar(80) NOT NULL,
        [ProviderReference] nvarchar(200) NULL,
        [ProviderOrderId] nvarchar(120) NULL,
        [ProviderPaymentId] nvarchar(120) NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Currency] nvarchar(20) NOT NULL,
        [Status] int NOT NULL,
        [FailureReason] nvarchar(2000) NULL,
        [ProcessedAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_PaymentTransactions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PaymentTransactions_Donations_DonationId] FOREIGN KEY ([DonationId]) REFERENCES [Donations] ([Id]) ON DELETE NO ACTION
    );
END;
GO
IF OBJECT_ID(N'[dbo].[VolunteerAttendances]', N'U') IS NULL
BEGIN
    CREATE TABLE [VolunteerAttendances] (
        [Id] uniqueidentifier NOT NULL,
        [VolunteerId] uniqueidentifier NOT NULL,
        [AssignmentId] uniqueidentifier NULL,
        [DriveId] uniqueidentifier NULL,
        [AttendanceDate] date NOT NULL,
        [Hours] decimal(5,2) NOT NULL,
        [Status] int NOT NULL,
        [IsVerified] bit NOT NULL,
        [VerifiedByUserId] nvarchar(450) NULL,
        [VerifiedAtUtc] datetime2 NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_VolunteerAttendances] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VolunteerAttendances_VolunteerAssignments_AssignmentId] FOREIGN KEY ([AssignmentId]) REFERENCES [VolunteerAssignments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VolunteerAttendances_Volunteers_VolunteerId] FOREIGN KEY ([VolunteerId]) REFERENCES [Volunteers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_VolunteerAttendances_WelfareDrives_DriveId] FOREIGN KEY ([DriveId]) REFERENCES [WelfareDrives] ([Id]) ON DELETE SET NULL
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AdmissionRecords_HelpRequestId' AND [object_id] = OBJECT_ID(N'[dbo].[AdmissionRecords]'))
BEGIN
    CREATE UNIQUE INDEX [IX_AdmissionRecords_HelpRequestId] ON [AdmissionRecords] ([HelpRequestId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AuditLogs_Action_OccurredAtUtc' AND [object_id] = OBJECT_ID(N'[dbo].[AuditLogs]'))
BEGIN
    CREATE INDEX [IX_AuditLogs_Action_OccurredAtUtc] ON [AuditLogs] ([Action], [OccurredAtUtc]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AuditLogs_CorrelationId' AND [object_id] = OBJECT_ID(N'[dbo].[AuditLogs]'))
BEGIN
    CREATE INDEX [IX_AuditLogs_CorrelationId] ON [AuditLogs] ([CorrelationId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AuditLogs_EntityType_EntityId' AND [object_id] = OBJECT_ID(N'[dbo].[AuditLogs]'))
BEGIN
    CREATE INDEX [IX_AuditLogs_EntityType_EntityId] ON [AuditLogs] ([EntityType], [EntityId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AuditLogs_OccurredAtUtc' AND [object_id] = OBJECT_ID(N'[dbo].[AuditLogs]'))
BEGIN
    CREATE INDEX [IX_AuditLogs_OccurredAtUtc] ON [AuditLogs] ([OccurredAtUtc]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AuditLogs_Outcome_OccurredAtUtc' AND [object_id] = OBJECT_ID(N'[dbo].[AuditLogs]'))
BEGIN
    CREATE INDEX [IX_AuditLogs_Outcome_OccurredAtUtc] ON [AuditLogs] ([Outcome], [OccurredAtUtc]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AuditLogs_UserId' AND [object_id] = OBJECT_ID(N'[dbo].[AuditLogs]'))
BEGIN
    CREATE INDEX [IX_AuditLogs_UserId] ON [AuditLogs] ([UserId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_CertificationDocuments_DocumentMediaId' AND [object_id] = OBJECT_ID(N'[dbo].[CertificationDocuments]'))
BEGIN
    CREATE INDEX [IX_CertificationDocuments_DocumentMediaId] ON [CertificationDocuments] ([DocumentMediaId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_DonationReceipts_DonationId' AND [object_id] = OBJECT_ID(N'[dbo].[DonationReceipts]'))
BEGIN
    CREATE UNIQUE INDEX [IX_DonationReceipts_DonationId] ON [DonationReceipts] ([DonationId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_DonationReceipts_ReceiptNumber' AND [object_id] = OBJECT_ID(N'[dbo].[DonationReceipts]'))
BEGIN
    CREATE UNIQUE INDEX [IX_DonationReceipts_ReceiptNumber] ON [DonationReceipts] ([ReceiptNumber]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Donations_CampaignId_Status' AND [object_id] = OBJECT_ID(N'[dbo].[Donations]'))
BEGIN
    CREATE INDEX [IX_Donations_CampaignId_Status] ON [Donations] ([CampaignId], [Status]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Donations_DonorId' AND [object_id] = OBJECT_ID(N'[dbo].[Donations]'))
BEGIN
    CREATE INDEX [IX_Donations_DonorId] ON [Donations] ([DonorId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Donations_ReceiptNumber' AND [object_id] = OBJECT_ID(N'[dbo].[Donations]'))
BEGIN
    CREATE UNIQUE INDEX [IX_Donations_ReceiptNumber] ON [Donations] ([ReceiptNumber]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Donations_ReceivedAtUtc' AND [object_id] = OBJECT_ID(N'[dbo].[Donations]'))
BEGIN
    CREATE INDEX [IX_Donations_ReceivedAtUtc] ON [Donations] ([ReceivedAtUtc]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Donations_Status' AND [object_id] = OBJECT_ID(N'[dbo].[Donations]'))
BEGIN
    CREATE INDEX [IX_Donations_Status] ON [Donations] ([Status]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Donations_Status_ReceivedAtUtc' AND [object_id] = OBJECT_ID(N'[dbo].[Donations]'))
BEGIN
    CREATE INDEX [IX_Donations_Status_ReceivedAtUtc] ON [Donations] ([Status], [ReceivedAtUtc]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_FundraisingCampaigns_CoverMediaId' AND [object_id] = OBJECT_ID(N'[dbo].[FundraisingCampaigns]'))
BEGIN
    CREATE INDEX [IX_FundraisingCampaigns_CoverMediaId] ON [FundraisingCampaigns] ([CoverMediaId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_FundraisingCampaigns_Slug' AND [object_id] = OBJECT_ID(N'[dbo].[FundraisingCampaigns]'))
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FundraisingCampaigns_Slug] ON [FundraisingCampaigns] ([Slug]) WHERE [Slug] IS NOT NULL');
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_FundraisingCampaigns_Status_CampaignState' AND [object_id] = OBJECT_ID(N'[dbo].[FundraisingCampaigns]'))
BEGIN
    CREATE INDEX [IX_FundraisingCampaigns_Status_CampaignState] ON [FundraisingCampaigns] ([Status], [CampaignState]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_FundraisingCampaigns_ShowOnWebsite_DisplayOrder' AND [object_id] = OBJECT_ID(N'[dbo].[FundraisingCampaigns]'))
BEGIN
    CREATE INDEX [IX_FundraisingCampaigns_ShowOnWebsite_DisplayOrder] ON [FundraisingCampaigns] ([ShowOnWebsite], [DisplayOrder]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_HelpRequestDocuments_HelpRequestId' AND [object_id] = OBJECT_ID(N'[dbo].[HelpRequestDocuments]'))
BEGIN
    CREATE INDEX [IX_HelpRequestDocuments_HelpRequestId] ON [HelpRequestDocuments] ([HelpRequestId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_HelpRequests_ApplicantPhone' AND [object_id] = OBJECT_ID(N'[dbo].[HelpRequests]'))
BEGIN
    CREATE INDEX [IX_HelpRequests_ApplicantPhone] ON [HelpRequests] ([ApplicantPhone]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_HelpRequests_AssignedCoordinatorId' AND [object_id] = OBJECT_ID(N'[dbo].[HelpRequests]'))
BEGIN
    CREATE INDEX [IX_HelpRequests_AssignedCoordinatorId] ON [HelpRequests] ([AssignedCoordinatorId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_HelpRequests_Category_SubmittedAtUtc' AND [object_id] = OBJECT_ID(N'[dbo].[HelpRequests]'))
BEGIN
    CREATE INDEX [IX_HelpRequests_Category_SubmittedAtUtc] ON [HelpRequests] ([Category], [SubmittedAtUtc]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_HelpRequests_ReferenceNumber' AND [object_id] = OBJECT_ID(N'[dbo].[HelpRequests]'))
BEGIN
    CREATE UNIQUE INDEX [IX_HelpRequests_ReferenceNumber] ON [HelpRequests] ([ReferenceNumber]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_HelpRequests_Status' AND [object_id] = OBJECT_ID(N'[dbo].[HelpRequests]'))
BEGIN
    CREATE INDEX [IX_HelpRequests_Status] ON [HelpRequests] ([Status]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_HelpRequests_Status_SubmittedAtUtc' AND [object_id] = OBJECT_ID(N'[dbo].[HelpRequests]'))
BEGIN
    CREATE INDEX [IX_HelpRequests_Status_SubmittedAtUtc] ON [HelpRequests] ([Status], [SubmittedAtUtc]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_HelpRequests_SubmittedAtUtc' AND [object_id] = OBJECT_ID(N'[dbo].[HelpRequests]'))
BEGIN
    CREATE INDEX [IX_HelpRequests_SubmittedAtUtc] ON [HelpRequests] ([SubmittedAtUtc]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_HelpRequestStatusHistories_HelpRequestId' AND [object_id] = OBJECT_ID(N'[dbo].[HelpRequestStatusHistories]'))
BEGIN
    CREATE INDEX [IX_HelpRequestStatusHistories_HelpRequestId] ON [HelpRequestStatusHistories] ([HelpRequestId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_HeroContents_BackgroundMediaId' AND [object_id] = OBJECT_ID(N'[dbo].[HeroContents]'))
BEGIN
    CREATE INDEX [IX_HeroContents_BackgroundMediaId] ON [HeroContents] ([BackgroundMediaId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InternalCaseNotes_HelpRequestId' AND [object_id] = OBJECT_ID(N'[dbo].[InternalCaseNotes]'))
BEGIN
    CREATE INDEX [IX_InternalCaseNotes_HelpRequestId] ON [InternalCaseNotes] ([HelpRequestId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_NavigationItems_ParentId' AND [object_id] = OBJECT_ID(N'[dbo].[NavigationItems]'))
BEGIN
    CREATE INDEX [IX_NavigationItems_ParentId] ON [NavigationItems] ([ParentId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Notifications_RecipientUserId_IsRead' AND [object_id] = OBJECT_ID(N'[dbo].[Notifications]'))
BEGIN
    CREATE INDEX [IX_Notifications_RecipientUserId_IsRead] ON [Notifications] ([RecipientUserId], [IsRead]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_PaymentTransactions_DonationId' AND [object_id] = OBJECT_ID(N'[dbo].[PaymentTransactions]'))
BEGIN
    CREATE INDEX [IX_PaymentTransactions_DonationId] ON [PaymentTransactions] ([DonationId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_PaymentTransactions_Provider_ProviderReference' AND [object_id] = OBJECT_ID(N'[dbo].[PaymentTransactions]'))
BEGIN
    CREATE INDEX [IX_PaymentTransactions_Provider_ProviderReference] ON [PaymentTransactions] ([Provider], [ProviderReference]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_RoleClaims_RoleId' AND [object_id] = OBJECT_ID(N'[dbo].[RoleClaims]'))
BEGIN
    CREATE INDEX [IX_RoleClaims_RoleId] ON [RoleClaims] ([RoleId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'RoleNameIndex' AND [object_id] = OBJECT_ID(N'[dbo].[Roles]'))
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [Roles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_SeoMetadata_RouteKey' AND [object_id] = OBJECT_ID(N'[dbo].[SeoMetadata]'))
BEGIN
    CREATE UNIQUE INDEX [IX_SeoMetadata_RouteKey] ON [SeoMetadata] ([RouteKey]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Testimonials_PhotoMediaId' AND [object_id] = OBJECT_ID(N'[dbo].[Testimonials]'))
BEGIN
    CREATE INDEX [IX_Testimonials_PhotoMediaId] ON [Testimonials] ([PhotoMediaId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_TransparencyDocuments_DocumentMediaId' AND [object_id] = OBJECT_ID(N'[dbo].[TransparencyDocuments]'))
BEGIN
    CREATE INDEX [IX_TransparencyDocuments_DocumentMediaId] ON [TransparencyDocuments] ([DocumentMediaId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Trustees_DisplayOrder' AND [object_id] = OBJECT_ID(N'[dbo].[Trustees]'))
BEGIN
    CREATE INDEX [IX_Trustees_DisplayOrder] ON [Trustees] ([DisplayOrder]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Trustees_PhotoMediaId' AND [object_id] = OBJECT_ID(N'[dbo].[Trustees]'))
BEGIN
    CREATE INDEX [IX_Trustees_PhotoMediaId] ON [Trustees] ([PhotoMediaId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_UserClaims_UserId' AND [object_id] = OBJECT_ID(N'[dbo].[UserClaims]'))
BEGIN
    CREATE INDEX [IX_UserClaims_UserId] ON [UserClaims] ([UserId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_UserLogins_UserId' AND [object_id] = OBJECT_ID(N'[dbo].[UserLogins]'))
BEGIN
    CREATE INDEX [IX_UserLogins_UserId] ON [UserLogins] ([UserId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_UserRoles_RoleId' AND [object_id] = OBJECT_ID(N'[dbo].[UserRoles]'))
BEGIN
    CREATE INDEX [IX_UserRoles_RoleId] ON [UserRoles] ([RoleId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'EmailIndex' AND [object_id] = OBJECT_ID(N'[dbo].[Users]'))
BEGIN
    CREATE INDEX [EmailIndex] ON [Users] ([NormalizedEmail]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UserNameIndex' AND [object_id] = OBJECT_ID(N'[dbo].[Users]'))
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [Users] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_VolunteerAssignments_DriveId' AND [object_id] = OBJECT_ID(N'[dbo].[VolunteerAssignments]'))
BEGIN
    CREATE INDEX [IX_VolunteerAssignments_DriveId] ON [VolunteerAssignments] ([DriveId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_VolunteerAssignments_VolunteerId' AND [object_id] = OBJECT_ID(N'[dbo].[VolunteerAssignments]'))
BEGIN
    CREATE INDEX [IX_VolunteerAssignments_VolunteerId] ON [VolunteerAssignments] ([VolunteerId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_VolunteerAttendances_AssignmentId' AND [object_id] = OBJECT_ID(N'[dbo].[VolunteerAttendances]'))
BEGIN
    CREATE INDEX [IX_VolunteerAttendances_AssignmentId] ON [VolunteerAttendances] ([AssignmentId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_VolunteerAttendances_DriveId' AND [object_id] = OBJECT_ID(N'[dbo].[VolunteerAttendances]'))
BEGIN
    CREATE INDEX [IX_VolunteerAttendances_DriveId] ON [VolunteerAttendances] ([DriveId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_VolunteerAttendances_VolunteerId_AttendanceDate' AND [object_id] = OBJECT_ID(N'[dbo].[VolunteerAttendances]'))
BEGIN
    CREATE INDEX [IX_VolunteerAttendances_VolunteerId_AttendanceDate] ON [VolunteerAttendances] ([VolunteerId], [AttendanceDate]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_VolunteerAvailabilities_VolunteerId' AND [object_id] = OBJECT_ID(N'[dbo].[VolunteerAvailabilities]'))
BEGIN
    CREATE INDEX [IX_VolunteerAvailabilities_VolunteerId] ON [VolunteerAvailabilities] ([VolunteerId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Volunteers_ApprovedAtUtc' AND [object_id] = OBJECT_ID(N'[dbo].[Volunteers]'))
BEGIN
    CREATE INDEX [IX_Volunteers_ApprovedAtUtc] ON [Volunteers] ([ApprovedAtUtc]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Volunteers_CoordinatorId' AND [object_id] = OBJECT_ID(N'[dbo].[Volunteers]'))
BEGIN
    CREATE INDEX [IX_Volunteers_CoordinatorId] ON [Volunteers] ([CoordinatorId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Volunteers_ReferenceNumber' AND [object_id] = OBJECT_ID(N'[dbo].[Volunteers]'))
BEGIN
    CREATE UNIQUE INDEX [IX_Volunteers_ReferenceNumber] ON [Volunteers] ([ReferenceNumber]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Volunteers_Status' AND [object_id] = OBJECT_ID(N'[dbo].[Volunteers]'))
BEGIN
    CREATE INDEX [IX_Volunteers_Status] ON [Volunteers] ([Status]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Volunteers_Status_AppliedAtUtc' AND [object_id] = OBJECT_ID(N'[dbo].[Volunteers]'))
BEGIN
    CREATE INDEX [IX_Volunteers_Status_AppliedAtUtc] ON [Volunteers] ([Status], [AppliedAtUtc]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_VolunteerSkills_VolunteerId' AND [object_id] = OBJECT_ID(N'[dbo].[VolunteerSkills]'))
BEGIN
    CREATE INDEX [IX_VolunteerSkills_VolunteerId] ON [VolunteerSkills] ([VolunteerId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_VolunteerStatusHistories_VolunteerId' AND [object_id] = OBJECT_ID(N'[dbo].[VolunteerStatusHistories]'))
BEGIN
    CREATE INDEX [IX_VolunteerStatusHistories_VolunteerId] ON [VolunteerStatusHistories] ([VolunteerId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDriveCoordinators_DriveId' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDriveCoordinators]'))
BEGIN
    CREATE INDEX [IX_WelfareDriveCoordinators_DriveId] ON [WelfareDriveCoordinators] ([DriveId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDriveImpacts_DriveId' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDriveImpacts]'))
BEGIN
    CREATE INDEX [IX_WelfareDriveImpacts_DriveId] ON [WelfareDriveImpacts] ([DriveId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDriveMedia_DriveId' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDriveMedia]'))
BEGIN
    CREATE INDEX [IX_WelfareDriveMedia_DriveId] ON [WelfareDriveMedia] ([DriveId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDriveMedia_MediaAssetId' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDriveMedia]'))
BEGIN
    CREATE INDEX [IX_WelfareDriveMedia_MediaAssetId] ON [WelfareDriveMedia] ([MediaAssetId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDriveParticipations_DriveId' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDriveParticipations]'))
BEGIN
    CREATE INDEX [IX_WelfareDriveParticipations_DriveId] ON [WelfareDriveParticipations] ([DriveId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDriveParticipations_HelpRequestId' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDriveParticipations]'))
BEGIN
    CREATE INDEX [IX_WelfareDriveParticipations_HelpRequestId] ON [WelfareDriveParticipations] ([HelpRequestId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDriveParticipations_VolunteerId' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDriveParticipations]'))
BEGIN
    CREATE INDEX [IX_WelfareDriveParticipations_VolunteerId] ON [WelfareDriveParticipations] ([VolunteerId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDrives_Category' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDrives]'))
BEGIN
    CREATE INDEX [IX_WelfareDrives_Category] ON [WelfareDrives] ([Category]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDrives_Category_StartedAtUtc' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDrives]'))
BEGIN
    CREATE INDEX [IX_WelfareDrives_Category_StartedAtUtc] ON [WelfareDrives] ([Category], [StartedAtUtc]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDrives_CompletedAtUtc' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDrives]'))
BEGIN
    CREATE INDEX [IX_WelfareDrives_CompletedAtUtc] ON [WelfareDrives] ([CompletedAtUtc]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDrives_CoverMediaId' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDrives]'))
BEGIN
    CREATE INDEX [IX_WelfareDrives_CoverMediaId] ON [WelfareDrives] ([CoverMediaId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDrives_DriveState_StartedAtUtc' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDrives]'))
BEGIN
    CREATE INDEX [IX_WelfareDrives_DriveState_StartedAtUtc] ON [WelfareDrives] ([DriveState], [StartedAtUtc]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDrives_Slug' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDrives]'))
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_WelfareDrives_Slug] ON [WelfareDrives] ([Slug]) WHERE [Slug] IS NOT NULL');
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDrives_Status_DriveState' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDrives]'))
BEGIN
    CREATE INDEX [IX_WelfareDrives_Status_DriveState] ON [WelfareDrives] ([Status], [DriveState]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareDrives_ShowOnWebsite_DisplayOrder' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareDrives]'))
BEGIN
    CREATE INDEX [IX_WelfareDrives_ShowOnWebsite_DisplayOrder] ON [WelfareDrives] ([ShowOnWebsite], [DisplayOrder]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareServices_CoverMediaId' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareServices]'))
BEGIN
    CREATE INDEX [IX_WelfareServices_CoverMediaId] ON [WelfareServices] ([CoverMediaId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_WelfareServices_Slug' AND [object_id] = OBJECT_ID(N'[dbo].[WelfareServices]'))
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_WelfareServices_Slug] ON [WelfareServices] ([Slug]) WHERE [Slug] IS NOT NULL');
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_FundraisingCampaignMedia_CampaignId' AND [object_id] = OBJECT_ID(N'[dbo].[FundraisingCampaignMedia]'))
BEGIN
    CREATE INDEX [IX_FundraisingCampaignMedia_CampaignId] ON [FundraisingCampaignMedia] ([CampaignId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_FundraisingCampaignMedia_MediaAssetId' AND [object_id] = OBJECT_ID(N'[dbo].[FundraisingCampaignMedia]'))
BEGIN
    CREATE INDEX [IX_FundraisingCampaignMedia_MediaAssetId] ON [FundraisingCampaignMedia] ([MediaAssetId]);
END;
GO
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
GO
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
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_ExpenseCategories_Name' AND [object_id] = OBJECT_ID(N'[dbo].[ExpenseCategories]'))
BEGIN
    CREATE UNIQUE INDEX [IX_ExpenseCategories_Name] ON [ExpenseCategories] ([Name]) WHERE [IsDeleted] = 0;
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_ExpenseCategories_IsActive_DisplayOrder' AND [object_id] = OBJECT_ID(N'[dbo].[ExpenseCategories]'))
BEGIN
    CREATE INDEX [IX_ExpenseCategories_IsActive_DisplayOrder] ON [ExpenseCategories] ([IsActive], [DisplayOrder]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_VoucherNumber' AND [object_id] = OBJECT_ID(N'[dbo].[Expenses]'))
BEGIN
    CREATE UNIQUE INDEX [IX_Expenses_VoucherNumber] ON [Expenses] ([VoucherNumber]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_CategoryId' AND [object_id] = OBJECT_ID(N'[dbo].[Expenses]'))
BEGIN
    CREATE INDEX [IX_Expenses_CategoryId] ON [Expenses] ([CategoryId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_CampaignId' AND [object_id] = OBJECT_ID(N'[dbo].[Expenses]'))
BEGIN
    CREATE INDEX [IX_Expenses_CampaignId] ON [Expenses] ([CampaignId]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_Status' AND [object_id] = OBJECT_ID(N'[dbo].[Expenses]'))
BEGIN
    CREATE INDEX [IX_Expenses_Status] ON [Expenses] ([Status]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_IncurredOnUtc' AND [object_id] = OBJECT_ID(N'[dbo].[Expenses]'))
BEGIN
    CREATE INDEX [IX_Expenses_IncurredOnUtc] ON [Expenses] ([IncurredOnUtc]);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_Status_IncurredOnUtc' AND [object_id] = OBJECT_ID(N'[dbo].[Expenses]'))
BEGIN
    CREATE INDEX [IX_Expenses_Status_IncurredOnUtc] ON [Expenses] ([Status], [IncurredOnUtc]);
END;
GO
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
GO

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261217051430_InitialCreate')
   AND (SELECT COUNT(*) FROM sys.tables t
        JOIN sys.schemas s ON s.[schema_id] = t.[schema_id]
        WHERE s.[name] = N'dbo' AND t.[name] IN (N'AuditLogs', N'ContentRevisions', N'Donors', N'ImpactStatistics', N'MediaAssets', N'NavigationItems', N'OrganizationProfiles', N'PaymentWebhookEvents', N'Roles', N'SeoMetadata', N'SiteSettings', N'Users', N'CertificationDocuments', N'FundraisingCampaigns', N'HeroContents', N'Testimonials', N'TransparencyDocuments', N'Trustees', N'WelfareDrives', N'WelfareServices', N'RoleClaims', N'HelpRequests', N'Notifications', N'UserClaims', N'UserLogins', N'UserRoles', N'UserTokens', N'Volunteers', N'Donations', N'WelfareDriveCoordinators', N'WelfareDriveImpacts', N'WelfareDriveMedia', N'AdmissionRecords', N'HelpRequestDocuments', N'HelpRequestStatusHistories', N'InternalCaseNotes', N'VolunteerAssignments', N'VolunteerAvailabilities', N'VolunteerSkills', N'VolunteerStatusHistories', N'WelfareDriveParticipations', N'DonationReceipts', N'PaymentTransactions', N'VolunteerAttendances')) = 44
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217051430_InitialCreate', N'8.0.11');
END;
GO

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261217074347_AddCampaignMediaGallery')
   AND OBJECT_ID(N'[dbo].[FundraisingCampaignMedia]', N'U') IS NOT NULL
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217074347_AddCampaignMediaGallery', N'8.0.11');
END;
GO

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261218120000_AddExpenseManagement')
   AND OBJECT_ID(N'[dbo].[Expenses]', N'U') IS NOT NULL
   AND OBJECT_ID(N'[dbo].[ExpenseCategories]', N'U') IS NOT NULL
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218120000_AddExpenseManagement', N'8.0.11');
END;
GO

------------------------------------------------------------------------------
-- SEED: roles + first Super Admin  (safe to re-run)
-- Email:    admin@vedhanthfoundation.org
-- Password: Vedhanth@Admin2026   (change it after first login)
------------------------------------------------------------------------------

-- 1) All six roles used by the app
INSERT INTO dbo.Roles (Id, Name, NormalizedName, ConcurrencyStamp)
SELECT NEWID(), v.Name, UPPER(v.Name), CONVERT(nvarchar(36), NEWID())
FROM (VALUES
    (N'Super Admin'), (N'Content Manager'), (N'Welfare Coordinator'),
    (N'Volunteer Coordinator'), (N'Finance Manager'), (N'Auditor')
) AS v(Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Roles r WHERE r.NormalizedName = UPPER(v.Name));

-- 2) Admin user (hash = ASP.NET Identity v3 for Vedhanth@Admin2026)
INSERT INTO dbo.Users
    (Id, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed,
     PasswordHash, SecurityStamp, ConcurrencyStamp, PhoneNumber, PhoneNumberConfirmed,
     TwoFactorEnabled, LockoutEnd, LockoutEnabled, AccessFailedCount,
     FullName, Designation, PhoneSecondary, IsActive, CreatedAtUtc,
     LastLoginAtUtc, LastLoginIp, MustChangePassword)
SELECT
    '9b0538cd-0bd0-4508-b7f0-06f1a8d89872',
    N'admin@vedhanthfoundation.org', N'ADMIN@VEDHANTHFOUNDATION.ORG',
    N'admin@vedhanthfoundation.org', N'ADMIN@VEDHANTHFOUNDATION.ORG',
    1,
    N'AQAAAAIAAYagAAAAEP8JtgfRDW8/8v0LODQl6VAJzakPbZ5IHfaumyRhveDqaQjFjKdH3QRS8HerNSfGXQ==',
    CONVERT(nvarchar(36), NEWID()), CONVERT(nvarchar(36), NEWID()),
    NULL, 0, 0, NULL, 1, 0,
    N'Administrator', NULL, NULL, 1, SYSUTCDATETIME(),
    NULL, NULL, 0
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.Users WHERE NormalizedEmail = N'ADMIN@VEDHANTHFOUNDATION.ORG'
);

-- 3) Give the admin the Super Admin role
INSERT INTO dbo.UserRoles (UserId, RoleId)
SELECT u.Id, r.Id
FROM dbo.Users u JOIN dbo.Roles r ON r.NormalizedName = N'SUPER ADMIN'
WHERE u.NormalizedEmail = N'ADMIN@VEDHANTHFOUNDATION.ORG'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.UserRoles ur WHERE ur.UserId = u.Id AND ur.RoleId = r.Id
  );
