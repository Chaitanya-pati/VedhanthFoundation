using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Services.Contracts;

public sealed record DonationAdminQuery(
    string? Search = null,
    DonationStatus? Status = null,
    Guid? CampaignId = null,
    int Page = 1,
    int PageSize = 20);

public sealed record DonationAdminRow(
    Guid Id,
    string ReceiptNumber,
    string DonorName,
    bool IsAnonymous,
    string? DonorEmail,
    string? DonorPhone,
    decimal Amount,
    string Currency,
    DonationStatus Status,
    string? CampaignTitle,
    string? Purpose,
    DateTime? ReceivedAtUtc,
    bool Wants80GReceipt,
    bool ReceiptIssued);

public sealed record DonationAdminInput(
    decimal Amount,
    Guid? CampaignId,
    string DonorName,
    string? Email,
    string? Phone,
    string? PanNumber,
    bool IsAnonymous,
    bool Wants80GReceipt,
    string? Purpose,
    string? DedicationNote,
    DonationStatus Status,
    DateTime? ReceivedAtUtc,
    string? PaymentReference);

public sealed record DonationAdminOutcome(bool Success, Guid? Id, IReadOnlyList<string> Errors)
{
    public static DonationAdminOutcome Fail(params string[] errors) => new(false, null, errors);
    public static DonationAdminOutcome Ok(Guid? id = null) => new(true, id, Array.Empty<string>());
}

public interface IDonationAdminService
{
    Task<PagedResult<DonationAdminRow>> SearchAsync(DonationAdminQuery query, CancellationToken ct = default);
    Task<Donation?> GetAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<FundraisingCampaign>> CampaignOptionsAsync(CancellationToken ct = default);
    Task<DonationAdminOutcome> CreateAsync(DonationAdminInput input, string? userId, CancellationToken ct = default);
    Task<DonationAdminOutcome> UpdateAsync(Guid id, DonationAdminInput input, CancellationToken ct = default);
    Task<DonationAdminOutcome> ConfirmAsync(Guid id, DateTime? receivedAtUtc, string? paymentReference, CancellationToken ct = default);
    Task<DonationAdminOutcome> MarkFailedAsync(Guid id, string? reason, CancellationToken ct = default);
    Task<DonationAdminOutcome> ReverseAsync(Guid id, string reason, CancellationToken ct = default);
    Task<DonationAdminOutcome> DeleteAsync(Guid id, CancellationToken ct = default);
}
