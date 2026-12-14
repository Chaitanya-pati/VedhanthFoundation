using System.ComponentModel.DataAnnotations;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Models.Entities;

public class HelpRequest : ConcurrencyTrackedEntity
{
    [MaxLength(40)] public string ReferenceNumber { get; set; } = string.Empty;
    [MaxLength(200)] public string TrackingTokenHash { get; set; } = string.Empty;
    [MaxLength(300)] public string ApplicantName { get; set; } = string.Empty;
    [MaxLength(40)] public string ApplicantPhone { get; set; } = string.Empty;
    [MaxLength(200)] public string? ApplicantEmail { get; set; }
    public int? ApplicantAge { get; set; }
    public Gender Gender { get; set; } = Gender.NotSpecified;
    [MaxLength(300)] public string? GuardianName { get; set; }
    [MaxLength(40)] public string? GuardianPhone { get; set; }
    [MaxLength(300)] public string? GuardianRelation { get; set; }
    [MaxLength(300)] public string? AddressLine1 { get; set; }
    [MaxLength(120)] public string? City { get; set; }
    [MaxLength(120)] public string? State { get; set; }
    [MaxLength(20)] public string? PostalCode { get; set; }
    public AssistanceCategory Category { get; set; }
    public UrgencyLevel Urgency { get; set; } = UrgencyLevel.Normal;
    [MaxLength(4000)] public string RequestSummary { get; set; } = string.Empty;
    [MaxLength(8000)] public string? HouseholdDetails { get; set; }
    [MaxLength(8000)] public string? AssistanceRequired { get; set; }
    public ContactPreference PreferredContact { get; set; } = ContactPreference.Phone;
    public HelpRequestStatus Status { get; set; } = HelpRequestStatus.Submitted;
    public bool ConsentGiven { get; set; }
    public DateTime? ConsentAtUtc { get; set; }
    public Guid? AssignedCoordinatorId { get; set; }
    public ApplicationUser? AssignedCoordinator { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    [MaxLength(120)] public string? PublicMessage { get; set; }
    public bool IsDuplicateSuspect { get; set; }
    public int SubmissionCount { get; set; } = 1;
    [MaxLength(80)] public string? SourceChannel { get; set; } = "web";

    public ICollection<HelpRequestStatusHistory> StatusHistory { get; set; } = new List<HelpRequestStatusHistory>();
    public ICollection<HelpRequestDocument> Documents { get; set; } = new List<HelpRequestDocument>();
    public ICollection<InternalCaseNote> CaseNotes { get; set; } = new List<InternalCaseNote>();
    public AdmissionRecord? Admission { get; set; }
}

public class HelpRequestStatusHistory : BaseEntity
{
    public Guid HelpRequestId { get; set; }
    public HelpRequest HelpRequest { get; set; } = null!;
    public HelpRequestStatus FromStatus { get; set; }
    public HelpRequestStatus ToStatus { get; set; }
    [MaxLength(1200)] public string? PublicNote { get; set; }
    [MaxLength(2000)] public string? InternalNote { get; set; }
    [MaxLength(450)] public string? ChangedByUserId { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
}

public class HelpRequestDocument : SoftDeletableEntity
{
    public Guid HelpRequestId { get; set; }
    public HelpRequest HelpRequest { get; set; } = null!;
    [MaxLength(300)] public string FileName { get; set; } = string.Empty;
    [MaxLength(500)] public string StoragePath { get; set; } = string.Empty;
    [MaxLength(120)] public string? MimeType { get; set; }
    public long SizeBytes { get; set; }
    [MaxLength(120)] public string? DocumentType { get; set; }
    [MaxLength(450)] public string? UploadedByUserId { get; set; }
    public bool IsSensitive { get; set; } = true;
}

public class InternalCaseNote : BaseEntity
{
    public Guid HelpRequestId { get; set; }
    public HelpRequest HelpRequest { get; set; } = null!;
    [MaxLength(4000)] public string Note { get; set; } = string.Empty;
    [MaxLength(450)] public string AuthorUserId { get; set; } = string.Empty;
    [MaxLength(160)] public string? AuthorName { get; set; }
    public bool IsPinned { get; set; }
}

public class AdmissionRecord : ConcurrencyTrackedEntity
{
    public Guid HelpRequestId { get; set; }
    public HelpRequest HelpRequest { get; set; } = null!;
    [MaxLength(40)] public string AdmissionNumber { get; set; } = string.Empty;
    public DateTime? ApprovedAtUtc { get; set; }
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime? AdmissionScheduledAtUtc { get; set; }
    public DateTime? AdmissionCompletedAtUtc { get; set; }
    [MaxLength(300)] public string? FacilityName { get; set; }
    [MaxLength(2000)] public string? DecisionNotes { get; set; }
    [MaxLength(2000)] public string? RejectionReason { get; set; }
    [MaxLength(300)] public string? ReferralDestination { get; set; }
    [MaxLength(2000)] public string? CompletionSummary { get; set; }
}
