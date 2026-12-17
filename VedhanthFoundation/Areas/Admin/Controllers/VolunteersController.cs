using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.ViewModels;

namespace VedhanthFoundation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = AdminPermissions.VolunteersRead)]
public class VolunteersController : Controller
{
    private readonly IVolunteerAdminService _volunteers;
    private readonly IVolunteerService _workflow;
    private readonly ApplicationDbContext _db;
    private readonly ILogger<VolunteersController> _logger;

    public VolunteersController(IVolunteerAdminService volunteers, IVolunteerService workflow, ApplicationDbContext db, ILogger<VolunteersController> logger)
    {
        _volunteers = volunteers;
        _workflow = workflow;
        _db = db;
        _logger = logger;
    }

    [HttpGet("/admin/volunteers")]
    public async Task<IActionResult> Index(string? q, VolunteerStatus? status, string? area, string? skill,
        PreferredParticipationMethod? method, bool? cleared, int page = 1, CancellationToken ct = default)
    {
        ViewData["Title"] = "Volunteers";
        var query = new VolunteerQuery(q, status, area, skill, method, cleared, page, 20);
        PagedResult<VolunteerListItem> results;
        try
        {
            results = await _volunteers.SearchAsync(query, ct);
            ViewBag.Areas = await ServiceAreasAsync(ct);
            ViewBag.Skills = await _db.VolunteerSkills.AsNoTracking().Select(s => s.SkillName).Distinct().OrderBy(s => s).Take(40).ToListAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Volunteer admin search failed.");
            TempData["AdminError"] = "The volunteer directory could not be loaded right now. Check the database connection and try again.";
            results = new PagedResult<VolunteerListItem>(Array.Empty<VolunteerListItem>(), 1, 20, 0);
            ViewBag.Areas = new List<string>();
            ViewBag.Skills = new List<string>();
        }

        ViewBag.Query = query;
        return View(results);
    }

    [HttpGet("/admin/volunteers/new")]
    [Authorize(Policy = AdminPermissions.VolunteersWrite)]
    public IActionResult Create()
    {
        ViewData["Title"] = "Add volunteer";
        return View("Form", new VolunteerFormViewModel());
    }

    [HttpPost("/admin/volunteers/new")]
    [Authorize(Policy = AdminPermissions.VolunteersWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VolunteerFormViewModel model, CancellationToken ct = default)
    {
        var result = await _volunteers.CreateAsync(model.ToInput(), CurrentUserId, ct);
        if (!result.Ok)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "The volunteer could not be saved.");
            ViewData["Title"] = "Add volunteer";
            return View("Form", model);
        }
        TempData["AdminSuccess"] = "Volunteer added.";
        return RedirectToAction(nameof(Details), new { id = result.Id });
    }

    [HttpGet("/admin/volunteers/{id:guid}/edit")]
    [Authorize(Policy = AdminPermissions.VolunteersWrite)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct = default)
    {
        var profile = await _volunteers.GetProfileAsync(id, ct);
        if (profile is null) return NotFound();
        ViewData["Title"] = "Edit " + profile.Volunteer.FullName;
        return View("Form", VolunteerFormViewModel.FromVolunteer(profile.Volunteer));
    }

    [HttpPost("/admin/volunteers/{id:guid}/edit")]
    [Authorize(Policy = AdminPermissions.VolunteersWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, VolunteerFormViewModel model, CancellationToken ct = default)
    {
        model.Id = id;
        var result = await _volunteers.UpdateAsync(id, model.ToInput(), CurrentUserId, ct);
        if (!result.Ok)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "The volunteer could not be updated.");
            ViewData["Title"] = "Edit " + model.FullName;
            return View("Form", model);
        }
        TempData["AdminSuccess"] = "Volunteer updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/volunteers/{id:guid}/delete")]
    [Authorize(Policy = AdminPermissions.VolunteersWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
    {
        var result = await _volunteers.DeleteAsync(id, CurrentUserId, ct);
        if (!result.Ok)
        {
            SetFlash(false, result.Error ?? "The volunteer could not be deleted.");
            return RedirectToAction(nameof(Details), new { id });
        }
        TempData["AdminSuccess"] = "Volunteer deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/admin/volunteers/{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct = default)
    {
        var profile = await _volunteers.GetProfileAsync(id, ct);
        if (profile is null) return NotFound();

        ViewData["Title"] = profile.Volunteer.FullName;
        ViewBag.Drives = await _db.WelfareDrives.AsNoTracking()
            .OrderByDescending(d => d.StartedAtUtc)
            .Select(d => new { d.Id, d.Title, d.RequiresSafeguarding })
            .Take(50)
            .ToListAsync(ct);

        return View(profile);
    }

    [HttpPost("/admin/volunteers/{id:guid}/status")]
    [Authorize(Policy = AdminPermissions.VolunteersWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(Guid id, VolunteerStatus status, string? note, CancellationToken ct = default)
    {
        var result = await _workflow.ChangeStatusAsync(id, status, note, CurrentUserId, User.Identity?.Name ?? "coordinator", ct);
        SetFlash(result.Ok, result.Ok ? $"Status changed to {status}." : result.Error);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/volunteers/{id:guid}/safeguarding")]
    [Authorize(Policy = AdminPermissions.VolunteersWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Safeguarding(Guid id, bool cleared, string? note, CancellationToken ct = default)
    {
        var result = await _volunteers.SetSafeguardingAsync(id, cleared, note, CurrentUserId, ct);
        SetFlash(result.Ok, result.Ok ? (cleared ? "Safeguarding clearance recorded." : "Safeguarding clearance withdrawn.") : result.Error);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/volunteers/{id:guid}/skills")]
    [Authorize(Policy = AdminPermissions.VolunteersWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Skills(Guid id, string? skills, CancellationToken ct = default)
    {
        var list = (skills ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var result = await _volunteers.SetSkillsAsync(id, list, CurrentUserId, ct);
        SetFlash(result.Ok, result.Ok ? "Skills updated." : result.Error);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/volunteers/{id:guid}/availability")]
    [Authorize(Policy = AdminPermissions.VolunteersWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Availability(Guid id, string? note, string? days, CancellationToken ct = default)
    {
        var existing = await _db.VolunteerAvailabilities.AsNoTracking().Where(a => a.VolunteerId == id).ToListAsync(ct);
        var slots = existing
            .Select(a => new VolunteerAvailabilityInput(a.DayOfWeek, a.FromTime, a.ToTime, a.IsFlexible))
            .ToList();

        var chosen = (days ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (chosen.Length > 0)
        {
            slots = chosen.Select(day => new VolunteerAvailabilityInput(day, null, null, true)).ToList();
        }

        var result = await _volunteers.SetAvailabilityAsync(id, slots, note, CurrentUserId, ct);
        SetFlash(result.Ok, result.Ok ? "Availability updated." : result.Error);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/volunteers/{id:guid}/assignments")]
    [Authorize(Policy = AdminPermissions.VolunteersWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(Guid id, string title, DateTime? scheduledAt, Guid? driveId, string? description, CancellationToken ct = default)
    {
        var scheduledUtc = scheduledAt?.ToUniversalTime();
        var result = await _volunteers.AssignAsync(id, new VolunteerAssignmentInput(driveId, title, scheduledUtc, description), CurrentUserId, User.Identity?.Name ?? "coordinator", ct);
        SetFlash(result.Ok, result.Ok ? "Assignment added." : result.Error);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/volunteers/{id:guid}/attendance")]
    [Authorize(Policy = AdminPermissions.VolunteersWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Attendance(Guid id, DateOnly date, decimal hours, VolunteerAttendanceStatus status, string? notes, Guid? assignmentId, Guid? driveId, CancellationToken ct = default)
    {
        var result = await _volunteers.RecordAttendanceAsync(id, new VolunteerAttendanceInput(date, hours, status, notes, assignmentId, driveId), CurrentUserId, ct);
        SetFlash(result.Ok, result.Ok ? "Attendance recorded." : result.Error);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/volunteers/{id:guid}/attendance/{attendanceId:guid}/verify")]
    [Authorize(Policy = AdminPermissions.VolunteersWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(Guid id, Guid attendanceId, bool verified, CancellationToken ct = default)
    {
        var result = await _volunteers.VerifyAttendanceAsync(attendanceId, verified, CurrentUserId, ct);
        SetFlash(result.Ok, result.Ok ? (verified ? "Hours verified." : "Verification withdrawn.") : result.Error);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet("/admin/volunteers/export")]
    [Authorize(Policy = AdminPermissions.ReportsExport)]
    public async Task<IActionResult> Export(string? q, VolunteerStatus? status, string? area, string? skill,
        PreferredParticipationMethod? method, bool? cleared, CancellationToken ct = default)
    {
        var csv = await _volunteers.ExportCsvAsync(new VolunteerQuery(q, status, area, skill, method, cleared), ct);
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", $"volunteers-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv");
    }

    private Guid CurrentUserId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    private void SetFlash(bool ok, string? message)
    {
        TempData[ok ? "AdminSuccess" : "AdminError"] = message;
    }

    private async Task<List<string>> ServiceAreasAsync(CancellationToken ct)
    {
        try
        {
            return await _db.Volunteers.AsNoTracking()
                .Where(v => v.PreferredServiceArea != null)
                .Select(v => v.PreferredServiceArea!)
                .Distinct()
                .OrderBy(v => v)
                .ToListAsync(ct);
        }
        catch
        {
            return new List<string>();
        }
    }
}
