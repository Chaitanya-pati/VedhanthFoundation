using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Services.Contracts;

public sealed record ExpenseAdminQuery(
    string? Search = null,
    ExpenseStatus? Status = null,
    Guid? CategoryId = null,
    Guid? CampaignId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    int Page = 1,
    int PageSize = 20);

public sealed record ExpenseAdminRow(
    Guid Id,
    string VoucherNumber,
    string Title,
    string CategoryName,
    string? CampaignTitle,
    string PayeeName,
    decimal Amount,
    string Currency,
    ExpensePaymentMethod PaymentMethod,
    DateTime IncurredOnUtc,
    ExpenseStatus Status,
    DateTime CreatedAtUtc);

public sealed record ExpenseCategoryTotal(string CategoryName, int Count, decimal Total);

public sealed record ExpenseSummary(
    decimal PendingTotal,
    int PendingCount,
    decimal ApprovedTotal,
    int ApprovedCount,
    decimal PaidTotal,
    int PaidCount,
    decimal RejectedTotal,
    int RejectedCount,
    decimal VoidedTotal,
    int VoidedCount,
    decimal CommittedTotal,
    IReadOnlyList<ExpenseCategoryTotal> ByCategory);

public sealed record ExpenseInput(
    Guid CategoryId,
    string Title,
    string PayeeName,
    decimal Amount,
    string Currency,
    ExpensePaymentMethod PaymentMethod,
    string? PaymentReference,
    DateTime IncurredOnUtc,
    Guid? CampaignId,
    string? Notes);

public sealed record ExpenseCategoryInput(string Name, string? Description, int DisplayOrder, bool IsActive);

public sealed record ExpenseAdminOutcome(bool Success, Guid? Id, IReadOnlyList<string> Errors)
{
    public static ExpenseAdminOutcome Ok(Guid? id = null) => new(true, id, Array.Empty<string>());
    public static ExpenseAdminOutcome Fail(params string[] errors) => new(false, null, errors);
}

public sealed record ExpenseDetail(
    Expense Expense,
    string? RecordedByName,
    string? ApprovedByName,
    string? PaidByName);

public interface IExpenseAdminService
{
    Task<PagedResult<ExpenseAdminRow>> SearchAsync(ExpenseAdminQuery query, CancellationToken ct = default);
    Task<ExpenseSummary> SummaryAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken ct = default);
    Task<ExpenseDetail?> GetAsync(Guid id, CancellationToken ct = default);
    Task<ExpenseAdminOutcome> CreateAsync(ExpenseInput input, string? userId, CancellationToken ct = default);
    Task<ExpenseAdminOutcome> UpdateAsync(Guid id, ExpenseInput input, string? userId, CancellationToken ct = default);
    Task<ExpenseAdminOutcome> ApproveAsync(Guid id, string? userId, CancellationToken ct = default);
    Task<ExpenseAdminOutcome> MarkPaidAsync(Guid id, string? userId, string? paymentReference, CancellationToken ct = default);
    Task<ExpenseAdminOutcome> RejectAsync(Guid id, string reason, string? userId, CancellationToken ct = default);
    Task<ExpenseAdminOutcome> VoidAsync(Guid id, string reason, string? userId, CancellationToken ct = default);
    Task<ExpenseAdminOutcome> DeleteAsync(Guid id, string? userId, CancellationToken ct = default);
    Task<IReadOnlyList<ExpenseCategory>> CategoriesAsync(bool includeInactive, CancellationToken ct = default);
    Task<ExpenseAdminOutcome> SaveCategoryAsync(Guid? id, ExpenseCategoryInput input, string? userId, CancellationToken ct = default);
    Task<ExpenseAdminOutcome> SetCategoryActiveAsync(Guid id, bool active, string? userId, CancellationToken ct = default);
    Task<IReadOnlyList<FundraisingCampaign>> CampaignOptionsAsync(CancellationToken ct = default);
}
