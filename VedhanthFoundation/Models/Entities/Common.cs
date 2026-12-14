using System.ComponentModel.DataAnnotations;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Models.Entities;

public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}

public abstract class SoftDeletableEntity : BaseEntity
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
}

public abstract class ConcurrencyTrackedEntity : SoftDeletableEntity
{
    [Timestamp]
    public byte[]? RowVersion { get; set; }
}

/// <summary>Public-facing content that follows an editorial workflow.</summary>
public abstract class PublishableEntity : ConcurrencyTrackedEntity
{
    public ContentStatus Status { get; set; } = ContentStatus.Draft;
    public DateTime? PublishedAtUtc { get; set; }
    public string? PublishedByUserId { get; set; }
    public bool IsFeatured { get; set; }
    public int DisplayOrder { get; set; }
    public string? SeoTitle { get; set; }
    public string? SeoDescription { get; set; }
    public string? Slug { get; set; }
}
