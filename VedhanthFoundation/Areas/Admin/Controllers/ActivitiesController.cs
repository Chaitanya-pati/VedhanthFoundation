using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.Services.Workflows;
using VedhanthFoundation.ViewModels;

namespace VedhanthFoundation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = AdminPermissions.ActivitiesRead)]
public class ActivitiesController : Controller
{
    private readonly IDriveAdminService _drives;

    public ActivitiesController(IDriveAdminService drives) => _drives = drives;

    [HttpGet("/admin/activities")]
    public async Task<IActionResult> Index(string? q, DriveStatus? state, ContentStatus? status,
        AssistanceCategory? category, int page = 1, CancellationToken ct = default)
    {
        ViewData["Title"] = "Welfare activities";
        var query = new DriveListQuery(q, state, status, category, page);
        var results = await _drives.SearchAsync(query, ct);
        ViewBag.Query = query;
        ViewBag.States = DriveWorkflow.AllStates;
        ViewBag.Categories = Enum.GetValues<AssistanceCategory>().Cast<AssistanceCategory>().ToList();
        return View(results);
    }

    [HttpGet("/admin/activities/new")]
    [Authorize(Policy = AdminPermissions.ActivitiesWrite)]
    public async Task<IActionResult> Create(CancellationToken ct = default)
    {
        ViewData["Title"] = "New activity";
        await LoadOptionsAsync(ct);
        return View("Form", new DriveFormViewModel { Drive = DriveInput.Empty() });
    }

    [HttpPost("/admin/activities/new")]
    [Authorize(Policy = AdminPermissions.ActivitiesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DriveFormViewModel form, CancellationToken ct = default)
    {
        var input = form.Drive with { GalleryImages = GalleryFiles() };
        var result = await _drives.CreateAsync(input, ct);
        if (!result.Success)
        {
            if (result.FieldErrors is not null)
                foreach (var e in result.FieldErrors) ModelState.AddModelError(e.Key, e.Value);
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
            await LoadOptionsAsync(ct);
            return View("Form", form);
        }
        TempData["AdminSuccess"] = result.Notice is null
            ? "Activity created as a draft. Add details, then move it to Scheduled when the plan is firm."
            : $"Activity created as a draft. {result.Notice}";
        return RedirectToAction(nameof(Details), new { id = result.Id });
    }

    [HttpGet("/admin/activities/{id:guid}/edit")]
    [Authorize(Policy = AdminPermissions.ActivitiesWrite)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct = default)
    {
        var drive = await _drives.GetAsync(id, ct);
        if (drive is null) return NotFound();
        ViewData["Title"] = $"Edit — {drive.Title}";
        await LoadOptionsAsync(ct);
        return View("Form", DriveFormViewModel.From(drive));
    }

    [HttpPost("/admin/activities/{id:guid}/edit")]
    [Authorize(Policy = AdminPermissions.ActivitiesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, DriveFormViewModel form, CancellationToken ct = default)
    {
        var input = form.Drive with { GalleryImages = GalleryFiles() };
        var result = await _drives.UpdateAsync(id, input, ct);
        if (!result.Success)
        {
            if (result.FieldErrors is not null)
                foreach (var e in result.FieldErrors) ModelState.AddModelError(e.Key, e.Value);
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
            await LoadOptionsAsync(ct);
            return View("Form", form);
        }
        TempData["AdminSuccess"] = result.Notice is null ? "Activity saved." : $"Activity saved. {result.Notice}";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/activities/{id:guid}/delete")]
    [Authorize(Policy = AdminPermissions.ActivitiesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
    {
        var result = await _drives.DeleteAsync(id, ct);
        if (!result.Success)
        {
            TempData["AdminError"] = result.Error;
            return RedirectToAction(nameof(Details), new { id });
        }
        TempData["AdminSuccess"] = "Activity deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/admin/activities/{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct = default)
    {
        var drive = await _drives.GetAsync(id, ct);
        if (drive is null) return NotFound();
        ViewData["Title"] = drive.Title;
        await LoadOptionsAsync(ct);
        ViewBag.NextStates = DriveWorkflow.NextStates(drive.DriveState);
        ViewBag.CanPublish = DriveWorkflow.CanPublish(drive.DriveState);
        return View(drive);
    }

    [HttpPost("/admin/activities/{id:guid}/state")]
    [Authorize(Policy = AdminPermissions.ActivitiesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Transition(Guid id, DriveStatus state, CancellationToken ct = default)
    {
        var result = await _drives.TransitionAsync(id, state, ct);
        TempData[result.Success ? "AdminSuccess" : "AdminError"] = result.Success
            ? $"Activity moved to {state}."
            : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/activities/{id:guid}/publish")]
    [Authorize(Policy = AdminPermissions.ActivitiesPublish)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(Guid id, bool published, CancellationToken ct = default)
    {
        var result = await _drives.SetPublishedAsync(id, published, ct);
        TempData[result.Success ? "AdminSuccess" : "AdminError"] = result.Success
            ? (published ? "Activity published to the public site." : "Activity unpublished.")
            : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/activities/{id:guid}/media")]
    [Authorize(Policy = AdminPermissions.ActivitiesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMedia(Guid id, DriveMediaFormViewModel form, CancellationToken ct = default)
    {
        form.ImageFiles = Request.Form.Files;
        var result = await _drives.AddMediaAsync(id, form.ToInput(), ct);
        var count = form.ImageFiles.Count;
        var galleryMessage = count > 1 ? $"{count} images added to the gallery." : "Image added to the gallery.";
        TempData[result.Success ? "AdminSuccess" : "AdminError"] = result.Success
            ? (result.Notice is null ? galleryMessage : $"{galleryMessage} {result.Notice}")
            : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/activities/{id:guid}/media/{linkId:guid}/remove")]
    [Authorize(Policy = AdminPermissions.ActivitiesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveMedia(Guid id, Guid linkId, CancellationToken ct = default)
    {
        var result = await _drives.RemoveMediaAsync(id, linkId, ct);
        TempData[result.Success ? "AdminSuccess" : "AdminError"] = result.Success ? "Image removed." : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/activities/{id:guid}/impact")]
    [Authorize(Policy = AdminPermissions.ActivitiesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddImpact(Guid id, DriveImpactFormViewModel form, CancellationToken ct = default)
    {
        var result = await _drives.AddImpactAsync(id, form.ToInput(), ct);
        TempData[result.Success ? "AdminSuccess" : "AdminError"] = result.Success
            ? "Impact figure recorded."
            : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/activities/{id:guid}/impact/{impactId:guid}/remove")]
    [Authorize(Policy = AdminPermissions.ActivitiesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveImpact(Guid id, Guid impactId, CancellationToken ct = default)
    {
        var result = await _drives.RemoveImpactAsync(id, impactId, ct);
        TempData[result.Success ? "AdminSuccess" : "AdminError"] = result.Success ? "Impact figure removed." : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/activities/{id:guid}/participants")]
    [Authorize(Policy = AdminPermissions.ActivitiesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddParticipant(Guid id, DriveParticipantFormViewModel form, CancellationToken ct = default)
    {
        var result = await _drives.AddParticipantAsync(id, form.ToInput(), ct);
        TempData[result.Success ? "AdminSuccess" : "AdminError"] = result.Success
            ? "Participant added."
            : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/activities/{id:guid}/participants/{participationId:guid}/remove")]
    [Authorize(Policy = AdminPermissions.ActivitiesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveParticipant(Guid id, Guid participationId, CancellationToken ct = default)
    {
        var result = await _drives.RemoveParticipantAsync(id, participationId, ct);
        TempData[result.Success ? "AdminSuccess" : "AdminError"] = result.Success ? "Participant removed." : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    private IReadOnlyList<IFormFile> GalleryFiles() =>
        Request.Form.Files.GetFiles("GalleryImages").Where(f => f.Length > 0).ToList();

    private async Task LoadOptionsAsync(CancellationToken ct)
    {
        ViewBag.Volunteers = await _drives.VolunteerOptionsAsync(ct);
        ViewBag.MediaAssets = await _drives.MediaOptionsAsync(ct);
        ViewBag.HelpRequests = await _drives.HelpRequestOptionsAsync(ct);
    }
}
