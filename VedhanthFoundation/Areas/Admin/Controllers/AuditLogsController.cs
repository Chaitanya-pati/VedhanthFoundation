using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VedhanthFoundation.Areas.Admin.Models;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.Services.Reporting;

namespace VedhanthFoundation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = AdminPermissions.AuditRead)]
[Route("admin/audit")]
public class AuditLogsController : Controller
{
    private const int ExportRowCap = 5000;

    private readonly IAuditLogReader _reader;
    private readonly IAuditService _audit;
    private readonly ILogger<AuditLogsController> _logger;

    public AuditLogsController(IAuditLogReader reader, IAuditService audit, ILogger<AuditLogsController> logger)
    {
        _reader = reader;
        _audit = audit;
        _logger = logger;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(
        string? search = null, string? action = null, string? outcome = null, string? entityType = null,
        string? userId = null, int? days = 30, string? sort = "occurred", bool desc = true,
        int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        ViewData["Title"] = "Audit trail";
        var scope = AdminScope.FromClaims(User);
        var query = BuildQuery(search, action, outcome, entityType, userId, days, sort, desc, page, pageSize);

        try
        {
            var result = await _reader.SearchAsync(query, ct);
            var model = new AuditPageViewModel
            {
                Entries = result.Items,
                Page = result.Page,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount,
                Search = search,
                Action = action,
                Outcome = outcome,
                EntityType = entityType,
                UserId = userId,
                Days = days,
                Sort = sort,
                Descending = desc,
                EntityTypes = await _reader.EntityTypesAsync(ct),
                Actors = await _reader.ActorsAsync(ct),
                Scope = scope
            };
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Audit trail could not be read.");
            return View(new AuditPageViewModel
            {
                Search = search,
                Action = action,
                Outcome = outcome,
                EntityType = entityType,
                UserId = userId,
                Days = days,
                Sort = sort,
                Descending = desc,
                Page = page,
                PageSize = pageSize,
                Scope = scope,
                DataUnavailable = true
            });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        ViewData["Title"] = "Audit entry";
        AuditLog? entry;
        try
        {
            entry = await _reader.GetAsync(id, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Audit entry {Id} could not be read.", id);
            TempData["AdminError"] = "The database did not answer, so this audit entry cannot be opened right now.";
            return RedirectToAction(nameof(Index));
        }

        if (entry is null) return NotFound();

        await _audit.LogAsync(AuditAction.View, "AuditLog", id.ToString(),
            $"Opened audit entry for {entry.EntityType ?? "system"} action {entry.Action}.", AuditOutcome.Success, ct: ct);

        ViewData["Changes"] = string.IsNullOrWhiteSpace(entry.ChangesJson)
            ? null
            : AuditRedactor.Redact(entry.ChangesJson);
        return View(entry);
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export(
        string? search = null, string? action = null, string? outcome = null, string? entityType = null,
        string? userId = null, int? days = 30, CancellationToken ct = default)
    {
        var scope = AdminScope.FromClaims(User);
        if (!scope.Exports)
        {
            await _audit.LogAsync(AuditAction.AccessDenied, "AuditLog", null,
                "Audit trail export refused: export permission not held.", AuditOutcome.Denied, ct: ct);
            return Forbid();
        }

        var query = BuildQuery(search, action, outcome, entityType, userId, days, "occurred", true, 1, 200);

        try
        {
            var entries = new List<AuditLog>();
            var page = 1;
            while (entries.Count < ExportRowCap)
            {
                var result = await _reader.SearchAsync(query with { Page = page }, ct);
                entries.AddRange(result.Items);
                if (entries.Count >= result.TotalCount || result.Items.Count == 0) break;
                page++;
            }

            await _audit.LogAsync(AuditAction.Export, "AuditLog", null,
                $"Exported {entries.Count} audit entr{(entries.Count == 1 ? "y" : "ies")} to CSV.", AuditOutcome.Success,
                $"{{\"days\":{days},\"action\":\"{action}\",\"outcome\":\"{outcome}\",\"search\":\"{search}\"}}", ct);

            return File(_reader.ExportCsv(entries), "text/csv; charset=utf-8",
                $"audit-trail-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Audit trail export failed.");
            TempData["AdminError"] = "The audit trail could not be exported because the database did not answer.";
            return RedirectToAction(nameof(Index));
        }
    }

    private static AuditQuery BuildQuery(string? search, string? action, string? outcome, string? entityType,
        string? userId, int? days, string? sort, bool desc, int page, int pageSize)
    {
        AuditAction? actionValue = Enum.TryParse<AuditAction>(action, true, out var parsedAction) ? parsedAction : null;
        AuditOutcome? outcomeValue = Enum.TryParse<AuditOutcome>(outcome, true, out var parsedOutcome) ? parsedOutcome : null;
        var from = days is > 0 ? DateTime.UtcNow.AddDays(-days.Value) : (DateTime?)null;

        return new AuditQuery(search, actionValue, outcomeValue, entityType, userId, from, null,
            sort, desc, Math.Max(1, page), pageSize);
    }
}
