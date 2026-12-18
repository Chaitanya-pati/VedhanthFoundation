using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VedhanthFoundation.Models.Entities;

namespace VedhanthFoundation.Data.Configurations;

public class HelpRequestConfiguration : IEntityTypeConfiguration<HelpRequest>
{
    public void Configure(EntityTypeBuilder<HelpRequest> b)
    {
        b.HasIndex(x => x.ReferenceNumber).IsUnique();
        b.HasIndex(x => x.Status);
        b.HasIndex(x => x.SubmittedAtUtc);
        b.HasIndex(x => x.ApplicantPhone);
        b.HasIndex(x => new { x.Status, x.SubmittedAtUtc });
        b.HasIndex(x => new { x.Category, x.SubmittedAtUtc });
        b.Property(x => x.ReferenceNumber).IsRequired().HasMaxLength(40);
        b.Property(x => x.TrackingTokenHash).IsRequired().HasMaxLength(200);

        b.HasOne(x => x.AssignedCoordinator)
            .WithMany()
            .HasForeignKey(x => x.AssignedCoordinatorId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasMany(x => x.StatusHistory)
            .WithOne(x => x.HelpRequest)
            .HasForeignKey(x => x.HelpRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasMany(x => x.Documents)
            .WithOne(x => x.HelpRequest)
            .HasForeignKey(x => x.HelpRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasMany(x => x.CaseNotes)
            .WithOne(x => x.HelpRequest)
            .HasForeignKey(x => x.HelpRequestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class CampaignConfiguration : IEntityTypeConfiguration<FundraisingCampaign>
{
    public void Configure(EntityTypeBuilder<FundraisingCampaign> b)
    {
        b.HasIndex(x => x.Slug).IsUnique().HasFilter("[Slug] IS NOT NULL");
        b.HasIndex(x => new { x.Status, x.CampaignState });
        b.HasIndex(x => new { x.ShowOnWebsite, x.DisplayOrder });
        b.Property(x => x.ShowOnWebsite).HasDefaultValue(true);
        b.Property(x => x.TargetAmount).HasPrecision(18, 2);
        b.Property(x => x.RaisedAmount).HasPrecision(18, 2);
        b.Property(x => x.Currency).HasMaxLength(3);

        b.HasMany(x => x.Donations)
            .WithOne(x => x.Campaign)
            .HasForeignKey(x => x.CampaignId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Media)
            .WithOne(x => x.Campaign)
            .HasForeignKey(x => x.CampaignId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class DonationConfiguration : IEntityTypeConfiguration<Donation>
{
    public void Configure(EntityTypeBuilder<Donation> b)
    {
        b.HasIndex(x => x.ReceiptNumber).IsUnique();
        b.HasIndex(x => x.ReceivedAtUtc);
        b.HasIndex(x => x.Status);
        b.HasIndex(x => new { x.Status, x.ReceivedAtUtc });
        b.HasIndex(x => new { x.CampaignId, x.Status });
        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.Property(x => x.Currency).HasMaxLength(3);

        b.HasOne(x => x.Donor)
            .WithMany(x => x.Donations)
            .HasForeignKey(x => x.DonorId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Transactions)
            .WithOne(x => x.Donation)
            .HasForeignKey(x => x.DonationId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Receipt)
            .WithOne(x => x.Donation)
            .HasForeignKey<DonationReceipt>(x => x.DonationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> b)
    {
        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.HasIndex(x => new { x.Provider, x.ProviderReference });
    }
}

public class DonationReceiptConfiguration : IEntityTypeConfiguration<DonationReceipt>
{
    public void Configure(EntityTypeBuilder<DonationReceipt> b)
    {
        b.HasIndex(x => x.ReceiptNumber).IsUnique();
    }
}

public class VolunteerConfiguration : IEntityTypeConfiguration<Volunteer>
{
    public void Configure(EntityTypeBuilder<Volunteer> b)
    {
        b.HasIndex(x => x.ReferenceNumber).IsUnique();
        b.HasIndex(x => x.Status);
        b.HasIndex(x => new { x.Status, x.AppliedAtUtc });
        b.HasIndex(x => x.ApprovedAtUtc);
        b.HasOne(x => x.Coordinator)
            .WithMany()
            .HasForeignKey(x => x.CoordinatorId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasMany(x => x.Skills).WithOne(x => x.Volunteer)
            .HasForeignKey(x => x.VolunteerId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Availability).WithOne(x => x.Volunteer)
            .HasForeignKey(x => x.VolunteerId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Assignments).WithOne(x => x.Volunteer)
            .HasForeignKey(x => x.VolunteerId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.StatusHistory).WithOne(x => x.Volunteer)
            .HasForeignKey(x => x.VolunteerId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Attendance).WithOne(x => x.Volunteer)
            .HasForeignKey(x => x.VolunteerId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class VolunteerAttendanceConfiguration : IEntityTypeConfiguration<VolunteerAttendance>
{
    public void Configure(EntityTypeBuilder<VolunteerAttendance> b)
    {
        b.Property(x => x.Hours).HasPrecision(5, 2);
        b.HasIndex(x => new { x.VolunteerId, x.AttendanceDate });
        b.HasOne(x => x.Assignment).WithMany()
            .HasForeignKey(x => x.AssignmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Drive).WithMany()
            .HasForeignKey(x => x.DriveId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class WelfareDriveConfiguration : IEntityTypeConfiguration<WelfareDrive>
{
    public void Configure(EntityTypeBuilder<WelfareDrive> b)
    {
        b.HasIndex(x => x.Slug).IsUnique().HasFilter("[Slug] IS NOT NULL");
        b.HasIndex(x => new { x.Status, x.DriveState });
        b.HasIndex(x => new { x.ShowOnWebsite, x.DisplayOrder });
        b.Property(x => x.ShowOnWebsite).HasDefaultValue(true);
        b.HasIndex(x => new { x.DriveState, x.StartedAtUtc });
        b.HasIndex(x => x.CompletedAtUtc);
        b.HasIndex(x => new { x.Category, x.StartedAtUtc });
        b.HasMany(x => x.Media).WithOne(x => x.Drive)
            .HasForeignKey(x => x.DriveId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Participants).WithOne(x => x.Drive)
            .HasForeignKey(x => x.DriveId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Impacts).WithOne(x => x.Drive)
            .HasForeignKey(x => x.DriveId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Coordinators).WithOne(x => x.Drive)
            .HasForeignKey(x => x.DriveId).OnDelete(DeleteBehavior.Cascade);
        b.Property(x => x.InternalNotes).HasMaxLength(4000);
        b.HasIndex(x => x.Category);
    }
}

public class ContentConfiguration : IEntityTypeConfiguration<WelfareService>, IEntityTypeConfiguration<Trustee>
{
    void IEntityTypeConfiguration<WelfareService>.Configure(EntityTypeBuilder<WelfareService> b)
    {
        b.HasIndex(x => x.Slug).IsUnique().HasFilter("[Slug] IS NOT NULL");
        b.HasOne(x => x.CoverMedia).WithMany().HasForeignKey(x => x.CoverMediaId).OnDelete(DeleteBehavior.SetNull);
    }

    void IEntityTypeConfiguration<Trustee>.Configure(EntityTypeBuilder<Trustee> b)
    {
        b.HasIndex(x => x.DisplayOrder);
        b.HasOne(x => x.PhotoMedia).WithMany().HasForeignKey(x => x.PhotoMediaId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.HasIndex(x => x.OccurredAtUtc);
        b.HasIndex(x => new { x.EntityType, x.EntityId });
        b.HasIndex(x => x.UserId);
        b.HasIndex(x => new { x.Action, x.OccurredAtUtc });
        b.HasIndex(x => new { x.Outcome, x.OccurredAtUtc });
        b.HasIndex(x => x.CorrelationId);
    }
}

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.HasIndex(x => new { x.RecipientUserId, x.IsRead });
        b.HasOne(x => x.Recipient).WithMany().HasForeignKey(x => x.RecipientUserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class SeoMetadataConfiguration : IEntityTypeConfiguration<SeoMetadata>
{
    public void Configure(EntityTypeBuilder<SeoMetadata> b)
    {
        b.HasIndex(x => x.RouteKey).IsUnique();
    }
}

public class ExpenseCategoryConfiguration : IEntityTypeConfiguration<ExpenseCategory>
{
    public void Configure(EntityTypeBuilder<ExpenseCategory> b)
    {
        b.HasIndex(x => x.Name).IsUnique().HasFilter("[IsDeleted] = 0");
        b.HasIndex(x => new { x.IsActive, x.DisplayOrder });
        b.Property(x => x.Name).IsRequired().HasMaxLength(80);
        b.Property(x => x.Description).HasMaxLength(300);
    }
}

public class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> b)
    {
        b.HasIndex(x => x.VoucherNumber).IsUnique();
        b.HasIndex(x => x.Status);
        b.HasIndex(x => x.CategoryId);
        b.HasIndex(x => x.CampaignId);
        b.HasIndex(x => x.IncurredOnUtc);
        b.HasIndex(x => new { x.Status, x.IncurredOnUtc });
        b.Property(x => x.VoucherNumber).IsRequired().HasMaxLength(40);
        b.Property(x => x.Title).IsRequired().HasMaxLength(200);
        b.Property(x => x.PayeeName).IsRequired().HasMaxLength(200);
        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.Property(x => x.Currency).IsRequired().HasMaxLength(3);

        b.HasOne(x => x.Category)
            .WithMany(c => c.Expenses)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Campaign)
            .WithMany()
            .HasForeignKey(x => x.CampaignId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
