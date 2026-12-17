using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.ViewModels;

namespace VedhanthFoundation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = AdminPermissions.ContentRead)]
public class CmsController : Controller
{
    private readonly ICmsAdminService _cms;

    public CmsController(ICmsAdminService cms)
    {
        _cms = cms;
    }

    [HttpGet("/admin/cms")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["Title"] = "CMS — website visibility";
        var overview = await _cms.GetOverviewAsync(ct);
        return View(new CmsViewModel
        {
            Overview = overview,
            CanEdit = User.HasClaim("permission", AdminPermissions.ContentWrite)
        });
    }

    [HttpPost("/admin/cms/campaigns")]
    [Authorize(Policy = AdminPermissions.ContentWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCampaigns([FromForm] List<CmsItemForm> items, CancellationToken ct)
    {
        var result = await _cms.SaveCampaignsAsync(items.Select(i => i.ToInput()).ToList(), ct);
        TempData[result.Success ? "AdminSuccess" : "AdminError"] = result.Success
            ? "Campaign website settings saved."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/admin/cms/activities")]
    [Authorize(Policy = AdminPermissions.ContentWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveActivities([FromForm] List<CmsItemForm> items, CancellationToken ct)
    {
        var result = await _cms.SaveActivitiesAsync(items.Select(i => i.ToInput()).ToList(), ct);
        TempData[result.Success ? "AdminSuccess" : "AdminError"] = result.Success
            ? "Activity website settings saved."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Index));
    }
}
