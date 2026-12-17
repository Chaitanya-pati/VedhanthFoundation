using System.ComponentModel.DataAnnotations;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Models.Entities;

public class FundraisingCampaign : PublishableEntity
{
    [MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(300)] public string? Tagline { get; set; }
    [MaxLength(8000)] public string? Story { get; set; }
    [MaxLength(2000)] public string? ShortDescription { get; set; }
    public Guid? CoverMediaId { get; set; }
    public MediaAsset? CoverMedia { get; set; }
    public decimal TargetAmount { get; set; }
    public decimal RaisedAmount { get; set; }
    [MaxLength(20)] public string Currency { get; set; } = "INR";
    public int DonorCount { get; set; }
    public CampaignStatus CampaignState { get; set; } = CampaignStatus.Draft;
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    public bool IsUrgent { get; set; }
    public bool DonationsEnabled { get; set; } = true;
    public bool ShowOnWebsite { get; set; } = true;
    [MaxLength(450)] public string? OwnerUserId { get; set; }
    public ICollection<Donation> Donations { get; set; } = new List<Donation>();
    public ICollection<FundraisingCampaignMedia> Media { get; set; } = new List<FundraisingCampaignMedia>();
}

public class FundraisingCampaignMedia : BaseEntity
{
    public Guid CampaignId { get; set; }
    public FundraisingCampaign Campaign { get; set; } = null!;
    public Guid MediaAssetId { get; set; }
    public MediaAsset MediaAsset { get; set; } = null!;
    [MaxLength(300)] public string? Caption { get; set; }
    public int DisplayOrder { get; set; }

    /// <summary>True when a person in the photograph can be identified (face, name tag, number plate…).</summary>
    public bool ShowsIdentifiablePeople { get; set; }

    /// <summary>True when the photograph includes anyone under 18.</summary>
    public bool IncludesMinors { get; set; }

    /// <summary>Written consent to publish is on file and covers every identifiable person.</summary>
    public bool PublicationConsentVerified { get; set; }

    [MaxLength(200)] public string? ConsentReference { get; set; }
    public DateTime? ConsentVerifiedAtUtc { get; set; }

    /// <summary>Safe to show on the public site: no identifiable people, or verified consent.</summary>
    public bool IsPublishableImage => !ShowsIdentifiablePeople || PublicationConsentVerified;
}

public class Donor : ConcurrencyTrackedEntity
{
    [MaxLength(200)] public string DisplayName { get; set; } = string.Empty;
    [MaxLength(200)] public string? Email { get; set; }
    [MaxLength(40)] public string? Phone { get; set; }
    [MaxLength(300)] public string? AddressLine { get; set; }
    [MaxLength(120)] public string? City { get; set; }
    [MaxLength(120)] public string? State { get; set; }
    [MaxLength(20)] public string? PostalCode { get; set; }
    [MaxLength(40)] public string? PanNumber { get; set; }
    public bool IsAnonymous { get; set; }
    public bool WantsUpdates { get; set; }
    public bool IsRecurringDonor { get; set; }
    public ICollection<Donation> Donations { get; set; } = new List<Donation>();
}

public class Donation : ConcurrencyTrackedEntity
{
    [MaxLength(40)] public string ReceiptNumber { get; set; } = string.Empty;
    public Guid? DonorId { get; set; }
    public Donor? Donor { get; set; }
    public Guid? CampaignId { get; set; }
    public FundraisingCampaign? Campaign { get; set; }
    public decimal Amount { get; set; }
    [MaxLength(20)] public string Currency { get; set; } = "INR";
    public DonationStatus Status { get; set; } = DonationStatus.Pending;
    [MaxLength(60)] public string? Purpose { get; set; }
    [MaxLength(2000)] public string? DedicationNote { get; set; }
    public bool IsAnonymous { get; set; }
    public bool Wants80GReceipt { get; set; }
    public DateTime? ReceivedAtUtc { get; set; }
    [MaxLength(450)] public string? RecordedByUserId { get; set; }
    public DateTime? ReversedAtUtc { get; set; }
    [MaxLength(500)] public string? ReversalReason { get; set; }
    public ICollection<PaymentTransaction> Transactions { get; set; } = new List<PaymentTransaction>();
    public DonationReceipt? Receipt { get; set; }
}

public class PaymentTransaction : ConcurrencyTrackedEntity
{
    public Guid DonationId { get; set; }
    public Donation Donation { get; set; } = null!;
    [MaxLength(80)] public string Provider { get; set; } = "manual";
    [MaxLength(200)] public string? ProviderReference { get; set; }
    [MaxLength(120)] public string? ProviderOrderId { get; set; }
    [MaxLength(120)] public string? ProviderPaymentId { get; set; }
    public decimal Amount { get; set; }
    [MaxLength(20)] public string Currency { get; set; } = "INR";
    public PaymentStatus Status { get; set; } = PaymentStatus.Initiated;
    [MaxLength(2000)] public string? FailureReason { get; set; }
    public DateTime? ProcessedAtUtc { get; set; }
}

public class PaymentWebhookEvent : BaseEntity
{
    [MaxLength(80)] public string Provider { get; set; } = string.Empty;
    [MaxLength(200)] public string EventId { get; set; } = string.Empty;
    [MaxLength(120)] public string? EventType { get; set; }
    [MaxLength(8000)] public string? PayloadHash { get; set; }
    public bool SignatureVerified { get; set; }
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAtUtc { get; set; }
    [MaxLength(1000)] public string? ProcessingResult { get; set; }
}

public class DonationReceipt : ConcurrencyTrackedEntity
{
    public Guid DonationId { get; set; }
    public Donation Donation { get; set; } = null!;
    [MaxLength(40)] public string ReceiptNumber { get; set; } = string.Empty;
    [MaxLength(300)] public string? IssuedToName { get; set; }
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(500)] public string? PdfPath { get; set; }
    public bool Is80G { get; set; }
    public bool IsVoided { get; set; }
    [MaxLength(500)] public string? VoidReason { get; set; }
}
