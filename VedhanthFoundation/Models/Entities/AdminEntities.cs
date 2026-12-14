using System.ComponentModel.DataAnnotations;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Models.Entities;

public class Notification : BaseEntity
{
    public Guid? RecipientUserId { get; set; }
    public ApplicationUser? Recipient { get; set; }
    [MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(1000)] public string Message { get; set; } = string.Empty;
    public NotificationType Type { get; set; } = NotificationType.System;
    [MaxLength(300)] public string? LinkUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAtUtc { get; set; }
    [MaxLength(120)] public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
}

/// <summary>Append-only audit trail. Never updated or deleted.</summary>
public class AuditLog : BaseEntity
{
    [MaxLength(450)] public string? UserId { get; set; }
    [MaxLength(200)] public string? UserDisplayName { get; set; }
    public AuditAction Action { get; set; }
    [MaxLength(120)] public string EntityType { get; set; } = string.Empty;
    [MaxLength(120)] public string? EntityId { get; set; }
    [MaxLength(2000)] public string? Summary { get; set; }
    [MaxLength(8000)] public string? ChangesJson { get; set; }
    [MaxLength(200)] public string? IpAddress { get; set; }
    [MaxLength(500)] public string? UserAgent { get; set; }
    public AuditOutcome Outcome { get; set; } = AuditOutcome.Success;
    [MaxLength(64)] public string? CorrelationId { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}

public class ContentRevision : BaseEntity
{
    [MaxLength(120)] public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    [MaxLength(450)] public string? EditedByUserId { get; set; }
    [MaxLength(160)] public string? EditedByName { get; set; }
    [MaxLength(2000)] public string? ChangeSummary { get; set; }
    [MaxLength(100000)] public string? SnapshotJson { get; set; }
    public int RevisionNumber { get; set; }
}
