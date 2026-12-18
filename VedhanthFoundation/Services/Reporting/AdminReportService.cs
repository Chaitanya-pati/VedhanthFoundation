using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Helpers;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.Services.Reporting;

/// <summary>
/// Read-only reporting over the operations tables. Every method takes the caller's
/// <see cref="AdminScope"/>; a report or KPI is only produced when the permission it needs is held.
/// </summary>
public sealed class AdminReportService : IAdminReportService
{
    private const int MaxPageSize = 200;
    private static readonly CultureInfo Indian = CultureInfo.GetCultureInfo("en-IN");

    /// <summary>Statuses that end a help request; anything else is still open work.</summary>
    private static readonly HelpRequestStatus[] ClosedStatuses =
    {
        HelpRequestStatus.Completed,
        HelpRequestStatus.Rejected,
        HelpRequestStatus.Cancelled
    };

    private static readonly ReportDescriptor[] AllReports =
    {
        new("donations", "Donations",
            "Every recorded donation with donor, campaign, amount and settlement status.",
            AdminPermissions.DonationsRead, "banknote",
            "Only Confirmed donations count toward money raised; failed and refunded rows are kept for the record."),
        new("campaigns", "Campaign performance",
            "Target, money raised and progress for each fundraising campaign.",
            AdminPermissions.CampaignsRead, "hand-heart"),
        new("payments", "Payment reconciliation",
            "Gateway transactions shown beside the donation they settle.",
            AdminPermissions.DonationsRead, "file-badge"),
        new("help-requests", "Help requests",
            "Each assistance request with category, urgency, status and time open.",
            AdminPermissions.HelpRequestsRead, "clipboard-list"),
        new("assistance", "Assistance outcomes",
            "Admission decisions, scheduling and completion for assisted cases.",
            AdminPermissions.HelpRequestsRead, "shield-check"),
        new("volunteers", "Volunteer roster",
            "Volunteer status, location, clearance and verified service hours.",
            AdminPermissions.VolunteersRead, "users"),
        new("activities", "Welfare activities",
            "Drive delivery: timing, participation, volunteers and verified impact entries.",
            AdminPermissions.ActivitiesRead, "map-pin"),
        new("impact", "Verified impact",
            "Beneficiary figures recorded per drive, with verification and double-count flags.",
            AdminPermissions.ActivitiesRead, "chart-bar"),
        new("receipts", "Receipt register",
            "Receipts issued against donations, their 80G status and void state.",
            AdminPermissions.DonationsRead, "scroll-text"),
        new("expenses", "Expenses",
            "Recorded institutional expenses with category, payee, approval state and payment reference.",
            AdminPermissions.ExpensesRead, "banknote",
            "Voided and rejected rows stay for audit; committed totals include pending, approved and paid expenses.")
    };

    private readonly ApplicationDbContext _db;

    public AdminReportService(ApplicationDbContext db) => _db = db;

    public IReadOnlyList<ReportDescriptor> Catalog(AdminScope scope) =>
        AllReports.Where(d => scope.CanView(d.Permission)).ToList();

    public ReportDescriptor? Find(string key, AdminScope scope) =>
        Catalog(scope).FirstOrDefault(d => string.Equals(d.Key, key, StringComparison.OrdinalIgnoreCase));

    public async Task<ReportResult> RunAsync(ReportQuery query, AdminScope scope, CancellationToken ct = default)
    {
        var descriptor = Find(query.Key, scope)
            ?? throw new UnauthorizedAccessException("That report is not available to this administrator.");

        var now = DateTime.UtcNow;
        var (from, to) = ResolveWindow(query.Range, query.FromUtc, query.ToUtc, now);
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize <= 0 ? 25 : query.PageSize, 5, MaxPageSize);
        var normalised = query with { Page = page, PageSize = pageSize };

        return descriptor.Key switch
        {
            "donations" => await DonationsAsync(descriptor, normalised, from, to, ct),
            "campaigns" => await CampaignsAsync(descriptor, normalised, from, to, ct),
            "payments" => await PaymentsAsync(descriptor, normalised, from, to, ct),
            "help-requests" => await HelpRequestsAsync(descriptor, normalised, from, to, ct),
            "assistance" => await AssistanceAsync(descriptor, normalised, from, to, ct),
            "volunteers" => await VolunteersAsync(descriptor, normalised, from, to, ct),
            "activities" => await ActivitiesAsync(descriptor, normalised, from, to, ct),
            "impact" => await ImpactAsync(descriptor, normalised, from, to, ct),
            "receipts" => await ReceiptsAsync(descriptor, normalised, from, to, ct),
            "expenses" => await ExpensesAsync(descriptor, normalised, from, to, ct),
            _ => throw new UnauthorizedAccessException("That report is not available to this administrator.")
        };
    }

    // ----------------------------------------------------------------- donations

    private async Task<ReportResult> DonationsAsync(ReportDescriptor d, ReportQuery q, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var source = _db.Donations.AsNoTracking()
            .Include(x => x.Donor)
            .Include(x => x.Campaign)
            .Include(x => x.Receipt)
            .AsQueryable();

        if (from is not null) source = source.Where(x => x.ReceivedAtUtc != null && x.ReceivedAtUtc >= from);
        if (to is not null) source = source.Where(x => x.ReceivedAtUtc != null && x.ReceivedAtUtc <= to);
        if (!string.IsNullOrWhiteSpace(q.Status) && Enum.TryParse<DonationStatus>(q.Status, true, out var status))
        {
            source = source.Where(x => x.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            source = source.Where(x => x.ReceiptNumber.Contains(term)
                || (x.Donor != null && x.Donor.DisplayName.Contains(term))
                || (x.Campaign != null && x.Campaign.Title.Contains(term)));
        }

        var total = await source.CountAsync(ct);
        var confirmed = source.Where(x => x.Status == DonationStatus.Confirmed);
        var confirmedTotal = await confirmed.SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var confirmedCount = await confirmed.CountAsync(ct);
        var refundedCount = await source.CountAsync(x => x.Status == DonationStatus.Refunded || x.Status == DonationStatus.Reversed, ct);
        var pendingReceipts = await source.CountAsync(x => x.Status == DonationStatus.Confirmed && x.Wants80GReceipt && x.Receipt == null, ct);

        var sort = (q.Sort ?? "date").ToLowerInvariant();
        source = sort switch
        {
            "amount" => q.Descending ? source.OrderByDescending(x => x.Amount) : source.OrderBy(x => x.Amount),
            "donor" => q.Descending ? source.OrderByDescending(x => x.Donor!.DisplayName) : source.OrderBy(x => x.Donor!.DisplayName),
            "status" => q.Descending ? source.OrderByDescending(x => x.Status) : source.OrderBy(x => x.Status),
            "receipt" => q.Descending ? source.OrderByDescending(x => x.ReceiptNumber) : source.OrderBy(x => x.ReceiptNumber),
            _ => q.Descending ? source.OrderByDescending(x => x.ReceivedAtUtc).ThenByDescending(x => x.CreatedAtUtc)
                : source.OrderBy(x => x.ReceivedAtUtc).ThenBy(x => x.CreatedAtUtc)
        };

        var items = await source.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Select(x => new
            {
                x.Id,
                x.ReceiptNumber,
                DonorName = x.Donor == null ? "Guest donor" : x.Donor.DisplayName,
                x.IsAnonymous,
                Pan = x.Donor == null ? null : x.Donor.PanNumber,
                Campaign = x.Campaign == null ? null : x.Campaign.Title,
                x.Amount,
                x.Currency,
                x.Status,
                x.ReceivedAtUtc,
                x.CreatedAtUtc,
                Wants80GReceipt = x.Wants80GReceipt,
                IssuedReceipt = x.Receipt == null ? null : x.Receipt.ReceiptNumber,
                ReceiptVoid = x.Receipt != null && x.Receipt.IsVoided
            })
            .ToListAsync(ct);

        var rows = items.Select(x => new ReportRow(new[]
        {
            DateDisplay.ToIst(x.ReceivedAtUtc ?? x.CreatedAtUtc, "dd MMM yyyy"),
            x.ReceiptNumber,
            x.IsAnonymous ? "Anonymous" : x.DonorName,
            MaskPan(x.Pan),
            x.Campaign ?? "General fund",
            Money(x.Amount),
            Humanize(x.Status),
            x.IssuedReceipt is null ? (x.Wants80GReceipt && x.Status == DonationStatus.Confirmed ? "80G due" : "Not issued")
                : (x.ReceiptVoid ? "Void" : "Issued")
        }, $"/admin/reports/donations?search={Uri.EscapeDataString(x.ReceiptNumber)}")).ToList();

        return Result(d, q, from, to,
            new[]
            {
                new ReportColumn("date", "Date", ReportColumnKind.Date),
                new ReportColumn("receipt", "Receipt no.", ReportColumnKind.Text),
                new ReportColumn("donor", "Donor", ReportColumnKind.Text),
                new ReportColumn("pan", "PAN", ReportColumnKind.Text, false),
                new ReportColumn("campaign", "Campaign", ReportColumnKind.Text),
                new ReportColumn("amount", "Amount", ReportColumnKind.Currency),
                new ReportColumn("status", "Status", ReportColumnKind.Text),
                new ReportColumn("receiptState", "80G receipt", ReportColumnKind.Text, false)
            },
            rows, total,
            new[]
            {
                new ReportSummaryItem("Verified money", Money(confirmedTotal), $"{confirmedCount} confirmed donations"),
                new ReportSummaryItem("Average gift", Money(confirmedCount == 0 ? 0 : confirmedTotal / confirmedCount)),
                new ReportSummaryItem("Refunded or reversed", refundedCount.ToString(Indian), "Kept in the ledger, excluded from totals"),
                new ReportSummaryItem("80G receipts due", pendingReceipts.ToString(Indian), "Confirmed donations asking for a receipt")
            },
            q.Sort ?? "date");
    }

    // ----------------------------------------------------------------- campaigns

    private async Task<ReportResult> CampaignsAsync(ReportDescriptor d, ReportQuery q, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var source = _db.FundraisingCampaigns.AsNoTracking().AsQueryable();
        if (from is not null) source = source.Where(x => x.StartsAtUtc == null || x.StartsAtUtc >= from);
        if (to is not null) source = source.Where(x => x.StartsAtUtc == null || x.StartsAtUtc <= to);
        if (!string.IsNullOrWhiteSpace(q.Status) && Enum.TryParse<CampaignStatus>(q.Status, true, out var state))
        {
            source = source.Where(x => x.CampaignState == state);
        }
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            source = source.Where(x => x.Title.Contains(term));
        }

        var total = await source.CountAsync(ct);

        var confirmedByCampaign = _db.Donations.AsNoTracking()
            .Where(x => x.CampaignId != null && x.Status == DonationStatus.Confirmed)
            .GroupBy(x => x.CampaignId!.Value)
            .Select(g => new { CampaignId = g.Key, Amount = g.Sum(x => x.Amount), Count = g.Count() });

        var items = await source
            .Select(x => new
            {
                x.Id,
                x.Title,
                x.CampaignState,
                x.TargetAmount,
                x.Currency,
                x.StartsAtUtc,
                x.EndsAtUtc,
                Raised = confirmedByCampaign.Where(c => c.CampaignId == x.Id).Select(c => c.Amount).FirstOrDefault(),
                Gifts = confirmedByCampaign.Where(c => c.CampaignId == x.Id).Select(c => c.Count).FirstOrDefault()
            })
            .OrderByDescending(x => x.TargetAmount)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .ToListAsync(ct);

        var rows = items.Select(x => new ReportRow(new[]
        {
            x.Title,
            Humanize(x.CampaignState),
            Money(x.TargetAmount),
            Money(x.Raised),
            Progress(x.Raised, x.TargetAmount),
            x.Gifts.ToString(Indian),
            DateDisplay.ToIst(x.StartsAtUtc),
            DateDisplay.ToIst(x.EndsAtUtc),
            Overdue(x.EndsAtUtc, x.CampaignState is CampaignStatus.Completed or CampaignStatus.Archived) ? "Past end date" : "On track"
        })).ToList();

        var activeCount = await source.CountAsync(x => x.CampaignState == CampaignStatus.Active, ct);
        var targetSum = await source.SumAsync(x => (decimal?)x.TargetAmount, ct) ?? 0m;

        return Result(d, q, from, to,
            new[]
            {
                new ReportColumn("campaign", "Campaign", ReportColumnKind.Text),
                new ReportColumn("status", "Status", ReportColumnKind.Text),
                new ReportColumn("target", "Target", ReportColumnKind.Currency),
                new ReportColumn("raised", "Raised", ReportColumnKind.Currency),
                new ReportColumn("progress", "Progress", ReportColumnKind.Percent),
                new ReportColumn("gifts", "Donations", ReportColumnKind.Number),
                new ReportColumn("start", "Starts", ReportColumnKind.Date),
                new ReportColumn("end", "Ends", ReportColumnKind.Date),
                new ReportColumn("pace", "Pace", ReportColumnKind.Text, false)
            },
            rows, total,
            new[]
            {
                new ReportSummaryItem("Campaigns listed", total.ToString(Indian), $"{activeCount} active"),
                new ReportSummaryItem("Combined target", Money(targetSum)),
                new ReportSummaryItem("Money raised in view", Money(items.Sum(x => x.Raised)), "Confirmed donations only")
            },
            "target");
    }

    // ----------------------------------------------------------------- payments

    private async Task<ReportResult> PaymentsAsync(ReportDescriptor d, ReportQuery q, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var source = _db.PaymentTransactions.AsNoTracking().Include(x => x.Donation).AsQueryable();
        if (from is not null) source = source.Where(x => x.ProcessedAtUtc != null && x.ProcessedAtUtc >= from || x.ProcessedAtUtc == null && x.CreatedAtUtc >= from);
        if (to is not null) source = source.Where(x => x.ProcessedAtUtc != null && x.ProcessedAtUtc <= to || x.ProcessedAtUtc == null && x.CreatedAtUtc <= to);
        if (!string.IsNullOrWhiteSpace(q.Status) && Enum.TryParse<PaymentStatus>(q.Status, true, out var status))
        {
            source = source.Where(x => x.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            source = source.Where(x => x.Provider.Contains(term)
                || (x.ProviderPaymentId != null && x.ProviderPaymentId.Contains(term))
                || (x.ProviderOrderId != null && x.ProviderOrderId.Contains(term))
                || x.Donation.ReceiptNumber.Contains(term));
        }

        var total = await source.CountAsync(ct);
        var mismatched = await source.CountAsync(x => x.Status == PaymentStatus.Captured && x.Donation.Status != DonationStatus.Confirmed, ct);
        var failed = await source.CountAsync(x => x.Status == PaymentStatus.Failed, ct);

        var items = await source
            .OrderByDescending(x => x.ProcessedAtUtc).ThenByDescending(x => x.CreatedAtUtc)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Select(x => new
            {
                x.Id,
                x.Provider,
                x.ProviderOrderId,
                x.ProviderPaymentId,
                x.Amount,
                x.Currency,
                x.Status,
                x.ProcessedAtUtc,
                x.CreatedAtUtc,
                x.FailureReason,
                DonationReceipt = x.Donation.ReceiptNumber,
                DonationStatus = x.Donation.Status,
                DonationAmount = x.Donation.Amount
            })
            .ToListAsync(ct);

        var rows = items.Select(x => new ReportRow(new[]
        {
            DateDisplay.ToIst(x.ProcessedAtUtc ?? x.CreatedAtUtc, "dd MMM yyyy HH:mm"),
            x.Provider,
            x.ProviderPaymentId ?? x.ProviderOrderId ?? "—",
            x.DonationReceipt,
            Money(x.Amount),
            Humanize(x.Status),
            Humanize(x.DonationStatus),
            x.Status == PaymentStatus.Captured && x.DonationStatus != DonationStatus.Confirmed ? "Needs review" :
                x.Status == PaymentStatus.Failed ? (x.FailureReason is null ? "Failed" : Trim(x.FailureReason, 60)) : "Matched"
        })).ToList();

        return Result(d, q, from, to,
            new[]
            {
                new ReportColumn("date", "Date", ReportColumnKind.Date),
                new ReportColumn("provider", "Provider", ReportColumnKind.Text),
                new ReportColumn("reference", "Provider reference", ReportColumnKind.Text),
                new ReportColumn("receipt", "Donation", ReportColumnKind.Text),
                new ReportColumn("amount", "Amount", ReportColumnKind.Currency),
                new ReportColumn("status", "Transaction", ReportColumnKind.Text),
                new ReportColumn("donation", "Donation status", ReportColumnKind.Text),
                new ReportColumn("check", "Reconciliation", ReportColumnKind.Text, false)
            },
            rows, total,
            new[]
            {
                new ReportSummaryItem("Transactions", total.ToString(Indian)),
                new ReportSummaryItem("Captured but unconfirmed", mismatched.ToString(Indian), "Settled at the gateway, not confirmed here"),
                new ReportSummaryItem("Failed", failed.ToString(Indian))
            },
            "date");
    }

    // ----------------------------------------------------------------- help requests

    private async Task<ReportResult> HelpRequestsAsync(ReportDescriptor d, ReportQuery q, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var source = _db.HelpRequests.AsNoTracking().AsQueryable();
        if (from is not null) source = source.Where(x => x.SubmittedAtUtc != null && x.SubmittedAtUtc >= from);
        if (to is not null) source = source.Where(x => x.SubmittedAtUtc != null && x.SubmittedAtUtc <= to);
        if (!string.IsNullOrWhiteSpace(q.Status) && Enum.TryParse<HelpRequestStatus>(q.Status, true, out var status))
        {
            source = source.Where(x => x.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(q.Category) && Enum.TryParse<AssistanceCategory>(q.Category, true, out var category))
        {
            source = source.Where(x => x.Category == category);
        }
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            source = source.Where(x => x.ReferenceNumber.Contains(term) || x.ApplicantName.Contains(term) || (x.City != null && x.City.Contains(term)));
        }

        var total = await source.CountAsync(ct);
        var open = await source.CountAsync(x => !ClosedStatuses.Contains(x.Status), ct);
        var emergency = await source.CountAsync(x => x.Urgency == UrgencyLevel.Emergency, ct);
        var overdue = await source.CountAsync(x => !ClosedStatuses.Contains(x.Status)
            && x.SubmittedAtUtc != null && x.SubmittedAtUtc < DateTime.UtcNow.AddDays(-7), ct);

        var items = await source
            .OrderByDescending(x => x.SubmittedAtUtc)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Select(x => new
            {
                x.Id,
                x.ReferenceNumber,
                x.ApplicantName,
                x.City,
                x.Category,
                x.Urgency,
                x.Status,
                x.SubmittedAtUtc,
                x.ClosedAtUtc
            })
            .ToListAsync(ct);

        var now = DateTime.UtcNow;
        var rows = items.Select(x => new ReportRow(new[]
        {
            x.ReferenceNumber,
            DateDisplay.ToIst(x.SubmittedAtUtc),
            x.ApplicantName,
            x.City ?? "—",
            Humanize(x.Category),
            Humanize(x.Urgency),
            Humanize(x.Status),
            DaysOpen(x.SubmittedAtUtc, x.ClosedAtUtc, now)
        })).ToList();

        return Result(d, q, from, to,
            new[]
            {
                new ReportColumn("reference", "Reference", ReportColumnKind.Text),
                new ReportColumn("submitted", "Submitted", ReportColumnKind.Date),
                new ReportColumn("applicant", "Applicant", ReportColumnKind.Text),
                new ReportColumn("city", "City", ReportColumnKind.Text),
                new ReportColumn("category", "Category", ReportColumnKind.Text),
                new ReportColumn("urgency", "Urgency", ReportColumnKind.Text),
                new ReportColumn("status", "Status", ReportColumnKind.Text),
                new ReportColumn("days", "Days open", ReportColumnKind.Number)
            },
            rows, total,
            new[]
            {
                new ReportSummaryItem("Requests in view", total.ToString(Indian)),
                new ReportSummaryItem("Still open", open.ToString(Indian)),
                new ReportSummaryItem("Emergency", emergency.ToString(Indian)),
                new ReportSummaryItem("Open over 7 days", overdue.ToString(Indian), "SLA watch list")
            },
            "submitted");
    }

    // ----------------------------------------------------------------- assistance outcomes

    private async Task<ReportResult> AssistanceAsync(ReportDescriptor d, ReportQuery q, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var source = _db.AdmissionRecords.AsNoTracking().Include(x => x.HelpRequest).AsQueryable();
        if (from is not null) source = source.Where(x => x.ApprovedAtUtc != null && x.ApprovedAtUtc >= from);
        if (to is not null) source = source.Where(x => x.ApprovedAtUtc != null && x.ApprovedAtUtc <= to);
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            source = source.Where(x => x.AdmissionNumber.Contains(term) || x.HelpRequest.ReferenceNumber.Contains(term) || x.HelpRequest.ApplicantName.Contains(term));
        }

        var stage = (q.Status ?? string.Empty).Trim().ToLowerInvariant();
        source = stage switch
        {
            "approved" => source.Where(x => x.ApprovedAtUtc != null && x.AdmissionCompletedAtUtc == null && x.RejectionReason == null),
            "completed" => source.Where(x => x.AdmissionCompletedAtUtc != null),
            "rejected" => source.Where(x => x.RejectionReason != null),
            "pending" => source.Where(x => x.ApprovedAtUtc == null && x.RejectionReason == null),
            _ => source
        };

        var total = await source.CountAsync(ct);
        var completed = await source.CountAsync(x => x.AdmissionCompletedAtUtc != null, ct);
        var rejected = await source.CountAsync(x => x.RejectionReason != null, ct);

        var items = await source
            .OrderByDescending(x => x.ApprovedAtUtc)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Select(x => new
            {
                x.Id,
                x.AdmissionNumber,
                Reference = x.HelpRequest.ReferenceNumber,
                Applicant = x.HelpRequest.ApplicantName,
                Category = x.HelpRequest.Category,
                x.ApprovedAtUtc,
                x.AdmissionScheduledAtUtc,
                x.AdmissionCompletedAtUtc,
                x.RejectionReason,
                x.FacilityName
            })
            .ToListAsync(ct);

        var rows = items.Select(x => new ReportRow(new[]
        {
            x.AdmissionNumber,
            x.Reference,
            x.Applicant,
            Humanize(x.Category),
            x.RejectionReason is not null ? "Rejected" : x.AdmissionCompletedAtUtc is not null ? "Completed" : x.ApprovedAtUtc is not null ? "Approved" : "Pending decision",
            DateDisplay.ToIst(x.ApprovedAtUtc),
            DateDisplay.ToIst(x.AdmissionScheduledAtUtc),
            DateDisplay.ToIst(x.AdmissionCompletedAtUtc),
            x.FacilityName ?? "—"
        })).ToList();

        return Result(d, q, from, to,
            new[]
            {
                new ReportColumn("admission", "Admission", ReportColumnKind.Text),
                new ReportColumn("reference", "Request", ReportColumnKind.Text),
                new ReportColumn("applicant", "Applicant", ReportColumnKind.Text),
                new ReportColumn("category", "Category", ReportColumnKind.Text),
                new ReportColumn("stage", "Stage", ReportColumnKind.Text),
                new ReportColumn("approved", "Approved", ReportColumnKind.Date),
                new ReportColumn("scheduled", "Scheduled", ReportColumnKind.Date),
                new ReportColumn("completed", "Completed", ReportColumnKind.Date),
                new ReportColumn("facility", "Facility", ReportColumnKind.Text)
            },
            rows, total,
            new[]
            {
                new ReportSummaryItem("Cases in view", total.ToString(Indian)),
                new ReportSummaryItem("Completed", completed.ToString(Indian)),
                new ReportSummaryItem("Rejected", rejected.ToString(Indian)),
                new ReportSummaryItem("Completion rate", total == 0 ? "—" : (completed * 100.0 / total).ToString("0.#", Indian) + "%")
            },
            "admission");
    }

    // ----------------------------------------------------------------- volunteers

    private async Task<ReportResult> VolunteersAsync(ReportDescriptor d, ReportQuery q, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var source = _db.Volunteers.AsNoTracking().AsQueryable();
        if (from is not null) source = source.Where(x => x.AppliedAtUtc >= from);
        if (to is not null) source = source.Where(x => x.AppliedAtUtc <= to);
        if (!string.IsNullOrWhiteSpace(q.Status) && Enum.TryParse<VolunteerStatus>(q.Status, true, out var status))
        {
            source = source.Where(x => x.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            source = source.Where(x => x.FullName.Contains(term) || x.ReferenceNumber.Contains(term)
                || (x.Email != null && x.Email.Contains(term)) || (x.City != null && x.City.Contains(term)));
        }

        var total = await source.CountAsync(ct);
        var active = await source.CountAsync(x => x.Status == VolunteerStatus.Active || x.Status == VolunteerStatus.Approved, ct);
        var pending = await source.CountAsync(x => x.Status == VolunteerStatus.Applied || x.Status == VolunteerStatus.UnderReview, ct);
        var cleared = await source.CountAsync(x => x.SafeguardingCleared, ct);

        var items = await source
            .OrderByDescending(x => x.AppliedAtUtc)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Select(x => new
            {
                x.Id,
                x.ReferenceNumber,
                x.FullName,
                x.City,
                x.State,
                x.Status,
                x.AppliedAtUtc,
                x.ApprovedAtUtc,
                x.SafeguardingCleared,
                Skills = x.Skills.Count,
                Assignments = x.Assignments.Count,
                VerifiedHours = x.Attendance.Where(a => a.IsVerified && a.Status == VolunteerAttendanceStatus.Present).Sum(a => (decimal?)a.Hours) ?? 0m
            })
            .ToListAsync(ct);

        var rows = items.Select(x => new ReportRow(new[]
        {
            x.ReferenceNumber,
            x.FullName,
            string.Join(", ", new[] { x.City, x.State }.Where(s => !string.IsNullOrWhiteSpace(s))).Trim(' ', ','),
            Humanize(x.Status),
            x.Skills.ToString(Indian),
            x.Assignments.ToString(Indian),
            x.VerifiedHours.ToString("0.#", Indian),
            x.SafeguardingCleared ? "Cleared" : "Not cleared",
            DateDisplay.ToIst(x.ApprovedAtUtc)
        })).ToList();

        return Result(d, q, from, to,
            new[]
            {
                new ReportColumn("reference", "Reference", ReportColumnKind.Text),
                new ReportColumn("name", "Volunteer", ReportColumnKind.Text),
                new ReportColumn("location", "Location", ReportColumnKind.Text),
                new ReportColumn("status", "Status", ReportColumnKind.Text),
                new ReportColumn("skills", "Skills", ReportColumnKind.Number),
                new ReportColumn("assignments", "Assignments", ReportColumnKind.Number),
                new ReportColumn("hours", "Verified hours", ReportColumnKind.Hours),
                new ReportColumn("clearance", "Safeguarding", ReportColumnKind.Text),
                new ReportColumn("approved", "Approved", ReportColumnKind.Date)
            },
            rows, total,
            new[]
            {
                new ReportSummaryItem("Volunteers in view", total.ToString(Indian)),
                new ReportSummaryItem("Active", active.ToString(Indian)),
                new ReportSummaryItem("Awaiting review", pending.ToString(Indian)),
                new ReportSummaryItem("Safeguarding cleared", cleared.ToString(Indian))
            },
            "name");
    }

    // ----------------------------------------------------------------- welfare activities

    private async Task<ReportResult> ActivitiesAsync(ReportDescriptor d, ReportQuery q, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var source = _db.WelfareDrives.AsNoTracking().AsQueryable();
        if (from is not null) source = source.Where(x => x.StartedAtUtc != null && x.StartedAtUtc >= from);
        if (to is not null) source = source.Where(x => x.StartedAtUtc != null && x.StartedAtUtc <= to);
        if (!string.IsNullOrWhiteSpace(q.Status) && Enum.TryParse<DriveStatus>(q.Status, true, out var state))
        {
            source = source.Where(x => x.DriveState == state);
        }
        if (!string.IsNullOrWhiteSpace(q.Category) && Enum.TryParse<AssistanceCategory>(q.Category, true, out var category))
        {
            source = source.Where(x => x.Category == category);
        }
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            source = source.Where(x => x.Title.Contains(term) || (x.Location != null && x.Location.Contains(term)));
        }

        var total = await source.CountAsync(ct);
        var completed = await source.CountAsync(x => x.DriveState == DriveStatus.Completed, ct);
        var running = await source.CountAsync(x => x.DriveState == DriveStatus.InProgress, ct);

        var items = await source
            .OrderByDescending(x => x.StartedAtUtc)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Select(x => new
            {
                x.Id,
                x.Title,
                x.Category,
                x.DriveState,
                x.Status,
                x.StartedAtUtc,
                x.EndsAtUtc,
                x.CompletedAtUtc,
                x.Location,
                Participants = x.Participants.Count,
                Impacts = x.Impacts.Count(i => i.IsVerified),
                Volunteers = _db.VolunteerAssignments.Count(a => a.DriveId == x.Id && a.Status != VolunteerAssignmentStatus.Cancelled)
            })
            .ToListAsync(ct);

        var rows = items.Select(x => new ReportRow(new[]
        {
            x.Title,
            x.Category is null ? "Uncategorised" : Humanize(x.Category.Value),
            Humanize(x.DriveState),
            Humanize(x.Status),
            DateDisplay.ToIst(x.StartedAtUtc),
            DateDisplay.ToIst(x.EndsAtUtc),
            x.Location ?? "—",
            x.Participants.ToString(Indian),
            x.Volunteers.ToString(Indian),
            x.Impacts.ToString(Indian)
        })).ToList();

        return Result(d, q, from, to,
            new[]
            {
                new ReportColumn("title", "Activity", ReportColumnKind.Text),
                new ReportColumn("category", "Category", ReportColumnKind.Text),
                new ReportColumn("state", "Lifecycle", ReportColumnKind.Text),
                new ReportColumn("publication", "Publication", ReportColumnKind.Text),
                new ReportColumn("start", "Starts", ReportColumnKind.Date),
                new ReportColumn("end", "Ends", ReportColumnKind.Date),
                new ReportColumn("location", "Location", ReportColumnKind.Text),
                new ReportColumn("participants", "Participants", ReportColumnKind.Number),
                new ReportColumn("volunteers", "Volunteers", ReportColumnKind.Number),
                new ReportColumn("impact", "Impact entries", ReportColumnKind.Number)
            },
            rows, total,
            new[]
            {
                new ReportSummaryItem("Activities in view", total.ToString(Indian)),
                new ReportSummaryItem("Completed", completed.ToString(Indian)),
                new ReportSummaryItem("In progress", running.ToString(Indian)),
                new ReportSummaryItem("Participants recorded", items.Sum(x => x.Participants).ToString(Indian))
            },
            "start");
    }

    // ----------------------------------------------------------------- verified impact

    private async Task<ReportResult> ImpactAsync(ReportDescriptor d, ReportQuery q, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var source = _db.WelfareDriveImpacts.AsNoTracking().Include(x => x.Drive).AsQueryable();
        if (from is not null) source = source.Where(x => x.Drive.StartedAtUtc != null && x.Drive.StartedAtUtc >= from);
        if (to is not null) source = source.Where(x => x.Drive.StartedAtUtc != null && x.Drive.StartedAtUtc <= to);
        if (!string.IsNullOrWhiteSpace(q.Status))
        {
            var state = q.Status.Trim().ToLowerInvariant();
            source = state switch
            {
                "verified" => source.Where(x => x.IsVerified),
                "unverified" => source.Where(x => !x.IsVerified),
                "counted" => source.Where(x => x.CountsTowardTotals),
                "excluded" => source.Where(x => !x.CountsTowardTotals),
                _ => source
            };
        }
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            source = source.Where(x => x.Metric.Contains(term) || x.Drive.Title.Contains(term));
        }

        var total = await source.CountAsync(ct);
        var verified = await source.CountAsync(x => x.IsVerified, ct);
        var counted = await source.CountAsync(x => x.IsVerified && x.CountsTowardTotals, ct);

        var items = await source
            .OrderByDescending(x => x.IsVerified).ThenBy(x => x.Metric)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Select(x => new
            {
                x.Id,
                Drive = x.Drive.Title,
                x.Metric,
                x.Value,
                x.Unit,
                x.IsVerified,
                x.CountsTowardTotals,
                x.DeduplicationKey,
                x.SourceReference
            })
            .ToListAsync(ct);

        var rows = items.Select(x => new ReportRow(new[]
        {
            x.Drive,
            x.Metric,
            string.IsNullOrWhiteSpace(x.Unit) ? x.Value : $"{x.Value} {x.Unit}",
            x.IsVerified ? "Verified" : "Unverified",
            x.CountsTowardTotals ? "Counted" : "Excluded",
            x.DeduplicationKey ?? "—",
            x.SourceReference ?? "—"
        })).ToList();

        return Result(d, q, from, to,
            new[]
            {
                new ReportColumn("drive", "Activity", ReportColumnKind.Text),
                new ReportColumn("metric", "Metric", ReportColumnKind.Text),
                new ReportColumn("value", "Value", ReportColumnKind.Text),
                new ReportColumn("verified", "Verification", ReportColumnKind.Text),
                new ReportColumn("counted", "Foundation totals", ReportColumnKind.Text),
                new ReportColumn("dedupe", "Deduplication key", ReportColumnKind.Text, false),
                new ReportColumn("source", "Source", ReportColumnKind.Text, false)
            },
            rows, total,
            new[]
            {
                new ReportSummaryItem("Entries in view", total.ToString(Indian)),
                new ReportSummaryItem("Verified", verified.ToString(Indian)),
                new ReportSummaryItem("Counting toward totals", counted.ToString(Indian), "Excludes entries flagged as already counted")
            },
            "verified");
    }

    // ----------------------------------------------------------------- receipts

    private async Task<ReportResult> ReceiptsAsync(ReportDescriptor d, ReportQuery q, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var source = _db.DonationReceipts.AsNoTracking().Include(x => x.Donation).AsQueryable();
        if (from is not null) source = source.Where(x => x.IssuedAtUtc >= from);
        if (to is not null) source = source.Where(x => x.IssuedAtUtc <= to);
        if (!string.IsNullOrWhiteSpace(q.Status))
        {
            var state = q.Status.Trim().ToLowerInvariant();
            source = state switch
            {
                "voided" or "void" => source.Where(x => x.IsVoided),
                "issued" => source.Where(x => !x.IsVoided),
                "80g" => source.Where(x => x.Is80G),
                _ => source
            };
        }
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            source = source.Where(x => x.ReceiptNumber.Contains(term)
                || (x.IssuedToName != null && x.IssuedToName.Contains(term))
                || x.Donation.ReceiptNumber.Contains(term));
        }

        var total = await source.CountAsync(ct);
        var voided = await source.CountAsync(x => x.IsVoided, ct);
        var eightyG = await source.CountAsync(x => x.Is80G, ct);
        var issuedValue = await source.Where(x => !x.IsVoided).SumAsync(x => (decimal?)x.Donation.Amount, ct) ?? 0m;

        var items = await source
            .OrderByDescending(x => x.IssuedAtUtc)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Select(x => new
            {
                x.Id,
                x.ReceiptNumber,
                x.IssuedAtUtc,
                x.IssuedToName,
                DonationNumber = x.Donation.ReceiptNumber,
                x.Donation.Amount,
                x.Is80G,
                x.IsVoided,
                x.VoidReason,
                HasPdf = x.PdfPath != null
            })
            .ToListAsync(ct);

        var rows = items.Select(x => new ReportRow(new[]
        {
            x.ReceiptNumber,
            DateDisplay.ToIst(x.IssuedAtUtc),
            x.IssuedToName ?? "—",
            x.DonationNumber,
            Money(x.Amount),
            x.Is80G ? "80G" : "Standard",
            x.IsVoided ? "Void" : "Issued",
            x.HasPdf ? "PDF filed" : "No PDF"
        })).ToList();

        return Result(d, q, from, to,
            new[]
            {
                new ReportColumn("receipt", "Receipt", ReportColumnKind.Text),
                new ReportColumn("issued", "Issued", ReportColumnKind.Date),
                new ReportColumn("to", "Issued to", ReportColumnKind.Text),
                new ReportColumn("donation", "Donation", ReportColumnKind.Text),
                new ReportColumn("amount", "Amount", ReportColumnKind.Currency),
                new ReportColumn("type", "Type", ReportColumnKind.Text),
                new ReportColumn("state", "State", ReportColumnKind.Text),
                new ReportColumn("file", "Document", ReportColumnKind.Text, false)
            },
            rows, total,
            new[]
            {
                new ReportSummaryItem("Receipts in view", total.ToString(Indian)),
                new ReportSummaryItem("80G receipts", eightyG.ToString(Indian)),
                new ReportSummaryItem("Voided", voided.ToString(Indian)),
                new ReportSummaryItem("Receipted value", Money(issuedValue), "Void receipts excluded")
            },
            "issued");
    }

    // ----------------------------------------------------------------- dashboard

    public async Task<DashboardSnapshot?> GetDashboardAsync(ReportRange range, DateTime? fromUtc, DateTime? toUtc, AdminScope scope, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var (from, to) = ResolveWindow(range, fromUtc, toUtc, now);
        var kpis = new List<DashboardKpi>();
        var charts = new List<DashboardChart>();
        var alerts = new List<DashboardAlert>();
        var warnings = new List<string>();

        try
        {
            var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var trendStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);

            if (scope.Donations)
            {
                var confirmed = _db.Donations.AsNoTracking().Where(x => x.Status == DonationStatus.Confirmed);
                var windowConfirmed = confirmed;
                if (from is not null) windowConfirmed = windowConfirmed.Where(x => x.ReceivedAtUtc >= from);
                if (to is not null) windowConfirmed = windowConfirmed.Where(x => x.ReceivedAtUtc <= to);

                var total = await windowConfirmed.SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
                var count = await windowConfirmed.CountAsync(ct);
                var monthTotal = await confirmed.Where(x => x.ReceivedAtUtc >= monthStart).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
                var refunds = await _db.Donations.AsNoTracking()
                    .CountAsync(x => (x.Status == DonationStatus.Refunded || x.Status == DonationStatus.Reversed)
                        && (from == null || x.ReceivedAtUtc >= from), ct);
                var receiptsDue = await confirmed.CountAsync(x => x.Wants80GReceipt && x.Receipt == null, ct);

                kpis.Add(new DashboardKpi("donations", "Verified donations", CompactMoney(total),
                    $"{count} confirmed in {RangeLabel(range).ToLowerInvariant()}", "/admin/reports/donations", "banknote", "positive"));
                kpis.Add(new DashboardKpi("donations-month", "This month", CompactMoney(monthTotal),
                    "Confirmed since the 1st", "/admin/reports/donations", "calendar-days"));
                kpis.Add(new DashboardKpi("refunds", "Refunds & reversals", refunds.ToString(Indian),
                    "Excluded from totals", "/admin/reports/donations?status=Refunded", "circle-alert",
                    refunds == 0 ? "neutral" : "warning"));
                kpis.Add(new DashboardKpi("receipts-due", "80G receipts due", receiptsDue.ToString(Indian),
                    "Confirmed donations without a receipt", "/admin/reports/receipts", "scroll-text",
                    receiptsDue == 0 ? "neutral" : "warning"));

                var monthly = await confirmed
                    .Where(x => x.ReceivedAtUtc >= trendStart)
                    .GroupBy(x => new { x.ReceivedAtUtc!.Value.Year, x.ReceivedAtUtc!.Value.Month })
                    .Select(g => new { g.Key.Year, g.Key.Month, Amount = g.Sum(x => x.Amount) })
                    .ToListAsync(ct);

                charts.Add(new DashboardChart("donation-trend", "Verified donations", "Last 12 months", ChartKind.Line, "currency",
                    Months(trendStart, 12, (y, m) => (double)(monthly.FirstOrDefault(x => x.Year == y && x.Month == m)?.Amount ?? 0m)),
                    "Confirmed amount", EmptyMessage: "No confirmed donations in the last 12 months."));
            }

            if (scope.Campaigns)
            {
                var active = await _db.FundraisingCampaigns.AsNoTracking().CountAsync(x => x.CampaignState == CampaignStatus.Active, ct);
                var campaigns = await _db.FundraisingCampaigns.AsNoTracking()
                    .Where(x => x.CampaignState == CampaignStatus.Active)
                    .OrderByDescending(x => x.RaisedAmount)
                    .Take(6)
                    .Select(x => new { x.Title, x.RaisedAmount, x.TargetAmount })
                    .ToListAsync(ct);

                kpis.Add(new DashboardKpi("campaigns", "Active campaigns", active.ToString(Indian),
                    $"{campaigns.Count(x => x.TargetAmount > 0 && x.RaisedAmount >= x.TargetAmount)} at or past target",
                    "/admin/reports/campaigns", "hand-heart"));

                charts.Add(new DashboardChart("campaign-funding", "Campaign funding", "Raised against target", ChartKind.Bar, "currency",
                    campaigns.Select(x => new ChartPoint(Trim(x.Title, 22), (double)x.RaisedAmount, (double)x.TargetAmount)).ToList(),
                    "Raised", "Target", "No active campaigns to compare."));
            }

            if (scope.HelpRequests)
            {
                var open = await _db.HelpRequests.AsNoTracking().CountAsync(x => !ClosedStatuses.Contains(x.Status), ct);
                var awaiting = await _db.HelpRequests.AsNoTracking().CountAsync(x => x.Status == HelpRequestStatus.Submitted
                    || x.Status == HelpRequestStatus.UnderReview, ct);
                var overdue = await _db.HelpRequests.AsNoTracking().CountAsync(x => !ClosedStatuses.Contains(x.Status)
                    && x.SubmittedAtUtc != null && x.SubmittedAtUtc < now.AddDays(-7), ct);
                var emergencies = await _db.HelpRequests.AsNoTracking().CountAsync(x => x.Urgency == UrgencyLevel.Emergency
                    && !ClosedStatuses.Contains(x.Status), ct);

                kpis.Add(new DashboardKpi("open-requests", "Open help requests", open.ToString(Indian),
                    $"{awaiting} awaiting review", "/admin/reports/help-requests", "clipboard-list"));
                kpis.Add(new DashboardKpi("overdue-requests", "Open over 7 days", overdue.ToString(Indian),
                    "Needs a coordinator decision", "/admin/reports/help-requests", "clock",
                    overdue == 0 ? "neutral" : "warning"));

                if (overdue > 0)
                {
                    alerts.Add(new DashboardAlert("Help requests past 7 days",
                        $"{overdue} open request{(overdue == 1 ? "" : "s")} waiting longer than a week",
                        "/admin/reports/help-requests", "warning", overdue));
                }
                if (emergencies > 0)
                {
                    alerts.Add(new DashboardAlert("Emergency requests open",
                        $"{emergencies} emergency request{(emergencies == 1 ? "" : "s")} still open",
                        "/admin/reports/help-requests", "danger", emergencies));
                }

                var distribution = await _db.HelpRequests.AsNoTracking()
                    .GroupBy(x => x.Status)
                    .Select(g => new { Status = g.Key, Count = g.Count() })
                    .ToListAsync(ct);

                charts.Add(new DashboardChart("help-pipeline", "Help request pipeline", "All open and closed cases", ChartKind.Doughnut, "number",
                    distribution.OrderByDescending(x => x.Count).Select(x => new ChartPoint(Humanize(x.Status), x.Count)).ToList(),
                    "Requests", EmptyMessage: "No help requests recorded yet."));
            }

            if (scope.Volunteers)
            {
                var active = await _db.Volunteers.AsNoTracking().CountAsync(x => x.Status == VolunteerStatus.Active || x.Status == VolunteerStatus.Approved, ct);
                var pending = await _db.Volunteers.AsNoTracking().CountAsync(x => x.Status == VolunteerStatus.Applied || x.Status == VolunteerStatus.UnderReview, ct);
                var verifiedHours = await _db.VolunteerAttendances.AsNoTracking()
                    .Where(x => x.IsVerified && x.Status == VolunteerAttendanceStatus.Present)
                    .SumAsync(x => (decimal?)x.Hours, ct) ?? 0m;

                kpis.Add(new DashboardKpi("volunteers", "Active volunteers", active.ToString(Indian),
                    $"{pending} awaiting review", "/admin/reports/volunteers", "users"));
                kpis.Add(new DashboardKpi("volunteer-hours", "Verified service hours", verifiedHours.ToString("0.#", Indian),
                    "Attendance checked by a coordinator", "/admin/reports/volunteers", "shield-check"));

                if (pending > 0)
                {
                    alerts.Add(new DashboardAlert("Volunteer applications waiting",
                        $"{pending} application{(pending == 1 ? "" : "s")} not yet reviewed",
                        "/admin/reports/volunteers?Status=Applied", "warning", pending));
                }

                var monthly = await _db.Volunteers.AsNoTracking()
                    .Where(x => x.AppliedAtUtc >= trendStart)
                    .GroupBy(x => new { x.AppliedAtUtc.Year, x.AppliedAtUtc.Month })
                    .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
                    .ToListAsync(ct);

                charts.Add(new DashboardChart("volunteer-growth", "Volunteer registrations", "Last 12 months", ChartKind.Line, "number",
                    Months(trendStart, 12, (y, m) => monthly.FirstOrDefault(x => x.Year == y && x.Month == m)?.Count ?? 0),
                    "Applications", EmptyMessage: "No volunteer applications in the last 12 months."));
            }

            if (scope.Activities)
            {
                var upcoming = await _db.WelfareDrives.AsNoTracking().CountAsync(x => x.DriveState == DriveStatus.Scheduled || x.DriveState == DriveStatus.InProgress, ct);
                var completed = await _db.WelfareDrives.AsNoTracking().CountAsync(x => x.DriveState == DriveStatus.Completed
                    && x.CompletedAtUtc >= monthStart, ct);
                var participants = await _db.WelfareDriveParticipations.AsNoTracking().CountAsync(ct);
                var unverifiedImpact = await _db.WelfareDriveImpacts.AsNoTracking().CountAsync(x => !x.IsVerified);

                kpis.Add(new DashboardKpi("activities", "Activities in flight", upcoming.ToString(Indian),
                    $"{completed} completed this month", "/admin/reports/activities", "map-pin"));
                kpis.Add(new DashboardKpi("participants", "Participants recorded", participants.ToString(Indian),
                    "Across all welfare drives", "/admin/reports/activities", "users"));

                if (unverifiedImpact > 0)
                {
                    alerts.Add(new DashboardAlert("Impact entries unverified",
                        $"{unverifiedImpact} entr{(unverifiedImpact == 1 ? "y is" : "ies are")} not yet verified",
                        "/admin/reports/impact", "warning", unverifiedImpact));
                }

                var byCategory = await _db.WelfareDrives.AsNoTracking()
                    .Where(x => x.Category != null)
                    .GroupBy(x => x.Category!.Value)
                    .Select(g => new { Category = g.Key, Count = g.Count() })
                    .ToListAsync(ct);

                charts.Add(new DashboardChart("service-mix", "Welfare service mix", "Drives by category", ChartKind.Doughnut, "number",
                    byCategory.OrderByDescending(x => x.Count).Select(x => new ChartPoint(Humanize(x.Category), x.Count)).ToList(),
                    "Drives", EmptyMessage: "No categorised drives yet."));
            }

            if (scope.Audit)
            {
                var dayAgo = now.AddHours(-24);
                var weekAgo = now.AddDays(-7);
                var events = await _db.AuditLogs.AsNoTracking().CountAsync(x => x.OccurredAtUtc >= dayAgo, ct);
                var denied = await _db.AuditLogs.AsNoTracking().CountAsync(x => x.Outcome != AuditOutcome.Success && x.OccurredAtUtc >= weekAgo, ct);

                kpis.Add(new DashboardKpi("audit-events", "Audit events (24h)", events.ToString(Indian),
                    $"{denied} failed or denied in 7 days", "/admin/audit", "shield-check",
                    denied == 0 ? "neutral" : "warning"));
            }

            var recentHelp = scope.HelpRequests
                ? await _db.HelpRequests.AsNoTracking()
                    .OrderByDescending(x => x.SubmittedAtUtc)
                    .Take(5)
                    .Select(x => new RecentHelpRequestRow(x.Id, x.ReferenceNumber, x.ApplicantName,
                        x.Category.ToString(), x.Urgency.ToString(), x.Status.ToString(), x.SubmittedAtUtc,
                        (int)Math.Max(0, EF.Functions.DateDiffDay(x.SubmittedAtUtc, now) ?? 0)))
                    .ToListAsync(ct)
                : new List<RecentHelpRequestRow>();

            var recentDonations = scope.Donations
                ? await _db.Donations.AsNoTracking()
                    .Where(x => x.Status == DonationStatus.Confirmed)
                    .OrderByDescending(x => x.ReceivedAtUtc)
                    .Take(5)
                    .Select(x => new RecentDonationRow(x.Id, x.ReceiptNumber,
                        x.IsAnonymous ? "Anonymous" : (x.Donor == null ? "Guest donor" : x.Donor.DisplayName),
                        x.Campaign == null ? null : x.Campaign.Title, x.Amount, x.Currency, x.ReceivedAtUtc, "Confirmed"))
                    .ToListAsync(ct)
                : new List<RecentDonationRow>();

            var pendingApprovals = new List<PendingApprovalRow>();
            if (scope.Volunteers)
            {
                pendingApprovals.AddRange(await _db.Volunteers.AsNoTracking()
                    .Where(x => x.Status == VolunteerStatus.Applied || x.Status == VolunteerStatus.UnderReview)
                    .OrderBy(x => x.AppliedAtUtc)
                    .Take(4)
                    .Select(x => new PendingApprovalRow("Volunteer", x.FullName, x.ReferenceNumber + " · " + x.Status.ToString(),
                        $"/admin/volunteers/{x.Id}", x.AppliedAtUtc))
                    .ToListAsync(ct));
            }
            if (scope.HelpRequests)
            {
                pendingApprovals.AddRange(await _db.HelpRequests.AsNoTracking()
                    .Where(x => x.Status == HelpRequestStatus.Submitted || x.Status == HelpRequestStatus.UnderReview)
                    .OrderBy(x => x.SubmittedAtUtc)
                    .Take(4)
                    .Select(x => new PendingApprovalRow("Help request", x.ApplicantName, x.ReferenceNumber + " · " + x.Status.ToString(),
                        "/admin/reports/help-requests", x.SubmittedAtUtc))
                    .ToListAsync(ct));
            }

            var upcomingActivities = scope.Activities
                ? await _db.WelfareDrives.AsNoTracking()
                    .Where(x => x.DriveState == DriveStatus.Scheduled || x.DriveState == DriveStatus.InProgress)
                    .OrderBy(x => x.StartedAtUtc)
                    .Take(5)
                    .Select(x => new UpcomingActivityRow(x.Id, x.Title, x.Category == null ? "Uncategorised" : x.Category.ToString()!,
                        x.StartedAtUtc, x.Location, x.DriveState.ToString(), x.Status.ToString()))
                    .ToListAsync(ct)
                : new List<UpcomingActivityRow>();

            var recentAudit = scope.Audit
                ? await _db.AuditLogs.AsNoTracking()
                    .OrderByDescending(x => x.OccurredAtUtc)
                    .Take(8)
                    .Select(x => new RecentAuditRow(x.UserDisplayName ?? "System", x.Action.ToString(), x.EntityType,
                        x.Summary ?? "—", x.OccurredAtUtc, x.Outcome.ToString()))
                    .ToListAsync(ct)
                : new List<RecentAuditRow>();

            if (scope.Activities)
            {
                var stalled = await _db.WelfareDrives.AsNoTracking()
                    .CountAsync(x => x.EndsAtUtc != null && x.EndsAtUtc < now && x.DriveState != DriveStatus.Completed && x.DriveState != DriveStatus.Archived, ct);
                if (stalled > 0)
                {
                    alerts.Add(new DashboardAlert("Activities past their end date",
                        $"{stalled} drive{(stalled == 1 ? "" : "s")} still marked Scheduled or In Progress",
                        "/admin/reports/activities", "warning", stalled));
                }
            }

            return new DashboardSnapshot(now, range, from, to, kpis, charts, alerts,
                recentHelp, recentDonations, pendingApprovals,
                upcomingActivities.OrderBy(x => x.StartsAtUtc).ToList(),
                recentAudit, warnings);
        }
        catch (Exception)
        {
            // No database reachable: the dashboard reports the unavailability rather than inventing numbers.
            return null;
        }
    }

    // ----------------------------------------------------------------- helpers

    private static (DateTime? From, DateTime? To) ResolveWindow(ReportRange range, DateTime? fromUtc, DateTime? toUtc, DateTime nowUtc)
    {
        var today = nowUtc.Date;
        DateTime? from = range switch
        {
            ReportRange.Last7Days => today.AddDays(-6),
            ReportRange.Last30Days => today.AddDays(-29),
            ReportRange.Last90Days => today.AddDays(-89),
            ReportRange.YearToDate => new DateTime(today.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            ReportRange.Custom => fromUtc,
            _ => null
        };

        DateTime? to = range == ReportRange.AllTime ? null : (toUtc ?? nowUtc.AddDays(1));
        if (range == ReportRange.Custom && to is null) to = nowUtc.AddDays(1);

        return (from, to);
    }

    // ----------------------------------------------------------------- expenses

    private async Task<ReportResult> ExpensesAsync(ReportDescriptor d, ReportQuery q, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var source = _db.Expenses.AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.Campaign)
            .AsQueryable();

        if (from is not null) source = source.Where(x => x.IncurredOnUtc >= from);
        if (to is not null) source = source.Where(x => x.IncurredOnUtc <= to);
        if (!string.IsNullOrWhiteSpace(q.Status) && Enum.TryParse<ExpenseStatus>(q.Status, true, out var status))
        {
            source = source.Where(x => x.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            source = source.Where(x => x.VoucherNumber.Contains(term)
                || x.Title.Contains(term)
                || x.PayeeName.Contains(term)
                || (x.PaymentReference != null && x.PaymentReference.Contains(term)));
        }

        var total = await source.CountAsync(ct);
        var committed = source.Where(x => x.Status == ExpenseStatus.Pending || x.Status == ExpenseStatus.Approved || x.Status == ExpenseStatus.Paid);
        var committedTotal = await committed.SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var committedCount = await committed.CountAsync(ct);
        var paidTotal = await source.Where(x => x.Status == ExpenseStatus.Paid).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var pendingCount = await source.CountAsync(x => x.Status == ExpenseStatus.Pending, ct);

        var sort = (q.Sort ?? "date").ToLowerInvariant();
        source = sort switch
        {
            "amount" => q.Descending ? source.OrderByDescending(x => x.Amount) : source.OrderBy(x => x.Amount),
            "status" => q.Descending ? source.OrderByDescending(x => x.Status) : source.OrderBy(x => x.Status),
            "payee" => q.Descending ? source.OrderByDescending(x => x.PayeeName) : source.OrderBy(x => x.PayeeName),
            _ => q.Descending ? source.OrderByDescending(x => x.IncurredOnUtc).ThenByDescending(x => x.CreatedAtUtc)
                : source.OrderBy(x => x.IncurredOnUtc).ThenBy(x => x.CreatedAtUtc)
        };

        var items = await source.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Select(x => new
            {
                x.Id,
                x.VoucherNumber,
                x.Title,
                Category = x.Category == null ? "Uncategorised" : x.Category.Name,
                Campaign = x.Campaign == null ? null : x.Campaign.Title,
                x.PayeeName,
                x.Amount,
                x.Currency,
                x.PaymentMethod,
                x.PaymentReference,
                x.IncurredOnUtc,
                x.Status
            })
            .ToListAsync(ct);

        var rows = items.Select(x => new ReportRow(new[]
        {
            DateDisplay.ToIst(x.IncurredOnUtc, "dd MMM yyyy"),
            x.VoucherNumber,
            x.Title,
            x.Category,
            x.Campaign ?? "General",
            x.PayeeName,
            Money(x.Amount),
            Humanize(x.Status),
            string.IsNullOrWhiteSpace(x.PaymentReference) ? Humanize(x.PaymentMethod) : $"{Humanize(x.PaymentMethod)} · {x.PaymentReference}"
        }, $"/admin/expenses/{x.Id}")).ToList();

        return Result(d, q, from, to,
            new[]
            {
                new ReportColumn("date", "Date", ReportColumnKind.Date),
                new ReportColumn("voucher", "Voucher", ReportColumnKind.Text),
                new ReportColumn("title", "Title", ReportColumnKind.Text),
                new ReportColumn("category", "Category", ReportColumnKind.Text),
                new ReportColumn("campaign", "Campaign", ReportColumnKind.Text),
                new ReportColumn("payee", "Payee", ReportColumnKind.Text),
                new ReportColumn("amount", "Amount", ReportColumnKind.Currency),
                new ReportColumn("status", "Status", ReportColumnKind.Text),
                new ReportColumn("payment", "Payment", ReportColumnKind.Text, false)
            },
            rows, total,
            new[]
            {
                new ReportSummaryItem("Committed spend", Money(committedTotal), $"{committedCount} pending, approved or paid"),
                new ReportSummaryItem("Paid out", Money(paidTotal)),
                new ReportSummaryItem("Pending approval", pendingCount.ToString(Indian)),
                new ReportSummaryItem("Expenses in view", total.ToString(Indian))
            },
            q.Sort ?? "date");
    }

    private static ReportResult Result(
        ReportDescriptor descriptor,
        ReportQuery q,
        DateTime? from,
        DateTime? to,
        IReadOnlyList<ReportColumn> columns,
        IReadOnlyList<ReportRow> rows,
        int total,
        IReadOnlyList<ReportSummaryItem> summary,
        string sortKey) =>
        new(descriptor.Key, descriptor.Title, descriptor.Description, columns, rows, summary,
            q.Page, q.PageSize, total, sortKey, q.Descending, q.Range, from, to, DateTime.UtcNow, descriptor.Note);

    private static IReadOnlyList<ChartPoint> Months(DateTime start, int count, Func<int, int, double> valueFor)
    {
        var points = new List<ChartPoint>(count);
        for (var i = 0; i < count; i++)
        {
            var month = start.AddMonths(i);
            points.Add(new ChartPoint(month.ToString("MMM yy", Indian), valueFor(month.Year, month.Month)));
        }

        return points;
    }

    public static string RangeLabel(ReportRange range) => range switch
    {
        ReportRange.Last7Days => "Last 7 days",
        ReportRange.Last30Days => "Last 30 days",
        ReportRange.Last90Days => "Last 90 days",
        ReportRange.YearToDate => "Year to date",
        ReportRange.AllTime => "All time",
        ReportRange.Custom => "Custom range",
        _ => "Last 30 days"
    };

    public static string Money(decimal amount) => "₹" + amount.ToString("N2", Indian);

    public static string CompactMoney(decimal amount)
    {
        var absolute = Math.Abs(amount);
        if (absolute >= 10_000_000m) return "₹" + (amount / 10_000_000m).ToString("0.##", Indian) + " Cr";
        if (absolute >= 100_000m) return "₹" + (amount / 100_000m).ToString("0.##", Indian) + " L";
        return "₹" + amount.ToString("N0", Indian);
    }

    private static string Progress(decimal raised, decimal target) =>
        target <= 0 ? "—" : (raised / target * 100m).ToString("0.#", Indian) + "%";

    private static bool Overdue(DateTime? endsAtUtc, bool finished) =>
        !finished && endsAtUtc is not null && endsAtUtc.Value < DateTime.UtcNow;

    private static string DaysOpen(DateTime? submitted, DateTime? closed, DateTime now) =>
        submitted is null ? "—" : ((closed ?? now) - submitted.Value).Days.ToString(Indian);

    private static string MaskPan(string? pan)
    {
        if (string.IsNullOrWhiteSpace(pan)) return "—";
        var trimmed = pan.Trim();
        return trimmed.Length <= 4 ? "••••" : "••••" + trimmed[^4..];
    }

    private static string Trim(string? value, int max)
    {
        var text = (value ?? string.Empty).Trim();
        return text.Length <= max ? text : text[..max] + "…";
    }

    public static string Humanize(Enum value)
    {
        var text = value.ToString();
        var builder = new System.Text.StringBuilder(text.Length + 4);
        for (var i = 0; i < text.Length; i++)
        {
            if (i > 0 && char.IsUpper(text[i])) builder.Append(' ');
            builder.Append(text[i]);
        }

        return builder.ToString();
    }
}
