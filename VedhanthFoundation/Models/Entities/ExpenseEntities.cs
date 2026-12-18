using System.ComponentModel.DataAnnotations;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Models.Entities;

/// <summary>Configurable expense head. Categories are deactivated, never deleted, once used.</summary>
public class ExpenseCategory : ConcurrencyTrackedEntity
{
    [MaxLength(80)] public string Name { get; set; } = string.Empty;
    [MaxLength(300)] public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}

/// <summary>
/// An institutional expense recorded against a category and, optionally, a fundraising
/// campaign. Rows move Pending -> Approved -> Paid, or are Rejected / Voided with a reason;
/// every step is kept for the audit trail.
/// </summary>
public class Expense : ConcurrencyTrackedEntity
{
    [MaxLength(40)] public string VoucherNumber { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public ExpenseCategory? Category { get; set; }
    [MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(200)] public string PayeeName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    [MaxLength(3)] public string Currency { get; set; } = "INR";
    public ExpensePaymentMethod PaymentMethod { get; set; } = ExpensePaymentMethod.BankTransfer;
    [MaxLength(120)] public string? PaymentReference { get; set; }
    public DateTime IncurredOnUtc { get; set; }
    public ExpenseStatus Status { get; set; } = ExpenseStatus.Pending;
    public Guid? CampaignId { get; set; }
    public FundraisingCampaign? Campaign { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
    [MaxLength(450)] public string? RecordedByUserId { get; set; }
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    [MaxLength(450)] public string? PaidByUserId { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    [MaxLength(500)] public string? RejectionReason { get; set; }
    [MaxLength(500)] public string? VoidReason { get; set; }
    public DateTime? VoidedAtUtc { get; set; }
}

public static class ExpenseWorkflow
{
    public static bool CanEdit(ExpenseStatus status) => status == ExpenseStatus.Pending;

    public static bool CanDelete(ExpenseStatus status) =>
        status is ExpenseStatus.Pending or ExpenseStatus.Rejected;

    public static bool CanApprove(ExpenseStatus status) => status == ExpenseStatus.Pending;

    public static bool CanMarkPaid(ExpenseStatus status) => status == ExpenseStatus.Approved;

    public static bool CanReject(ExpenseStatus status) =>
        status is ExpenseStatus.Pending or ExpenseStatus.Approved;

    public static bool CanVoid(ExpenseStatus status) =>
        status is ExpenseStatus.Approved or ExpenseStatus.Paid;

    /// <summary>Approved and paid expenses count against funds; pending, rejected and voided do not.</summary>
    public static bool CountsTowardsSpend(ExpenseStatus status) =>
        status is ExpenseStatus.Approved or ExpenseStatus.Paid;
}
