using Microsoft.AspNetCore.Mvc;
using VedhanthFoundation.Services;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.Services.Seo;
using VedhanthFoundation.ViewModels;

namespace VedhanthFoundation.Controllers;

public class HelpRequestController : Controller
{
    private readonly IHelpRequestService _helpRequests;
    private readonly SubmissionRateLimiter _limiter;
    private readonly ILogger<HelpRequestController> _logger;

    public HelpRequestController(IHelpRequestService helpRequests, SubmissionRateLimiter limiter, ILogger<HelpRequestController> logger)
    {
        _helpRequests = helpRequests;
        _limiter = limiter;
        _logger = logger;
    }

    [HttpGet("/request-help")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Request help";
        ViewData["Description"] = "Submit a confidential request for assistance. Every request is reviewed by a coordinator.";
        ViewData["Canonical"] = "/request-help";
        return View(new HelpRequestPageViewModel());
    }

    [HttpPost("/request-help")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(HelpRequestFormModel form, CancellationToken ct)
    {
        ViewData["Title"] = "Request help";

        if (!ModelState.IsValid)
        {
            return View(new HelpRequestPageViewModel { Form = form });
        }

        var key = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!_limiter.IsAllowed("help:" + key))
        {
            ModelState.AddModelError(string.Empty, "Too many submissions from this connection. Please wait a few minutes or call the office.");
            return View(new HelpRequestPageViewModel { Form = form });
        }

        var result = await _helpRequests.SubmitAsync(form.ToInput(), key, ct);
        if (!result.Success)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
            return View(new HelpRequestPageViewModel { Form = form });
        }

        TempData["ReferenceNumber"] = result.ReferenceNumber;
        TempData["TrackingToken"] = result.TrackingToken;
        return RedirectToAction(nameof(Confirmation));
    }

    [HttpGet("/request-help/received")]
    public IActionResult Confirmation()
    {
        var reference = TempData["ReferenceNumber"] as string;
        var token = TempData["TrackingToken"] as string;

        if (string.IsNullOrWhiteSpace(reference) || string.IsNullOrWhiteSpace(token))
        {
            return RedirectToAction(nameof(Index));
        }

        ViewData["Title"] = "Request received";
        ViewData["Robots"] = "noindex, nofollow";
        return View(new HelpRequestPageViewModel { ReferenceNumber = reference, TrackingToken = token });
    }

    [HttpGet("/track")]
    public IActionResult Track(string? reference, string? token)
    {
        ViewData["Title"] = "Track a request";
        ViewData["Robots"] = "noindex, nofollow";
        if (string.IsNullOrWhiteSpace(reference) || string.IsNullOrWhiteSpace(token))
        {
            return View(new TrackPageViewModel { Reference = reference ?? string.Empty });
        }

        return View(new TrackPageViewModel { Reference = reference, Token = token, Searched = false, Result = null, Error = null });
    }

    [HttpPost("/track")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Track(string reference, string token, CancellationToken ct)
    {
        ViewData["Title"] = "Track a request";
        ViewData["Robots"] = "noindex, nofollow";
        var model = new TrackPageViewModel { Reference = reference ?? string.Empty, Token = token ?? string.Empty, Searched = true };

        var result = await _helpRequests.TrackAsync(reference ?? string.Empty, token ?? string.Empty, ct);
        if (result is null)
        {
            model.Error = "We could not find a request with that reference and tracking code. Check both values and try again.";
            _logger.LogInformation("Unsuccessful tracking attempt.");
        }
        else
        {
            model.Result = result;
        }

        return View(model);
    }
}

public class VolunteerController : Controller
{
    private readonly IVolunteerService _volunteers;
    private readonly SubmissionRateLimiter _limiter;
    private readonly ISiteSeoService _seo;

    public VolunteerController(IVolunteerService volunteers, SubmissionRateLimiter limiter, ISiteSeoService seo)
    {
        _volunteers = volunteers;
        _limiter = limiter;
        _seo = seo;
    }

    [HttpGet("/volunteer")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Become a volunteer";
        ViewData["Description"] = $"Volunteer opportunities in {_seo.ServiceArea} — join our volunteers at healthcare camps, education support drives and community outreach.";
        ViewData["Canonical"] = "/volunteer";
        return View(new VolunteerPageViewModel());
    }

    [HttpPost("/volunteer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(VolunteerFormModel form, CancellationToken ct)
    {
        ViewData["Title"] = "Become a volunteer";
        if (!ModelState.IsValid) return View(new VolunteerPageViewModel { Form = form });

        var key = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!_limiter.IsAllowed("volunteer:" + key))
        {
            ModelState.AddModelError(string.Empty, "Too many submissions from this connection. Please try again later.");
            return View(new VolunteerPageViewModel { Form = form });
        }

        var result = await _volunteers.ApplyAsync(form.ToInput(), ct);
        if (!result.Success)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
            return View(new VolunteerPageViewModel { Form = form });
        }

        ViewData["Robots"] = "noindex, nofollow";
        return View("Thanks", new VolunteerPageViewModel { ReferenceNumber = result.ReferenceNumber });
    }
}

public class DonateController : Controller
{
    private readonly IDonationService _donations;
    private readonly ICampaignService _campaigns;
    private readonly SubmissionRateLimiter _limiter;

    public DonateController(IDonationService donations, ICampaignService campaigns, SubmissionRateLimiter limiter)
    {
        _donations = donations;
        _campaigns = campaigns;
        _limiter = limiter;
    }

    [HttpGet("/donate")]
    public async Task<IActionResult> Index(Guid? campaignId, CancellationToken ct)
    {
        ViewData["Title"] = "Donate";
        ViewData["Description"] = "Support welfare work with a one-time contribution. A receipt is issued for every confirmed donation.";
        ViewData["Canonical"] = "/donate";
        var campaigns = await _campaigns.GetFeaturedAsync(6, ct);
        return View(new DonatePageViewModel
        {
            Campaigns = campaigns,
            Form = new DonationFormModel { CampaignId = campaignId }
        });
    }

    [HttpPost("/donate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(DonationFormModel form, CancellationToken ct)
    {
        ViewData["Title"] = "Donate";
        var campaigns = await _campaigns.GetFeaturedAsync(6, ct);

        if (!ModelState.IsValid)
        {
            return View(new DonatePageViewModel { Form = form, Campaigns = campaigns });
        }

        var key = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!_limiter.IsAllowed("donate:" + key))
        {
            ModelState.AddModelError(string.Empty, "Too many attempts from this connection. Please try again later.");
            return View(new DonatePageViewModel { Form = form, Campaigns = campaigns });
        }

        var result = await _donations.RecordAsync(form.ToInput(), ct);
        if (!result.Success)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
            return View(new DonatePageViewModel { Form = form, Campaigns = campaigns });
        }

        ViewData["Robots"] = "noindex, nofollow";
        return View("Thanks", new DonatePageViewModel { ReferenceNumber = result.ReferenceNumber });
    }
}
