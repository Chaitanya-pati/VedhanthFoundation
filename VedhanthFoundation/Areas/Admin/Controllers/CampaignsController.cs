using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.ViewModels;

namespace VedhanthFoundation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = AdminPermissions.CampaignsRead)]
public class CampaignsController : Controller
{
    private readonly ICampaignAdminService _campaigns;

    public CampaignsController(ICampaignAdminService campaigns)
    {
        _campaigns = campaigns;
    }

    [HttpGet("/admin/campaigns")]
    public async Task<IActionResult> Index(string? q, CampaignStatus? state, ContentStatus? status, int page = 1, CancellationToken ct = default)
    {
        var query = new CampaignListQuery(q, state, status, page);
        var results = await _campaigns.SearchAsync(query, ct);
        ViewBag.Query = query;
        ViewBag.States = Enum.GetValues<CampaignStatus>();
        ViewBag.Statuses = Enum.GetValues<ContentStatus>();
        ViewData["Title"] = "Campaigns";
        return View(results);
    }

    [HttpGet("/admin/campaigns/new")]
    [Authorize(Policy = AdminPermissions.CampaignsWrite)]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        ViewData["Title"] = "New campaign";
        await LoadOptionsAsync(ct);
        return View("Form", new CampaignFormViewModel());
    }

    [HttpPost("/admin/campaigns/new")]
    [Authorize(Policy = AdminPermissions.CampaignsWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromForm] CampaignFormViewModel form, CancellationToken ct)
    {
        var input = form.Campaign with { GalleryImages = GalleryFiles() };
        var result = await _campaigns.CreateAsync(input, ct);
        if (!result.Success)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
            ViewData["Title"] = "New campaign";
            await LoadOptionsAsync(ct);
            return View("Form", form);
        }

        TempData["AdminSuccess"] = result.Notice is null ? "Campaign created." : $"Campaign created. {result.Notice}";
        return Redirect($"/admin/campaigns/{result.Id}");
    }

    [HttpGet("/admin/campaigns/{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var campaign = await _campaigns.GetAsync(id, ct);
        if (campaign is null) return NotFound();
        ViewBag.MediaAssets = await _campaigns.MediaOptionsAsync(ct);
        ViewData["Title"] = campaign.Title;
        return View(campaign);
    }

    [HttpGet("/admin/campaigns/{id:guid}/edit")]
    [Authorize(Policy = AdminPermissions.CampaignsWrite)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var campaign = await _campaigns.GetAsync(id, ct);
        if (campaign is null) return NotFound();
        ViewData["Title"] = "Edit campaign";
        await LoadOptionsAsync(ct);
        return View("Form", CampaignFormViewModel.From(campaign));
    }

    [HttpPost("/admin/campaigns/{id:guid}/edit")]
    [Authorize(Policy = AdminPermissions.CampaignsWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [FromForm] CampaignFormViewModel form, CancellationToken ct)
    {
        var input = form.Campaign with { GalleryImages = GalleryFiles() };
        var result = await _campaigns.UpdateAsync(id, input, ct);
        if (!result.Success)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
            ViewData["Title"] = "Edit campaign";
            await LoadOptionsAsync(ct);
            return View("Form", form);
        }

        TempData["AdminSuccess"] = result.Notice is null ? "Campaign saved." : $"Campaign saved. {result.Notice}";
        return Redirect($"/admin/campaigns/{id}");
    }

    [HttpPost("/admin/campaigns/{id:guid}/publish")]
    [Authorize(Policy = AdminPermissions.CampaignsWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(Guid id, bool published, CancellationToken ct)
    {
        var result = await _campaigns.SetPublishedAsync(id, published, ct);
        TempData[result.Success ? "AdminSuccess" : "AdminError"] = result.Success
            ? (published ? "Campaign published." : "Campaign unpublished.")
            : result.Error;
        return Redirect($"/admin/campaigns/{id}");
    }

    [HttpPost("/admin/campaigns/{id:guid}/state")]
    [Authorize(Policy = AdminPermissions.CampaignsWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> State(Guid id, CampaignStatus state, CancellationToken ct)
    {
        var result = await _campaigns.SetStateAsync(id, state, ct);
        TempData[result.Success ? "AdminSuccess" : "AdminError"] = result.Success
            ? $"Campaign moved to {state}."
            : result.Error;
        return Redirect($"/admin/campaigns/{id}");
    }

    [HttpPost("/admin/campaigns/{id:guid}/delete")]
    [Authorize(Policy = AdminPermissions.CampaignsWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await _campaigns.DeleteAsync(id, ct);
        if (!result.Success)
        {
            TempData["AdminError"] = result.Error;
            return Redirect($"/admin/campaigns/{id}");
        }

        TempData["AdminSuccess"] = "Campaign deleted.";
        return Redirect("/admin/campaigns");
    }

    [HttpPost("/admin/campaigns/{id:guid}/media")]
    [Authorize(Policy = AdminPermissions.CampaignsWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMedia(Guid id, CampaignMediaFormViewModel form, CancellationToken ct = default)
    {
        form.ImageFiles = Request.Form.Files;
        var result = await _campaigns.AddMediaAsync(id, form.ToInput(), ct);
        var count = form.ImageFiles.Count;
        var galleryMessage = count > 1 ? $"{count} images added to the gallery." : "Image added to the gallery.";
        TempData[result.Success ? "AdminSuccess" : "AdminError"] = result.Success
            ? (result.Notice is null ? galleryMessage : $"{galleryMessage} {result.Notice}")
            : result.Error;
        return Redirect($"/admin/campaigns/{id}");
    }

    [HttpPost("/admin/campaigns/{id:guid}/media/{linkId:guid}/remove")]
    [Authorize(Policy = AdminPermissions.CampaignsWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveMedia(Guid id, Guid linkId, CancellationToken ct)
    {
        var result = await _campaigns.RemoveMediaAsync(id, linkId, ct);
        TempData[result.Success ? "AdminSuccess" : "AdminError"] = result.Success
            ? "Image removed from the gallery."
            : result.Error;
        return Redirect($"/admin/campaigns/{id}");
    }

    private IReadOnlyList<IFormFile> GalleryFiles() =>
        Request.Form.Files.GetFiles("GalleryImages").Where(f => f.Length > 0).ToList();

    private async Task LoadOptionsAsync(CancellationToken ct)
    {
        ViewBag.MediaAssets = await _campaigns.MediaOptionsAsync(ct);
    }
}
