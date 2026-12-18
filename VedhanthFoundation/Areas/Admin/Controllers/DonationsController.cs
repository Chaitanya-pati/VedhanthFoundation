using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.ViewModels;

namespace VedhanthFoundation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = AdminPermissions.DonationsRead)]
public class DonationsController : Controller
{
    private readonly IDonationAdminService _donations;
    private readonly IContentService _content;
    private readonly ILogger<DonationsController> _logger;

    public DonationsController(IDonationAdminService donations, IContentService content, ILogger<DonationsController> logger)
    {
        _donations = donations;
        _content = content;
        _logger = logger;
    }

    [HttpGet("/admin/donations")]
    public async Task<IActionResult> Index(string? q, DonationStatus? status, Guid? campaign, int page = 1, CancellationToken ct = default)
    {
        var query = new DonationAdminQuery(q?.Trim(), status, campaign, Math.Max(1, page), 20);
        var result = await _donations.SearchAsync(query, ct);
        ViewBag.Query = query;
        ViewBag.Campaigns = await _donations.CampaignOptionsAsync(ct);
        ViewBag.Statuses = Enum.GetValues<DonationStatus>();
        return View(result);
    }

    [HttpGet("/admin/donations/{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct = default)
    {
        var donation = await _donations.GetAsync(id, ct);
        if (donation is null)
        {
            TempData["AdminError"] = "That donation could not be found.";
            return RedirectToAction(nameof(Index));
        }
        return View(donation);
    }

    [HttpGet("/admin/donations/{id:guid}/invoice")]
    public async Task<IActionResult> Invoice(Guid id, CancellationToken ct = default)
    {
        var donation = await _donations.GetAsync(id, ct);
        if (donation is null)
        {
            TempData["AdminError"] = "That donation could not be found.";
            return RedirectToAction(nameof(Index));
        }
        var organization = await _content.GetOrganizationAsync(ct);
        var payment = donation.Transactions
            .Where(t => t.Status == PaymentStatus.Captured)
            .OrderByDescending(t => t.CreatedAtUtc)
            .FirstOrDefault();
        var model = new DonationInvoiceViewModel
        {
            Organization = organization,
            Donation = donation,
            Receipt = donation.Receipt,
            Payment = payment
        };
        ViewData["Title"] = "Donation invoice " + model.InvoiceNumber;
        return View(model);
    }

    [HttpGet("/admin/donations/new")]
    [Authorize(Policy = AdminPermissions.DonationsWrite)]
    public async Task<IActionResult> Create(CancellationToken ct = default)
    {
        var model = new DonationFormViewModel
        {
            Status = DonationStatus.Confirmed,
            ReceivedAtUtc = DateTime.UtcNow,
            Campaigns = await _donations.CampaignOptionsAsync(ct)
        };
        return View("Form", model);
    }

    [HttpPost("/admin/donations/new")]
    [Authorize(Policy = AdminPermissions.DonationsWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DonationFormViewModel model, CancellationToken ct = default)
    {
        var result = await _donations.CreateAsync(model.ToInput(), User.FindFirstValue(ClaimTypes.NameIdentifier), ct);
        if (!result.Success)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
            model.Campaigns = await _donations.CampaignOptionsAsync(ct);
            return View("Form", model);
        }
        TempData["AdminSuccess"] = "Donation recorded.";
        return RedirectToAction(nameof(Details), new { id = result.Id });
    }

    [HttpGet("/admin/donations/{id:guid}/edit")]
    [Authorize(Policy = AdminPermissions.DonationsWrite)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct = default)
    {
        var donation = await _donations.GetAsync(id, ct);
        if (donation is null)
        {
            TempData["AdminError"] = "That donation could not be found.";
            return RedirectToAction(nameof(Index));
        }
        if (donation.Status is DonationStatus.Refunded or DonationStatus.Reversed)
        {
            TempData["AdminError"] = "Refunded or reversed donations cannot be edited.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var campaigns = await _donations.CampaignOptionsAsync(ct);
        return View("Form", DonationFormViewModel.FromDonation(donation, campaigns));
    }

    [HttpPost("/admin/donations/{id:guid}/edit")]
    [Authorize(Policy = AdminPermissions.DonationsWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, DonationFormViewModel model, CancellationToken ct = default)
    {
        model.Id = id;
        var result = await _donations.UpdateAsync(id, model.ToInput(), ct);
        if (!result.Success)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
            model.Campaigns = await _donations.CampaignOptionsAsync(ct);
            return View("Form", model);
        }
        TempData["AdminSuccess"] = "Donation updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/donations/{id:guid}/confirm")]
    [Authorize(Policy = AdminPermissions.DonationsWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(Guid id, DateTime? receivedAtUtc, string? paymentReference, CancellationToken ct = default)
    {
        var result = await _donations.ConfirmAsync(id, receivedAtUtc, paymentReference, ct);
        SetFlash(result, result.Success ? "Donation confirmed." : result.Errors.FirstOrDefault());
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/donations/{id:guid}/fail")]
    [Authorize(Policy = AdminPermissions.DonationsWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Fail(Guid id, string? reason, CancellationToken ct = default)
    {
        var result = await _donations.MarkFailedAsync(id, reason, ct);
        SetFlash(result, result.Success ? "Donation marked as failed." : result.Errors.FirstOrDefault());
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/donations/{id:guid}/reverse")]
    [Authorize(Policy = AdminPermissions.DonationsWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reverse(Guid id, string reason, CancellationToken ct = default)
    {
        var result = await _donations.ReverseAsync(id, reason, ct);
        SetFlash(result, result.Success ? "Donation reversed and excluded from totals." : result.Errors.FirstOrDefault());
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/donations/{id:guid}/delete")]
    [Authorize(Policy = AdminPermissions.DonationsWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
    {
        var result = await _donations.DeleteAsync(id, ct);
        if (!result.Success)
        {
            SetFlash(result, result.Errors.FirstOrDefault());
            return RedirectToAction(nameof(Details), new { id });
        }
        TempData["AdminSuccess"] = "Donation deleted.";
        return RedirectToAction(nameof(Index));
    }

    private void SetFlash(DonationAdminOutcome result, string? message)
    {
        if (result.Success) TempData["AdminSuccess"] = message;
        else TempData["AdminError"] = message ?? "That action could not be completed.";
    }
}
