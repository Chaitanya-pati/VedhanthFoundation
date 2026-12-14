using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.Services.Reporting;

namespace VedhanthFoundation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
public class DashboardController : Controller
{
    private readonly IAdminReportService _reports;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(IAdminReportService reports, ILogger<DashboardController> logger)
    {
        _reports = reports;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? range, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var window = ParseRange(range);
        ViewData["Title"] = "Dashboard";
        ViewData["Range"] = window;
        ViewData["From"] = from;
        ViewData["To"] = to;

        var scope = AdminScope.FromClaims(User);
        var model = await _reports.GetDashboardAsync(window, from, to, scope, ct);

        if (model is null)
        {
            _logger.LogWarning("Dashboard data unavailable; the database did not answer.");
            ViewData["DataWarning"] = "The database is not reachable, so these figures are unavailable right now. " +
                                      "Nothing here is estimated or invented — reload once the connection is restored.";
        }

        ViewData["Scope"] = scope;
        return View(model ?? new DashboardSnapshot(
            DateTime.UtcNow, window, null, null,
            Array.Empty<DashboardKpi>(), Array.Empty<DashboardChart>(), Array.Empty<DashboardAlert>(),
            Array.Empty<RecentHelpRequestRow>(), Array.Empty<RecentDonationRow>(),
            Array.Empty<PendingApprovalRow>(), Array.Empty<UpcomingActivityRow>(),
            Array.Empty<RecentAuditRow>(), Array.Empty<string>()));
    }

    private static ReportRange ParseRange(string? value) => (value ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "7" or "7d" or "week" => ReportRange.Last7Days,
        "90" or "90d" or "quarter" => ReportRange.Last90Days,
        "ytd" or "year" => ReportRange.YearToDate,
        "all" or "alltime" => ReportRange.AllTime,
        "custom" => ReportRange.Custom,
        _ => ReportRange.Last30Days
    };
}
