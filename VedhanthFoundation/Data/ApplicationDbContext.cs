using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Models.Entities;

namespace VedhanthFoundation.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<OrganizationProfile> OrganizationProfiles => Set<OrganizationProfile>();
    public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();
    public DbSet<NavigationItem> NavigationItems => Set<NavigationItem>();
    public DbSet<HeroContent> HeroContents => Set<HeroContent>();
    public DbSet<WelfareService> WelfareServices => Set<WelfareService>();
    public DbSet<Trustee> Trustees => Set<Trustee>();
    public DbSet<ImpactStatistic> ImpactStatistics => Set<ImpactStatistic>();
    public DbSet<Testimonial> Testimonials => Set<Testimonial>();
    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();
    public DbSet<CertificationDocument> CertificationDocuments => Set<CertificationDocument>();
    public DbSet<TransparencyDocument> TransparencyDocuments => Set<TransparencyDocument>();
    public DbSet<SeoMetadata> SeoMetadata => Set<SeoMetadata>();

    public DbSet<HelpRequest> HelpRequests => Set<HelpRequest>();
    public DbSet<HelpRequestStatusHistory> HelpRequestStatusHistories => Set<HelpRequestStatusHistory>();
    public DbSet<HelpRequestDocument> HelpRequestDocuments => Set<HelpRequestDocument>();
    public DbSet<InternalCaseNote> InternalCaseNotes => Set<InternalCaseNote>();
    public DbSet<AdmissionRecord> AdmissionRecords => Set<AdmissionRecord>();

    public DbSet<FundraisingCampaign> FundraisingCampaigns => Set<FundraisingCampaign>();
    public DbSet<FundraisingCampaignMedia> FundraisingCampaignMedia => Set<FundraisingCampaignMedia>();
    public DbSet<Donor> Donors => Set<Donor>();
    public DbSet<Donation> Donations => Set<Donation>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<PaymentWebhookEvent> PaymentWebhookEvents => Set<PaymentWebhookEvent>();
    public DbSet<DonationReceipt> DonationReceipts => Set<DonationReceipt>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
    public DbSet<Expense> Expenses => Set<Expense>();

    public DbSet<Volunteer> Volunteers => Set<Volunteer>();
    public DbSet<VolunteerSkill> VolunteerSkills => Set<VolunteerSkill>();
    public DbSet<VolunteerAvailability> VolunteerAvailabilities => Set<VolunteerAvailability>();
    public DbSet<VolunteerAttendance> VolunteerAttendances => Set<VolunteerAttendance>();
    public DbSet<VolunteerAssignment> VolunteerAssignments => Set<VolunteerAssignment>();
    public DbSet<VolunteerStatusHistory> VolunteerStatusHistories => Set<VolunteerStatusHistory>();

    public DbSet<WelfareDrive> WelfareDrives => Set<WelfareDrive>();
    public DbSet<WelfareDriveCoordinator> WelfareDriveCoordinators => Set<WelfareDriveCoordinator>();
    public DbSet<WelfareDriveMedia> WelfareDriveMedia => Set<WelfareDriveMedia>();
    public DbSet<WelfareDriveParticipation> WelfareDriveParticipations => Set<WelfareDriveParticipation>();
    public DbSet<WelfareDriveImpact> WelfareDriveImpacts => Set<WelfareDriveImpact>();

    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Inquiry> Inquiries => Set<Inquiry>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ContentRevision> ContentRevisions => Set<ContentRevision>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        builder.Entity<ApplicationUser>().ToTable("Users");
        builder.Entity<IdentityRole<Guid>>().ToTable("Roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");

        // Keep the composite primary keys on UserLogins and UserTokens inside
        // SQL Server's 900-byte clustered index limit (128 nvarchar = 256 bytes).
        builder.Entity<IdentityUserLogin<Guid>>(b =>
        {
            b.Property(x => x.LoginProvider).HasMaxLength(128);
            b.Property(x => x.ProviderKey).HasMaxLength(128);
        });
        builder.Entity<IdentityUserToken<Guid>>(b =>
        {
            b.Property(x => x.LoginProvider).HasMaxLength(128);
            b.Property(x => x.Name).HasMaxLength(128);
        });

        // Soft-delete filters for every soft-deletable aggregate root.
        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            if (typeof(SoftDeletableEntity).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = System.Linq.Expressions.Expression.Parameter(entityType.ClrType, "e");
                var body = System.Linq.Expressions.Expression.Equal(
                    System.Linq.Expressions.Expression.Property(parameter, nameof(SoftDeletableEntity.IsDeleted)),
                    System.Linq.Expressions.Expression.Constant(false));
                builder.Entity(entityType.ClrType).HasQueryFilter(System.Linq.Expressions.Expression.Lambda(body, parameter));
            }
        }
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        TouchTimestamps();
        GuardAuditLog();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        TouchTimestamps();
        GuardAuditLog();
        return base.SaveChanges();
    }

    // Audit history is append-only: no code path may rewrite or remove an entry.
    private void GuardAuditLog()
    {
        foreach (var entry in ChangeTracker.Entries<AuditLog>())
        {
            if (entry.State is EntityState.Modified or EntityState.Deleted)
            {
                throw new InvalidOperationException(
                    "Audit log entries are append-only and cannot be modified or deleted.");
            }
        }
    }

    private void TouchTimestamps()
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.CreatedAtUtc == default) entry.Entity.CreatedAtUtc = DateTime.UtcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAtUtc = DateTime.UtcNow;
            }
        }
    }
}
