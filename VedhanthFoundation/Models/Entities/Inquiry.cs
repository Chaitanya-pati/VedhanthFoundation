using System.ComponentModel.DataAnnotations;
using VedhanthFoundation.Models.Entities;

namespace VedhanthFoundation.Models.Entities;

/// <summary>
/// A website inquiry. It is never shown as a record in the admin area: the only delivery
/// is the email sent to the office address configured on the App Settings page.
/// </summary>
public class Inquiry : BaseEntity
{
    [MaxLength(120)] public string Name { get; set; } = string.Empty;
    [MaxLength(200)] public string Email { get; set; } = string.Empty;
    [MaxLength(20)] public string? Phone { get; set; }
    [MaxLength(40)] public string Topic { get; set; } = "General";
    [MaxLength(4000)] public string Message { get; set; } = string.Empty;
    [MaxLength(45)] public string? IpAddress { get; set; }
    public InquiryDelivery DeliveryState { get; set; } = InquiryDelivery.Pending;
    public string? DeliveryError { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }
}

public enum InquiryDelivery
{
    Pending = 0,
    Delivered = 1,
    Failed = 2
}
