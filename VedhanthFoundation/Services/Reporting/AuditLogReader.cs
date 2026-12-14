using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.Services.Reporting;

/// <summary>
/// Read-only access to the audit trail. There is deliberately no update or delete path here:
/// entries are append-only at the database layer too.
/// </summary>
public sealed class AuditLogReader : IAuditLogReader
{
    private const int MaxPageSize = 200;
    private readonly ApplicationDbContext _db;

    public AuditLogReader(ApplicationDbContext db) => _db = db;

    public async Task<PagedResult<AuditLog>> SearchAsync(AuditQuery query, CancellationToken ct = default)
    {
        var source = Filter(query);
        var pageSize = Math.Clamp(query.PageSize <= 0 ? 50 : query.PageSize, 10, MaxPageSize);
        var page = Math.Max(1, query.Page);

        var total = await source.CountAsync(ct);
        var sort = (query.Sort ?? "occurred").ToLowerInvariant();
        source = sort switch
        {
            "actor" => query.Descending
                ? source.OrderByDescending(x => x.UserDisplayName).ThenByDescending(x => x.OccurredAtUtc)
                : source.OrderBy(x => x.UserDisplayName).ThenBy(x => x.OccurredAtUtc),
            "action" => query.Descending
                ? source.OrderByDescending(x => x.Action).ThenByDescending(x => x.OccurredAtUtc)
                : source.OrderBy(x => x.Action).ThenBy(x => x.OccurredAtUtc),
            "entity" => query.Descending
                ? source.OrderByDescending(x => x.EntityType).ThenByDescending(x => x.OccurredAtUtc)
                : source.OrderBy(x => x.EntityType).ThenBy(x => x.OccurredAtUtc),
            "outcome" => query.Descending
                ? source.OrderByDescending(x => x.Outcome).ThenByDescending(x => x.OccurredAtUtc)
                : source.OrderBy(x => x.Outcome).ThenBy(x => x.OccurredAtUtc),
            _ => query.Descending
                ? source.OrderByDescending(x => x.OccurredAtUtc)
                : source.OrderBy(x => x.OccurredAtUtc)
        };

        var items = await source.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<AuditLog>(items, page, pageSize, total);
    }

    public Task<AuditLog?> GetAsync(Guid id, CancellationToken ct = default) =>
        _db.AuditLogs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<string>> EntityTypesAsync(CancellationToken ct = default) =>
        await _db.AuditLogs.AsNoTracking()
            .Select(x => x.EntityType)
            .Where(x => x != null && x != string.Empty)
            .Distinct()
            .OrderBy(x => x)
            .Take(60)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<(string Id, string Name)>> ActorsAsync(CancellationToken ct = default)
    {
        var rows = await _db.AuditLogs.AsNoTracking()
            .Where(x => x.UserId != null)
            .GroupBy(x => new { x.UserId, x.UserDisplayName })
            .Select(g => new { g.Key.UserId, g.Key.UserDisplayName, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(40)
            .ToListAsync(ct);

        return rows.Select(r => (r.UserId!, r.UserDisplayName ?? r.UserId!)).ToList();
    }

    public byte[] ExportCsv(IReadOnlyList<AuditLog> entries)
    {
        var result = ToReport(entries);
        return ReportExporter.ToCsv(result);
    }

    public static ReportResult ToReport(IReadOnlyList<AuditLog> entries)
    {
        var columns = new[]
        {
            new ReportColumn("occurred", "Occurred (IST)", ReportColumnKind.Text),
            new ReportColumn("actor", "Administrator", ReportColumnKind.Text),
            new ReportColumn("action", "Action", ReportColumnKind.Text),
            new ReportColumn("outcome", "Outcome", ReportColumnKind.Text),
            new ReportColumn("entity", "Entity", ReportColumnKind.Text),
            new ReportColumn("entityId", "Entity id", ReportColumnKind.Text),
            new ReportColumn("summary", "Summary", ReportColumnKind.Text),
            new ReportColumn("changes", "Changes", ReportColumnKind.Text),
            new ReportColumn("correlation", "Correlation id", ReportColumnKind.Text),
            new ReportColumn("ip", "IP address", ReportColumnKind.Text)
        };

        var rows = entries.Select(x => new ReportRow(new[]
        {
            Helpers.DateDisplay.ToIst(x.OccurredAtUtc, "dd MMM yyyy HH:mm"),
            x.UserDisplayName ?? x.UserId ?? "System",
            AdminReportService.Humanize(x.Action),
            AdminReportService.Humanize(x.Outcome),
            x.EntityType ?? "—",
            x.EntityId ?? "—",
            x.Summary ?? "—",
            AuditRedactor.Summarise(x.ChangesJson, 400),
            x.CorrelationId ?? "—",
            x.IpAddress ?? "—"
        })).ToList();

        return new ReportResult("audit", "Audit trail", "Administrator actions in the order they were recorded.",
            columns, rows,
            new[]
            {
                new ReportSummaryItem("Entries", entries.Count.ToString("N0")),
                new ReportSummaryItem("Failures", entries.Count(x => x.Outcome == AuditOutcome.Failure).ToString("N0")),
                new ReportSummaryItem("Denied attempts", entries.Count(x => x.Outcome == AuditOutcome.Denied).ToString("N0"))
            },
            1, Math.Max(1, entries.Count), entries.Count, "occurred", true,
            ReportRange.Custom, null, null, DateTime.UtcNow);
    }

    private IQueryable<AuditLog> Filter(AuditQuery query)
    {
        var source = _db.AuditLogs.AsNoTracking().AsQueryable();

        if (query.FromUtc is not null) source = source.Where(x => x.OccurredAtUtc >= query.FromUtc);
        if (query.ToUtc is not null) source = source.Where(x => x.OccurredAtUtc <= query.ToUtc);
        if (query.Action is not null) source = source.Where(x => x.Action == query.Action);
        if (query.Outcome is not null) source = source.Where(x => x.Outcome == query.Outcome);
        if (!string.IsNullOrWhiteSpace(query.EntityType)) source = source.Where(x => x.EntityType == query.EntityType);
        if (!string.IsNullOrWhiteSpace(query.UserId)) source = source.Where(x => x.UserId == query.UserId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            source = source.Where(x => (x.Summary != null && x.Summary.Contains(term))
                || (x.UserDisplayName != null && x.UserDisplayName.Contains(term))
                || (x.EntityType != null && x.EntityType.Contains(term))
                || (x.EntityId != null && x.EntityId.Contains(term))
                || (x.CorrelationId != null && x.CorrelationId.Contains(term)));
        }

        return source;
    }
}
