using System.Security.Claims;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Services.Contracts;

/// <summary>Reporting window. Custom windows use the explicit From/To values on the query.</summary>
public enum ReportRange
{
    Last7Days = 0,
    Last30Days = 1,
    Last90Days = 2,
    YearToDate = 3,
    AllTime = 4,
    Custom = 5
}

public enum ExportFormat
{
    Csv = 0,
    Excel = 1
}

public enum ReportColumnKind
{
    Text = 0,
    Date = 1,
    Number = 2,
    Currency = 3,
    Hours = 4,
    Percent = 5
}

/// <summary>
/// What the signed-in administrator is allowed to see. Built once per request from the
/// permission claims so no query runs for data the user could not otherwise open.
/// </summary>
public sealed record AdminScope(
    bool HelpRequests,
    bool Volunteers,
    bool Campaigns,
    bool Donations,
    bool Activities,
    bool Reports,
    bool Exports,
    bool Audit)
{
    public static AdminScope None { get; } = new(false, false, false, false, false, false, false, false);

    public static AdminScope FromClaims(ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated != true) return None;

        bool Can(string permission) => user.HasClaim("permission", permission);

        return new AdminScope(
            HelpRequests: Can(AdminPermissions.HelpRequestsRead),
            Volunteers: Can(AdminPermissions.VolunteersRead),
            Campaigns: Can(AdminPermissions.CampaignsRead),
            Donations: Can(AdminPermissions.DonationsRead),
            Activities: Can(AdminPermissions.ActivitiesRead),
            Reports: Can(AdminPermissions.ReportsRead),
            Exports: Can(AdminPermissions.ReportsExport),
            Audit: Can(AdminPermissions.AuditRead));
    }

    public bool CanView(string reportPermission) => reportPermission switch
    {
        AdminPermissions.HelpRequestsRead => HelpRequests,
        AdminPermissions.VolunteersRead => Volunteers,
        AdminPermissions.CampaignsRead => Campaigns,
        AdminPermissions.DonationsRead => Donations,
        AdminPermissions.ActivitiesRead => Activities,
        AdminPermissions.AuditRead => Audit,
        AdminPermissions.ReportsRead => Reports,
        _ => false
    };
}

public sealed record ReportDescriptor(
    string Key,
    string Title,
    string Description,
    string Permission,
    string Icon,
    string? Note = null);

public sealed record ReportColumn(string Key, string Label, ReportColumnKind Kind, bool Sortable = true)
{
    public bool IsNumeric => Kind is ReportColumnKind.Number or ReportColumnKind.Currency
        or ReportColumnKind.Hours or ReportColumnKind.Percent;
}

public sealed record ReportRow(IReadOnlyList<string> Cells, string? LinkUrl = null);

public sealed record ReportSummaryItem(string Label, string Value, string? Hint = null);

public sealed record ReportQuery(
    string Key,
    ReportRange Range = ReportRange.Last30Days,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    string? Status = null,
    string? Category = null,
    string? Search = null,
    string? Sort = null,
    bool Descending = true,
    int Page = 1,
    int PageSize = 25);

public sealed record ReportResult(
    string Key,
    string Title,
    string Description,
    IReadOnlyList<ReportColumn> Columns,
    IReadOnlyList<ReportRow> Rows,
    IReadOnlyList<ReportSummaryItem> Summary,
    int Page,
    int PageSize,
    int TotalCount,
    string? SortKey,
    bool Descending,
    ReportRange Range,
    DateTime? FromUtc,
    DateTime? ToUtc,
    DateTime GeneratedAtUtc,
    string? Note = null)
{
    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}

public enum ChartKind
{
    Line = 0,
    Bar = 1,
    Doughnut = 2
}

/// <summary>One plotted point. <paramref name="Secondary"/> carries the comparison value (target, prior period).</summary>
public sealed record ChartPoint(string Label, double Value, double? Secondary = null);

public sealed record DashboardChart(
    string Key,
    string Title,
    string? Subtitle,
    ChartKind Kind,
    string ValueFormat,
    IReadOnlyList<ChartPoint> Points,
    string SeriesLabel,
    string? ComparisonLabel = null,
    string? EmptyMessage = null)
{
    public bool HasData => Points.Any(p => p.Value != 0 || p.Secondary is > 0);
}

public sealed record DashboardKpi(
    string Key,
    string Label,
    string Value,
    string? Detail,
    string? Url,
    string Icon,
    string Tone = "neutral");

public sealed record DashboardAlert(string Label, string Detail, string Url, string Tone, int Count);

public sealed record RecentHelpRequestRow(
    Guid Id,
    string Reference,
    string Applicant,
    string Category,
    string Urgency,
    string Status,
    DateTime? SubmittedAtUtc,
    int DaysOpen);

public sealed record RecentDonationRow(
    Guid Id,
    string Receipt,
    string Donor,
    string? Campaign,
    decimal Amount,
    string Currency,
    DateTime? ReceivedAtUtc,
    string Status);

public sealed record PendingApprovalRow(string Kind, string Label, string Detail, string Url, DateTime? SinceUtc);

public sealed record UpcomingActivityRow(
    Guid Id,
    string Title,
    string Category,
    DateTime? StartsAtUtc,
    string? Location,
    string State,
    string Publication);

public sealed record RecentAuditRow(
    string Actor,
    string Action,
    string Entity,
    string Summary,
    DateTime OccurredAtUtc,
    string Outcome);

public sealed record DashboardSnapshot(
    DateTime GeneratedAtUtc,
    ReportRange Range,
    DateTime? WindowFromUtc,
    DateTime? WindowToUtc,
    IReadOnlyList<DashboardKpi> Kpis,
    IReadOnlyList<DashboardChart> Charts,
    IReadOnlyList<DashboardAlert> Alerts,
    IReadOnlyList<RecentHelpRequestRow> RecentHelpRequests,
    IReadOnlyList<RecentDonationRow> RecentDonations,
    IReadOnlyList<PendingApprovalRow> PendingApprovals,
    IReadOnlyList<UpcomingActivityRow> UpcomingActivities,
    IReadOnlyList<RecentAuditRow> RecentAudit,
    IReadOnlyList<string> Warnings);

public interface IAdminReportService
{
    IReadOnlyList<ReportDescriptor> Catalog(AdminScope scope);

    ReportDescriptor? Find(string key, AdminScope scope);

    Task<ReportResult> RunAsync(ReportQuery query, AdminScope scope, CancellationToken ct = default);

    Task<DashboardSnapshot?> GetDashboardAsync(ReportRange range, DateTime? fromUtc, DateTime? toUtc, AdminScope scope, CancellationToken ct = default);
}

public sealed record AuditQuery(
    string? Search = null,
    AuditAction? Action = null,
    AuditOutcome? Outcome = null,
    string? EntityType = null,
    string? UserId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    string? Sort = null,
    bool Descending = true,
    int Page = 1,
    int PageSize = 50);

public interface IAuditLogReader
{
    Task<PagedResult<AuditLog>> SearchAsync(AuditQuery query, CancellationToken ct = default);

    Task<AuditLog?> GetAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<string>> EntityTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<(string Id, string Name)>> ActorsAsync(CancellationToken ct = default);

    byte[] ExportCsv(IReadOnlyList<AuditLog> entries);
}
