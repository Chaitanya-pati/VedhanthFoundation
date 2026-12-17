using System.ComponentModel.DataAnnotations;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Models.Entities;

public class WelfareDrive : PublishableEntity
{
    [MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(300)] public string? Tagline { get; set; }
    [MaxLength(8000)] public string? Story { get; set; }
    [MaxLength(4000)] public string? Summary { get; set; }
    [MaxLength(300)] public string? Location { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DriveStatus DriveState { get; set; } = DriveStatus.Draft;
    public Guid? CoverMediaId { get; set; }
    public MediaAsset? CoverMedia { get; set; }
    public AssistanceCategory? Category { get; set; }
    public bool RequiresSafeguarding { get; set; }
    public bool ShowOnWebsite { get; set; } = true;
    [MaxLength(4000)] public string? InternalNotes { get; set; }
    public ICollection<WelfareDriveMedia> Media { get; set; } = new List<WelfareDriveMedia>();
    public ICollection<WelfareDriveParticipation> Participants { get; set; } = new List<WelfareDriveParticipation>();
    public ICollection<WelfareDriveImpact> Impacts { get; set; } = new List<WelfareDriveImpact>();
    public ICollection<WelfareDriveCoordinator> Coordinators { get; set; } = new List<WelfareDriveCoordinator>();
}

public class WelfareDriveCoordinator : BaseEntity
{
    public Guid DriveId { get; set; }
    public WelfareDrive Drive { get; set; } = null!;
    public Guid? UserId { get; set; }
    [MaxLength(200)] public string DisplayName { get; set; } = string.Empty;
    [MaxLength(200)] public string? ContactEmail { get; set; }
    [MaxLength(100)] public string? Responsibility { get; set; }
}

public class WelfareDriveMedia : BaseEntity
{
    public Guid DriveId { get; set; }
    public WelfareDrive Drive { get; set; } = null!;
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

public class WelfareDriveParticipation : ConcurrencyTrackedEntity
{
    public Guid DriveId { get; set; }
    public WelfareDrive Drive { get; set; } = null!;
    public Guid? VolunteerId { get; set; }
    public Volunteer? Volunteer { get; set; }
    public Guid? HelpRequestId { get; set; }
    public HelpRequest? HelpRequest { get; set; }
    [MaxLength(200)] public string? ParticipantLabel { get; set; }
    [MaxLength(40)] public string? Role { get; set; }
    public DateTime? ParticipatedAtUtc { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
}

public class WelfareDriveImpact : BaseEntity
{
    public Guid DriveId { get; set; }
    public WelfareDrive Drive { get; set; } = null!;
    [MaxLength(200)] public string Metric { get; set; } = string.Empty;
    [MaxLength(60)] public string Value { get; set; } = string.Empty;
    [MaxLength(40)] public string? Unit { get; set; }
    [MaxLength(300)] public string? SourceReference { get; set; }
    public bool IsVerified { get; set; }

    /// <summary>
    /// Included in foundation-wide impact totals. Left false when the same beneficiaries
    /// are already counted by another drive or metric; a DeduplicationKey groups entries
    /// describing the same people so totals never double count.
    /// </summary>
    public bool CountsTowardTotals { get; set; }

    [MaxLength(100)] public string? DeduplicationKey { get; set; }
}
