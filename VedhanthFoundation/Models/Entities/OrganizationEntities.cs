using System.ComponentModel.DataAnnotations;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Models.Entities;

/// <summary>Single-row organisation identity. Values come from approved source material only.</summary>
public class OrganizationProfile : ConcurrencyTrackedEntity
{
    [MaxLength(200)] public string LegalName { get; set; } = string.Empty;
    [MaxLength(200)] public string? DisplayName { get; set; }
    [MaxLength(100)] public string? RegistrationNumber { get; set; }
    [MaxLength(100)] public string? TaxExemptionReference { get; set; }
    [MaxLength(200)] public string? FoundedNote { get; set; }
    [MaxLength(2000)] public string? MissionStatement { get; set; }
    [MaxLength(2000)] public string? VisionStatement { get; set; }
    [MaxLength(4000)] public string? AboutSummary { get; set; }
    [MaxLength(300)] public string? AddressLine1 { get; set; }
    [MaxLength(300)] public string? AddressLine2 { get; set; }
    [MaxLength(120)] public string? City { get; set; }
    [MaxLength(120)] public string? State { get; set; }
    [MaxLength(20)] public string? PostalCode { get; set; }
    [MaxLength(120)] public string? Country { get; set; }
    [MaxLength(40)] public string? PrimaryPhone { get; set; }
    [MaxLength(40)] public string? SecondaryPhone { get; set; }
    [MaxLength(200)] public string? PublicEmail { get; set; }
    [MaxLength(500)] public string? MapEmbedUrl { get; set; }
    [MaxLength(300)] public string? OfficeHours { get; set; }
    public DateTime? LastReviewedAtUtc { get; set; }
}

public class SiteSetting : ConcurrencyTrackedEntity
{
    [MaxLength(120)] public string Key { get; set; } = string.Empty;
    [MaxLength(4000)] public string Value { get; set; } = string.Empty;
    [MaxLength(300)] public string? Description { get; set; }
    [MaxLength(40)] public string ValueType { get; set; } = "string";
    public bool IsPublic { get; set; } = true;
}

public class NavigationItem : ConcurrencyTrackedEntity
{
    [MaxLength(120)] public string Label { get; set; } = string.Empty;
    [MaxLength(300)] public string Url { get; set; } = string.Empty;
    [MaxLength(60)] public string Area { get; set; } = "Public";
    public Guid? ParentId { get; set; }
    public NavigationItem? Parent { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsVisible { get; set; } = true;
    public bool OpenInNewTab { get; set; }
    [MaxLength(60)] public string? IconName { get; set; }
}

public class HeroContent : PublishableEntity
{
    [MaxLength(200)] public string Heading { get; set; } = string.Empty;
    [MaxLength(300)] public string? Subheading { get; set; }
    [MaxLength(600)] public string? Description { get; set; }
    [MaxLength(80)] public string? PrimaryCtaLabel { get; set; }
    [MaxLength(300)] public string? PrimaryCtaUrl { get; set; }
    [MaxLength(80)] public string? SecondaryCtaLabel { get; set; }
    [MaxLength(300)] public string? SecondaryCtaUrl { get; set; }
    public Guid? BackgroundMediaId { get; set; }
    public MediaAsset? BackgroundMedia { get; set; }
    [MaxLength(300)] public string? TrustNote { get; set; }
}

public class WelfareService : PublishableEntity
{
    [MaxLength(160)] public string Title { get; set; } = string.Empty;
    [MaxLength(200)] public string? Tagline { get; set; }
    [MaxLength(4000)] public string? Summary { get; set; }
    [MaxLength(8000)] public string? Description { get; set; }
    [MaxLength(60)] public string? IconName { get; set; }
    [MaxLength(20)] public string? AccentColor { get; set; }
    public Guid? CoverMediaId { get; set; }
    public MediaAsset? CoverMedia { get; set; }
    [MaxLength(300)] public string? CtaLabel { get; set; }
    [MaxLength(300)] public string? CtaUrl { get; set; }
    public AssistanceCategory? Category { get; set; }
}

public class Trustee : PublishableEntity
{
    [MaxLength(160)] public string FullName { get; set; } = string.Empty;
    [MaxLength(160)] public string? Role { get; set; }
    [MaxLength(2000)] public string? Biography { get; set; }
    public Guid? PhotoMediaId { get; set; }
    public MediaAsset? PhotoMedia { get; set; }
    [MaxLength(200)] public string? LinkedInUrl { get; set; }
    public bool IsLeadership { get; set; }
}

public class ImpactStatistic : PublishableEntity
{
    [MaxLength(120)] public string Label { get; set; } = string.Empty;
    [MaxLength(60)] public string Value { get; set; } = string.Empty;
    [MaxLength(40)] public string? Suffix { get; set; }
    [MaxLength(200)] public string? Context { get; set; }
    public DateTime? VerifiedOnUtc { get; set; }
    [MaxLength(200)] public string? SourceReference { get; set; }
    public bool IsVerified { get; set; }
}

public class Testimonial : PublishableEntity
{
    [MaxLength(2000)] public string Quote { get; set; } = string.Empty;
    [MaxLength(160)] public string? AuthorName { get; set; }
    [MaxLength(160)] public string? AuthorRole { get; set; }
    [MaxLength(300)] public string? ConsentReference { get; set; }
    public Guid? PhotoMediaId { get; set; }
    public MediaAsset? PhotoMedia { get; set; }
}

public class MediaAsset : ConcurrencyTrackedEntity
{
    [MaxLength(300)] public string FileName { get; set; } = string.Empty;
    [MaxLength(500)] public string RelativePath { get; set; } = string.Empty;
    [MaxLength(160)] public string? Title { get; set; }
    [MaxLength(400)] public string? AltText { get; set; }
    [MaxLength(120)] public string? MimeType { get; set; }
    public long SizeBytes { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public MediaKind Kind { get; set; } = MediaKind.Image;
    [MaxLength(300)] public string? Credit { get; set; }
    [MaxLength(300)] public string? CreditUrl { get; set; }
    public bool IsApprovedForPublicUse { get; set; }
}

public class CertificationDocument : PublishableEntity
{
    [MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(120)] public string? ReferenceNumber { get; set; }
    [MaxLength(200)] public string? IssuingAuthority { get; set; }
    public DateTime? ValidFromUtc { get; set; }
    public DateTime? ValidToUtc { get; set; }
    public Guid? DocumentMediaId { get; set; }
    public MediaAsset? DocumentMedia { get; set; }
    [MaxLength(120)] public string? BadgeLabel { get; set; }
    public bool IsVerified { get; set; }
}

public class TransparencyDocument : PublishableEntity
{
    [MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(200)] public string? Category { get; set; }
    [MaxLength(2000)] public string? Summary { get; set; }
    public Guid? DocumentMediaId { get; set; }
    public MediaAsset? DocumentMedia { get; set; }
    public DateTime? PeriodFromUtc { get; set; }
    public DateTime? PeriodToUtc { get; set; }
}

public class SeoMetadata : ConcurrencyTrackedEntity
{
    [MaxLength(300)] public string RouteKey { get; set; } = string.Empty;
    [MaxLength(200)] public string? Title { get; set; }
    [MaxLength(400)] public string? Description { get; set; }
    [MaxLength(400)] public string? Keywords { get; set; }
    [MaxLength(500)] public string? OpenGraphImageUrl { get; set; }
    public bool NoIndex { get; set; }
}
