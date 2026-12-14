using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VedhanthFoundation.Areas.Admin.Models;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.Services.Reporting;

namespace VedhanthFoundation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = AdminPermissions.ReportsRead)]
[Route("admin/reports")]
public class ReportsController : Controller
{
    private const int ExportRowCap = 5000;
    private const int ExportPageSize = 200;

    private readonly IAdminReportService _reports;
    private readonly IAuditService _audit;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(IAdminReportService reports, IAuditService audit, ILogger<ReportsController> logger)
    {
        _reports = reports;
        _audit = audit;
        _logger = logger;
    }

    [HttpGet("")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Reports";
        var scope = AdminScope.FromClaims(User);
        ViewData["Scope"] = scope;
        return View(_reports.Catalog(scope));
    }

    [HttpGet("{key}")]
    public async Task<IActionResult> Run(
        string key, string? range = null, DateTime? from = null, DateTime? to = null,
        string? status = null, string? category = null, string? search = null,
        string? sort = null, bool desc = true, int page = 1, int pageSize = 25,
        CancellationToken ct = default)
    {
        var scope = AdminScope.FromClaims(User);
        var descriptor = _reports.Find(key, scope);
        if (descriptor is null)
        {
            await _audit.LogAsync(AuditAction.AccessDenied, "Report", key,
                $"Report '{key}' requested without permission.", AuditOutcome.Denied, ct: ct);
            return NotFound();
        }

        var query = new ReportQuery(key, ParseRange(range), from, to, status, category, search, sort, desc, page, pageSize);

        try
        {
            var result = await _reports.RunAsync(query, scope, ct);
            return View(BuildPage(result, descriptor, scope, status, category, search, sort, desc, page, pageSize, from, to));
        }
        catch (UnauthorizedAccessException)
        {
            return NotFound();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Report {Report} could not be generated.", key);
            var pageModel = BuildPage(null, descriptor, scope, status, category, search, sort, desc, page, pageSize, from, to);
            return View(new ReportPageViewModel
            {
                Descriptor = pageModel.Descriptor,
                Scope = pageModel.Scope,
                Range = pageModel.Range,
                From = from,
                To = to,
                Status = status,
                Category = category,
                Search = search,
                Sort = sort,
                Descending = desc,
                Page = page,
                PageSize = pageSize,
                StatusOptions = pageModel.StatusOptions,
                CategoryOptions = pageModel.CategoryOptions,
                DataUnavailable = true,
                Error = "The database did not answer, so this report cannot be generated right now."
            });
        }
    }

    [HttpGet("{key}/export")]
    public async Task<IActionResult> Export(
        string key, string? format = "csv", string? range = null, DateTime? from = null, DateTime? to = null,
        string? status = null, string? category = null, string? search = null,
        CancellationToken ct = default)
    {
        var scope = AdminScope.FromClaims(User);

        if (!scope.Exports)
        {
            await _audit.LogAsync(AuditAction.AccessDenied, "Report", key,
                $"Export of report '{key}' refused: export permission not held.", AuditOutcome.Denied, ct: ct);
            return Forbid();
        }

        var descriptor = _reports.Find(key, scope);
        if (descriptor is null)
        {
            await _audit.LogAsync(AuditAction.AccessDenied, "Report", key,
                $"Export of report '{key}' refused: report not permitted.", AuditOutcome.Denied, ct: ct);
            return NotFound();
        }

        var exportFormat = string.Equals(format, "excel", StringComparison.OrdinalIgnoreCase) ? ExportFormat.Excel : ExportFormat.Csv;
        var window = ParseRange(range);
        var collected = await CollectAsync(new ReportQuery(key, window, from, to, status, category, search, null, true, 1, ExportPageSize), scope, ct);

        if (collected is null)
        {
            TempData["AdminError"] = "The database did not answer, so nothing was exported.";
            return RedirectToAction(nameof(Run), new { key, range, from, to, status, category, search });
        }

        await _audit.LogAsync(AuditAction.Export, "Report", key,
            $"Exported {(exportFormat == ExportFormat.Excel ? "Excel" : "CSV")} report '{descriptor.Title}' with {collected.Rows.Count} row(s).",
            AuditOutcome.Success,
            $"{{\"format\":\"{exportFormat}\",\"range\":\"{window}\",\"from\":\"{from:yyyy-MM-dd}\",\"to\":\"{to:yyyy-MM-dd}\",\"status\":\"{status}\",\"search\":\"{search}\"}}",
            ct);

        if (exportFormat == ExportFormat.Excel)
        {
            return File(ReportExporter.ToXlsx(collected, descriptor.Title),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ReportExporter.FileName(collected, "xlsx"));
        }

        return File(ReportExporter.ToCsv(collected),
            "text/csv; charset=utf-8",
            ReportExporter.FileName(collected, "csv"));
    }

    [HttpGet("{key}/print")]
    public async Task<IActionResult> Print(
        string key, string? range = null, DateTime? from = null, DateTime? to = null,
        string? status = null, string? category = null, string? search = null,
        string? sort = null, bool desc = true, CancellationToken ct = default)
    {
        var scope = AdminScope.FromClaims(User);
        var descriptor = _reports.Find(key, scope);
        if (descriptor is null) return NotFound();

        var collected = await CollectAsync(new ReportQuery(key, ParseRange(range), from, to, status, category, search, sort, desc, 1, ExportPageSize), scope, ct);
        if (collected is null)
        {
            TempData["AdminError"] = "The database did not answer, so this report cannot be printed.";
            return RedirectToAction(nameof(Run), new { key, range, from, to, status, category, search });
        }

        await _audit.LogAsync(AuditAction.View, "Report", key,
            $"Printed report '{descriptor.Title}' with {collected.Rows.Count} row(s).", AuditOutcome.Success, ct: ct);

        return View(new ReportPageViewModel
        {
            Result = collected,
            Descriptor = descriptor,
            Scope = scope,
            Range = ParseRange(range),
            From = from,
            To = to,
            Status = status,
            Category = category,
            Search = search,
            Sort = sort,
            Descending = desc,
            PageSize = collected.Rows.Count
        });
    }

    private async Task<ReportResult?> CollectAsync(ReportQuery query, AdminScope scope, CancellationToken ct)
    {
        try
        {
            var first = await _reports.RunAsync(query, scope, ct);
            if (first.TotalCount <= first.Rows.Count)
            {
                return first;
            }

            var rows = new List<ReportRow>(first.Rows);
            var page = 2;
            while (rows.Count < Math.Min(first.TotalCount, ExportRowCap) && page <= first.TotalPages)
            {
                var next = await _reports.RunAsync(query with { Page = page }, scope, ct);
                if (next.Rows.Count == 0) break;
                rows.AddRange(next.Rows);
                page++;
            }

            return first with { Rows = rows, Page = 1, PageSize = rows.Count, TotalCount = first.TotalCount };
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Report {Report} collection failed.", query.Key);
            return null;
        }
    }

    private static ReportPageViewModel BuildPage(ReportResult? result, ReportDescriptor descriptor, AdminScope scope,
        string? status, string? category, string? search, string? sort, bool desc, int page, int pageSize,
        DateTime? from, DateTime? to) =>
        new()
        {
            Result = result,
            Descriptor = descriptor,
            Scope = scope,
            Range = result?.Range ?? ParseRange(null),
            From = result?.FromUtc ?? from,
            To = result?.ToUtc ?? to,
            Status = status,
            Category = category,
            Search = search,
            Sort = sort,
            Descending = desc,
            Page = page,
            PageSize = result?.PageSize ?? pageSize,
            StatusOptions = StatusOptions(descriptor.Key),
            CategoryOptions = CategoryOptions(descriptor.Key)
        };

    private static ReportRange ParseRange(string? value) => (value ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "last7days" or "7" or "7d" or "week" => ReportRange.Last7Days,
        "last30days" or "30" or "30d" or "month" => ReportRange.Last30Days,
        "last90days" or "90" or "90d" or "quarter" => ReportRange.Last90Days,
        "yeartodate" or "ytd" or "year" => ReportRange.YearToDate,
        "alltime" or "all" => ReportRange.AllTime,
        "custom" => ReportRange.Custom,
        "" or null => ReportRange.Last30Days,
        _ => ReportRange.Last30Days
    };

    private static IReadOnlyList<SelectOption> StatusOptions(string key) => key switch
    {
        "donations" => Enum.GetValues<DonationStatus>().Select(v => new SelectOption(v.ToString(), AdminReportService.Humanize(v))).ToList(),
        "campaigns" => Enum.GetValues<CampaignStatus>().Select(v => new SelectOption(v.ToString(), AdminReportService.Humanize(v))).ToList(),
        "payments" => Enum.GetValues<PaymentStatus>().Select(v => new SelectOption(v.ToString(), AdminReportService.Humanize(v))).ToList(),
        "help-requests" => Enum.GetValues<HelpRequestStatus>().Select(v => new SelectOption(v.ToString(), AdminReportService.Humanize(v))).ToList(),
        "volunteers" => Enum.GetValues<VolunteerStatus>().Select(v => new SelectOption(v.ToString(), AdminReportService.Humanize(v))).ToList(),
        "activities" => Enum.GetValues<DriveStatus>().Select(v => new SelectOption(v.ToString(), AdminReportService.Humanize(v))).ToList(),
        "assistance" => new[]
        {
            new SelectOption("pending", "Pending decision"),
            new SelectOption("approved", "Approved"),
            new SelectOption("completed", "Completed"),
            new SelectOption("rejected", "Rejected")
        },
        "impact" => new[]
        {
            new SelectOption("verified", "Verified"),
            new SelectOption("unverified", "Unverified"),
            new SelectOption("counted", "Counted toward totals"),
            new SelectOption("excluded", "Excluded from totals")
        },
        "receipts" => new[]
        {
            new SelectOption("issued", "Issued"),
            new SelectOption("voided", "Voided"),
            new SelectOption("80g", "80G")
        },
        _ => Array.Empty<SelectOption>()
    };

    private static IReadOnlyList<SelectOption> CategoryOptions(string key) =>
        key is "help-requests" or "activities"
            ? Enum.GetValues<AssistanceCategory>().Select(v => new SelectOption(v.ToString(), AdminReportService.Humanize(v))).ToList()
            : Array.Empty<SelectOption>();
}
