using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.Services;

public class DonationAdminService : IDonationAdminService
{
    private static readonly Regex PanPattern = new("^[A-Z]{5}[0-9]{4}[A-Z]$", RegexOptions.Compiled);
    private const decimal MaxOnlineAmount = 10_000_000m;

    private readonly ApplicationDbContext _db;
    private readonly IReferenceNumberService _references;
    private readonly IAuditService _audit;
    private readonly ILogger<DonationAdminService> _logger;

    public DonationAdminService(ApplicationDbContext db, IReferenceNumberService references, IAuditService audit, ILogger<DonationAdminService> logger)
    {
        _db = db;
        _references = references;
        _audit = audit;
        _logger = logger;
    }

    public async Task<PagedResult<DonationAdminRow>> SearchAsync(DonationAdminQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 5, 100);
        try
        {
            var source = _db.Donations.AsNoTracking().Include(d => d.Donor).Include(d => d.Campaign).Include(d => d.Receipt).AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.Trim();
                source = source.Where(d =>
                    d.ReceiptNumber.Contains(term) ||
                    (d.Donor != null && (d.Donor.DisplayName.Contains(term) || (d.Donor.Email != null && d.Donor.Email.Contains(term)) || (d.Donor.Phone != null && d.Donor.Phone.Contains(term)))));
            }
            if (query.Status is not null) source = source.Where(d => d.Status == query.Status);
            if (query.CampaignId is not null) source = source.Where(d => d.CampaignId == query.CampaignId);

            var total = await source.CountAsync(ct);
            var rows = await source
                .OrderByDescending(d => d.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(d => new DonationAdminRow(
                    d.Id,
                    d.ReceiptNumber,
                    d.IsAnonymous || d.Donor == null ? "Anonymous" : d.Donor.DisplayName,
                    d.IsAnonymous,
                    d.Donor == null ? null : d.Donor.Email,
                    d.Donor == null ? null : d.Donor.Phone,
                    d.Amount,
                    d.Currency,
                    d.Status,
                    d.Campaign == null ? null : d.Campaign.Title,
                    d.Purpose,
                    d.ReceivedAtUtc,
                    d.Wants80GReceipt,
                    d.Receipt != null && !d.Receipt.IsVoided))
                .ToListAsync(ct);

            return new PagedResult<DonationAdminRow>(rows, page, pageSize, total);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Donation admin search failed.");
            return new PagedResult<DonationAdminRow>(Array.Empty<DonationAdminRow>(), page, pageSize, 0);
        }
    }

    public async Task<Donation?> GetAsync(Guid id, CancellationToken ct = default)
    {
        try
        {
            return await _db.Donations.AsNoTracking()
                .Include(d => d.Donor)
                .Include(d => d.Campaign)
                .Include(d => d.Receipt)
                .Include(d => d.Transactions.OrderByDescending(t => t.CreatedAtUtc))
                .FirstOrDefaultAsync(d => d.Id == id, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Donation admin load failed for {DonationId}.", id);
            return null;
        }
    }

    public async Task<IReadOnlyList<FundraisingCampaign>> CampaignOptionsAsync(CancellationToken ct = default)
    {
        try
        {
            return await _db.FundraisingCampaigns.AsNoTracking()
                .OrderBy(c => c.Title)
                .Select(c => new FundraisingCampaign { Id = c.Id, Title = c.Title, Status = c.Status })
                .ToListAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Campaign options load failed.");
            return Array.Empty<FundraisingCampaign>();
        }
    }

    public async Task<DonationAdminOutcome> CreateAsync(DonationAdminInput input, string? userId, CancellationToken ct = default)
    {
        var errors = await ValidateAsync(input, isEdit: false, ct);
        if (errors.Count > 0) return DonationAdminOutcome.Fail(errors.ToArray());

        try
        {
            var donation = new Donation
            {
                ReceiptNumber = _references.NextDonationReceipt(),
                Currency = "INR",
                RecordedByUserId = userId
            };
            ApplyFields(donation, input);
            var donor = input.IsAnonymous ? null : await ResolveDonorAsync(input, existingDonorId: null, ct);
            donation.Donor = donor;

            if (donation.Status == DonationStatus.Confirmed)
            {
                donation.ReceivedAtUtc ??= DateTime.UtcNow;
                donation.Transactions.Add(BuildTransaction(donation, PaymentStatus.Captured, input.PaymentReference, null));
                donation.Receipt = await BuildReceiptAsync(donation, donor, ct);
            }

            _db.Donations.Add(donation);
            await _db.SaveChangesAsync(ct);
            await RecalculateCampaignAsync(donation.CampaignId, ct);
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.Create, nameof(Donation), donation.Id.ToString(),
                $"Donation {donation.ReceiptNumber} for ₹{donation.Amount:0.00} recorded as {donation.Status}", ct: ct);
            return DonationAdminOutcome.Ok(donation.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Admin donation create failed.");
            return DonationAdminOutcome.Fail("The donation could not be saved right now. Please try again.");
        }
    }

    public async Task<DonationAdminOutcome> UpdateAsync(Guid id, DonationAdminInput input, CancellationToken ct = default)
    {
        var donation = await _db.Donations.Include(d => d.Donor).Include(d => d.Receipt).FirstOrDefaultAsync(d => d.Id == id, ct);
        if (donation is null) return DonationAdminOutcome.Fail("This donation no longer exists.");
        if (donation.Status is DonationStatus.Refunded or DonationStatus.Reversed)
            return DonationAdminOutcome.Fail("Refunded or reversed donations are kept as-is for the audit trail and cannot be edited.");

        var errors = await ValidateAsync(input, isEdit: true, ct);
        if (errors.Count > 0) return DonationAdminOutcome.Fail(errors.ToArray());

        try
        {
            var previousCampaign = donation.CampaignId;
            ApplyFields(donation, input);

            if (input.IsAnonymous)
            {
                donation.Donor = null;
                donation.DonorId = null;
                donation.IsAnonymous = true;
            }
            else
            {
                donation.IsAnonymous = false;
                donation.Donor = await ResolveDonorAsync(input, donation.DonorId, ct);
            }

            if (donation.Status == DonationStatus.Confirmed) donation.ReceivedAtUtc ??= DateTime.UtcNow;
            if (donation.Status == DonationStatus.Pending) donation.ReceivedAtUtc = null;

            if (donation.Status == DonationStatus.Confirmed)
            {
                if (donation.Receipt is null)
                {
                    donation.Receipt = await BuildReceiptAsync(donation, donation.IsAnonymous ? null : donation.Donor, ct);
                }
                else if (!donation.Receipt.IsVoided)
                {
                    donation.Receipt.IssuedToName = donation.IsAnonymous || donation.Donor is null ? "Anonymous donor" : donation.Donor.DisplayName;
                    donation.Receipt.Is80G = donation.Wants80GReceipt;
                }
            }

            await _db.SaveChangesAsync(ct);
            await RecalculateCampaignAsync(previousCampaign, ct);
            if (donation.CampaignId != previousCampaign) await RecalculateCampaignAsync(donation.CampaignId, ct);
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.Update, nameof(Donation), donation.Id.ToString(),
                $"Donation {donation.ReceiptNumber} updated ({donation.Status}, ₹{donation.Amount:0.00})", ct: ct);
            return DonationAdminOutcome.Ok(donation.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Admin donation update failed for {DonationId}.", id);
            return DonationAdminOutcome.Fail("The donation could not be updated right now. Please try again.");
        }
    }

    public async Task<DonationAdminOutcome> ConfirmAsync(Guid id, DateTime? receivedAtUtc, string? paymentReference, CancellationToken ct = default)
    {
        var donation = await _db.Donations.Include(d => d.Donor).Include(d => d.Transactions).Include(d => d.Receipt).FirstOrDefaultAsync(d => d.Id == id, ct);
        if (donation is null) return DonationAdminOutcome.Fail("This donation no longer exists.");
        if (donation.Status != DonationStatus.Pending)
            return DonationAdminOutcome.Fail($"Only pending donations can be confirmed; this one is already {donation.Status}.");

        try
        {
            donation.Status = DonationStatus.Confirmed;
            donation.ReceivedAtUtc = receivedAtUtc ?? DateTime.UtcNow;
            donation.Transactions.Add(BuildTransaction(donation, PaymentStatus.Captured, paymentReference, null));
            if (donation.Receipt is null)
            {
                donation.Receipt = await BuildReceiptAsync(donation, donation.IsAnonymous ? null : donation.Donor, ct);
            }
            await _db.SaveChangesAsync(ct);
            await RecalculateCampaignAsync(donation.CampaignId, ct);
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.StatusChange, nameof(Donation), donation.Id.ToString(),
                $"Donation {donation.ReceiptNumber} confirmed for ₹{donation.Amount:0.00}", ct: ct);
            return DonationAdminOutcome.Ok(donation.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Admin donation confirm failed for {DonationId}.", id);
            return DonationAdminOutcome.Fail("The donation could not be confirmed right now. Please try again.");
        }
    }

    public async Task<DonationAdminOutcome> MarkFailedAsync(Guid id, string? reason, CancellationToken ct = default)
    {
        var donation = await _db.Donations.Include(d => d.Transactions).FirstOrDefaultAsync(d => d.Id == id, ct);
        if (donation is null) return DonationAdminOutcome.Fail("This donation no longer exists.");
        if (donation.Status != DonationStatus.Pending)
            return DonationAdminOutcome.Fail($"Only pending donations can be marked failed; this one is already {donation.Status}.");
        if (reason is not null && reason.Trim().Length > 500)
            return DonationAdminOutcome.Fail("Keep the failure reason under 500 characters.");

        try
        {
            donation.Status = DonationStatus.Failed;
            donation.Transactions.Add(BuildTransaction(donation, PaymentStatus.Failed, null, string.IsNullOrWhiteSpace(reason) ? "Marked failed by administrator." : reason.Trim()));
            await _db.SaveChangesAsync(ct);
            await _audit.LogAsync(AuditAction.StatusChange, nameof(Donation), donation.Id.ToString(),
                $"Donation {donation.ReceiptNumber} marked failed", ct: ct);
            return DonationAdminOutcome.Ok(donation.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Admin donation failure mark failed for {DonationId}.", id);
            return DonationAdminOutcome.Fail("The donation could not be updated right now. Please try again.");
        }
    }

    public async Task<DonationAdminOutcome> ReverseAsync(Guid id, string reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason)) return DonationAdminOutcome.Fail("Enter a reason for the refund or reversal.");
        if (reason.Trim().Length > 500) return DonationAdminOutcome.Fail("Keep the reversal reason under 500 characters.");

        var donation = await _db.Donations.Include(d => d.Transactions).Include(d => d.Receipt).FirstOrDefaultAsync(d => d.Id == id, ct);
        if (donation is null) return DonationAdminOutcome.Fail("This donation no longer exists.");
        if (donation.Status != DonationStatus.Confirmed)
            return DonationAdminOutcome.Fail($"Only confirmed donations can be reversed; this one is {donation.Status}.");

        try
        {
            donation.Status = DonationStatus.Reversed;
            donation.ReversedAtUtc = DateTime.UtcNow;
            donation.ReversalReason = reason.Trim();
            donation.Transactions.Add(BuildTransaction(donation, PaymentStatus.Refunded, null, reason.Trim()));
            if (donation.Receipt is not null && !donation.Receipt.IsVoided)
            {
                donation.Receipt.IsVoided = true;
                donation.Receipt.VoidReason = reason.Trim();
            }
            await _db.SaveChangesAsync(ct);
            await RecalculateCampaignAsync(donation.CampaignId, ct);
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.StatusChange, nameof(Donation), donation.Id.ToString(),
                $"Donation {donation.ReceiptNumber} reversed: {reason.Trim()}", ct: ct);
            return DonationAdminOutcome.Ok(donation.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Admin donation reverse failed for {DonationId}.", id);
            return DonationAdminOutcome.Fail("The donation could not be reversed right now. Please try again.");
        }
    }

    public async Task<DonationAdminOutcome> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var donation = await _db.Donations.Include(d => d.Transactions).Include(d => d.Receipt).FirstOrDefaultAsync(d => d.Id == id, ct);
        if (donation is null) return DonationAdminOutcome.Fail("This donation no longer exists.");
        if (donation.Status is not (DonationStatus.Pending or DonationStatus.Failed))
            return DonationAdminOutcome.Fail("Only pending or failed donations can be deleted. Confirmed donations must be reversed so the record stays in the audit trail.");

        try
        {
            var receiptNumber = donation.ReceiptNumber;
            if (donation.Receipt is not null) _db.DonationReceipts.Remove(donation.Receipt);
            if (donation.Transactions.Count > 0) _db.PaymentTransactions.RemoveRange(donation.Transactions);
            _db.Donations.Remove(donation);
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.Delete, nameof(Donation), id.ToString(),
                $"Donation {receiptNumber} deleted", ct: ct);
            return DonationAdminOutcome.Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Admin donation delete failed for {DonationId}.", id);
            return DonationAdminOutcome.Fail("The donation could not be deleted right now. Please try again.");
        }
    }

    private async Task<List<string>> ValidateAsync(DonationAdminInput input, bool isEdit, CancellationToken ct)
    {
        var errors = new List<string>();
        if (input.Amount <= 0) errors.Add("Enter a donation amount greater than zero.");
        else if (input.Amount > MaxOnlineAmount) errors.Add("For donations above ₹1,00,00,000 please record them through the office.");
        if (!input.IsAnonymous && string.IsNullOrWhiteSpace(input.DonorName)) errors.Add("Enter the donor name, or mark the donation anonymous.");
        if (input.DonorName is not null && input.DonorName.Trim().Length > 200) errors.Add("Donor name must be 200 characters or fewer.");
        if (!string.IsNullOrWhiteSpace(input.Email) && !Regex.IsMatch(input.Email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            errors.Add("Enter a valid email address, or leave it blank.");
        if (!string.IsNullOrWhiteSpace(input.Phone) && input.Phone.Trim().Length > 40) errors.Add("Phone number is too long.");
        var pan = input.PanNumber?.Trim().ToUpperInvariant();
        if (input.Wants80GReceipt)
        {
            if (string.IsNullOrWhiteSpace(pan)) errors.Add("An 80G receipt needs the donor's PAN.");
            else if (!PanPattern.IsMatch(pan)) errors.Add("PAN must be 10 characters in the format AAAAA9999A.");
        }
        else if (!string.IsNullOrWhiteSpace(pan) && !PanPattern.IsMatch(pan))
        {
            errors.Add("PAN must be 10 characters in the format AAAAA9999A.");
        }
        if (input.Status is not (DonationStatus.Pending or DonationStatus.Confirmed))
            errors.Add("A new or edited donation can only be Pending or Confirmed.");
        if (input.Purpose is not null && input.Purpose.Trim().Length > 60) errors.Add("Purpose must be 60 characters or fewer.");
        if (input.DedicationNote is not null && input.DedicationNote.Trim().Length > 2000) errors.Add("Dedication note must be 2000 characters or fewer.");
        if (input.PaymentReference is not null && input.PaymentReference.Trim().Length > 200) errors.Add("Payment reference must be 200 characters or fewer.");
        if (input.CampaignId is not null && !await _db.FundraisingCampaigns.AnyAsync(c => c.Id == input.CampaignId, ct))
            errors.Add("The selected campaign no longer exists.");
        return errors;
    }

    private static void ApplyFields(Donation donation, DonationAdminInput input)
    {
        donation.Amount = input.Amount;
        donation.CampaignId = input.CampaignId;
        donation.Status = input.Status;
        donation.Wants80GReceipt = input.Wants80GReceipt;
        donation.Purpose = string.IsNullOrWhiteSpace(input.Purpose) ? null : input.Purpose.Trim();
        donation.DedicationNote = string.IsNullOrWhiteSpace(input.DedicationNote) ? null : input.DedicationNote.Trim();
        donation.ReceivedAtUtc = input.Status == DonationStatus.Confirmed ? (input.ReceivedAtUtc ?? DateTime.UtcNow) : null;
    }

    private async Task<Donor?> ResolveDonorAsync(DonationAdminInput input, Guid? existingDonorId, CancellationToken ct)
    {
        var name = input.DonorName?.Trim() ?? string.Empty;
        var email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim();
        var phone = string.IsNullOrWhiteSpace(input.Phone) ? null : input.Phone.Trim();
        var pan = string.IsNullOrWhiteSpace(input.PanNumber) ? null : input.PanNumber.Trim().ToUpperInvariant();

        Donor? donor = existingDonorId is not null ? await _db.Donors.FirstOrDefaultAsync(d => d.Id == existingDonorId, ct) : null;
        if (donor is null)
        {
            donor = await _db.Donors.FirstOrDefaultAsync(d =>
                (email != null && d.Email == email) || (phone != null && d.Phone == phone), ct);
        }
        if (donor is null)
        {
            donor = new Donor();
            _db.Donors.Add(donor);
        }
        donor.DisplayName = name;
        donor.Email = email;
        donor.Phone = phone;
        donor.PanNumber = pan;
        donor.IsAnonymous = false;
        return donor;
    }

    private static PaymentTransaction BuildTransaction(Donation donation, PaymentStatus status, string? reference, string? failureReason) => new()
    {
        DonationId = donation.Id,
        Provider = "manual",
        ProviderReference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim(),
        Amount = donation.Amount,
        Currency = "INR",
        Status = status,
        FailureReason = failureReason,
        ProcessedAtUtc = DateTime.UtcNow
    };

    private async Task<DonationReceipt> BuildReceiptAsync(Donation donation, Donor? donor, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var number = _references.NextDonationReceiptCertificate();
            if (await _db.DonationReceipts.AnyAsync(r => r.ReceiptNumber == number, ct)) continue;
            return new DonationReceipt
            {
                ReceiptNumber = number,
                IssuedToName = donation.IsAnonymous || donor is null ? "Anonymous donor" : donor.DisplayName,
                IssuedAtUtc = DateTime.UtcNow,
                Is80G = donation.Wants80GReceipt
            };
        }
        throw new InvalidOperationException("Could not allocate a unique donation receipt number.");
    }

    private async Task RecalculateCampaignAsync(Guid? campaignId, CancellationToken ct)
    {
        if (campaignId is null) return;
        var campaign = await _db.FundraisingCampaigns.FirstOrDefaultAsync(c => c.Id == campaignId, ct);
        if (campaign is null) return;
        var confirmed = _db.Donations.AsNoTracking().Where(d => d.CampaignId == campaignId && d.Status == DonationStatus.Confirmed);
        campaign.RaisedAmount = await confirmed.SumAsync(d => (decimal?)d.Amount, ct) ?? 0m;
        campaign.DonorCount = await confirmed.CountAsync(d => d.DonorId != null, ct);
    }
}
