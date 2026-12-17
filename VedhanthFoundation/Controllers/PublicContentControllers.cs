using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using VedhanthFoundation.Helpers;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.Services.Seo;
using VedhanthFoundation.ViewModels;

namespace VedhanthFoundation.Controllers;

public class AboutController : Controller
{
    private readonly IContentService _content;
    private readonly ISiteSeoService _seo;

    public AboutController(IContentService content, ISiteSeoService seo)
    {
        _content = content;
        _seo = seo;
    }

    [OutputCache(PolicyName = "PublicContent")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["Title"] = "About the foundation";
        ViewData["Description"] = $"A charitable foundation based in {_seo.ServiceArea}. Who we are, what we stand for and how we work with the communities we serve.";
        ViewData["Canonical"] = "/about";
        return View(new AboutPageViewModel { Content = await _content.GetAboutAsync(ct) });
    }

    [OutputCache(PolicyName = "PublicContent")]
    public async Task<IActionResult> Mission(CancellationToken ct)
    {
        ViewData["Title"] = "Mission, vision and values";
        ViewData["Description"] = "Our mission, the vision that guides our work and the values that shape every decision we take with a family.";
        ViewData["Canonical"] = "/about/mission";
        ViewData.AddBreadcrumbs(_seo, new SeoBreadcrumb("About", "/about"), new SeoBreadcrumb("Mission", "/about/mission"));
        var model = new AboutPageViewModel { Content = await _content.GetAboutAsync(ct) };
        return View(model);
    }

    [OutputCache(PolicyName = "PublicContent")]
    public async Task<IActionResult> Trustees(CancellationToken ct)
    {
        ViewData["Title"] = "Trustees and leadership";
        ViewData["Description"] = "The trustees and leadership team responsible for governance, financial oversight and programme delivery.";
        ViewData["Canonical"] = "/about/trustees";
        ViewData.AddBreadcrumbs(_seo, new SeoBreadcrumb("About", "/about"), new SeoBreadcrumb("Trustees", "/about/trustees"));
        var model = new AboutPageViewModel { Content = await _content.GetAboutAsync(ct) };
        return View(model);
    }
}

public class ServicesController : Controller
{
    private readonly IContentService _content;
    private readonly ISiteSeoService _seo;

    public ServicesController(IContentService content, ISiteSeoService seo)
    {
        _content = content;
        _seo = seo;
    }

    [Route("our-work")]
    [OutputCache(PolicyName = "PublicContent")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["Title"] = "Our work";
        ViewData["Description"] = $"The programmes we run across {_seo.ServiceArea} — elderly care, child welfare, education support, healthcare camps, nutrition and shelter assistance.";
        ViewData["Canonical"] = "/our-work";
        var model = await _content.GetServicesAsync(ct);
        return View(model);
    }

    [Route("our-work/{slug}")]
    [OutputCache(PolicyName = "PublicContent")]
    public async Task<IActionResult> Details(string slug, CancellationToken ct)
    {
        var service = await _content.GetServiceBySlugAsync(slug, ct);
        if (service is null) return NotFound();

        var all = await _content.GetServicesAsync(ct);
        ViewData["Title"] = service.SeoTitle ?? service.Title;
        ViewData["Description"] = service.SeoDescription ?? service.Summary
            ?? $"How Vedhanth Janseva Foundation delivers {service.Title.ToLowerInvariant()} support to families in need.";
        ViewData["Canonical"] = $"/our-work/{service.Slug}";
        ViewData["OgImage"] = service.CoverMedia is null ? null : ContentImages.MediaUrl(service.CoverMedia.RelativePath);
        ViewData.AddBreadcrumbs(_seo, new SeoBreadcrumb("Our work", "/our-work"), new SeoBreadcrumb(service.Title, $"/our-work/{service.Slug}"));
        ViewData.AddStructuredData( _seo.SerializeJsonLd(new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Service",
            ["name"] = service.Title,
            ["description"] = service.Summary,
            ["url"] = _seo.AbsoluteUrl($"/our-work/{service.Slug}"),
            ["serviceType"] = service.Title,
            ["areaServed"] = new Dictionary<string, object?> { ["@type"] = "Country", ["name"] = "India" },
            ["provider"] = new Dictionary<string, object?>
            {
                ["@type"] = "NGO",
                ["name"] = _seo.SiteName,
                ["url"] = _seo.BaseUrl + "/"
            }
        }));
        return View(new ServiceDetailViewModel
        {
            Service = service,
            Others = all.Services.Where(s => s.Slug != slug).Take(3).ToList()
        });
    }
}

public class CampaignsController : Controller
{
    private readonly ICampaignService _campaigns;
    private readonly ISiteSeoService _seo;

    public CampaignsController(ICampaignService campaigns, ISiteSeoService seo)
    {
        _campaigns = campaigns;
        _seo = seo;
    }

    [Route("campaigns")]
    [OutputCache(PolicyName = "PublicContent")]
    public async Task<IActionResult> Index(int page = 1, CancellationToken ct = default)
    {
        ViewData["Title"] = "Fundraising campaigns";
        ViewData["Description"] = $"Current fundraising campaigns supporting food, education, healthcare and shelter in {_seo.ServiceArea} — see what each campaign funds and give with confidence.";
        ViewData["Canonical"] = page > 1 ? $"/campaigns?page={page}" : "/campaigns";
        return View(new CampaignListViewModel { Campaigns = await _campaigns.GetPublishedAsync(page, 9, ct) });
    }

    [Route("campaigns/{slug}")]
    public async Task<IActionResult> Details(string slug, CancellationToken ct)
    {
        var campaign = await _campaigns.GetBySlugAsync(slug, ct);
        if (campaign is null) return NotFound();

        ViewData["Title"] = campaign.SeoTitle ?? campaign.Title;
        ViewData["Description"] = campaign.SeoDescription ?? campaign.ShortDescription ?? campaign.Tagline
            ?? $"Support the {campaign.Title} campaign run by Vedhanth Janseva Foundation.";
        ViewData["Canonical"] = $"/campaigns/{campaign.Slug}";
        ViewData["OgImage"] = campaign.CoverMedia is null ? null : ContentImages.MediaUrl(campaign.CoverMedia.RelativePath);
        ViewData["OgType"] = "article";
        ViewData.AddBreadcrumbs(_seo, new SeoBreadcrumb("Campaigns", "/campaigns"), new SeoBreadcrumb(campaign.Title, $"/campaigns/{campaign.Slug}"));
        ViewData.AddStructuredData( _seo.SerializeJsonLd(new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "WebPage",
            ["name"] = campaign.Title,
            ["description"] = campaign.ShortDescription ?? campaign.Tagline,
            ["url"] = _seo.AbsoluteUrl($"/campaigns/{campaign.Slug}"),
            ["isPartOf"] = new Dictionary<string, object?> { ["@id"] = _seo.BaseUrl + "/#website" },
            ["potentialAction"] = new Dictionary<string, object?>
            {
                ["@type"] = "DonateAction",
                ["name"] = $"Donate to {campaign.Title}",
                ["target"] = _seo.AbsoluteUrl("/donate")
            }
        }));

        return View(new CampaignDetailViewModel { Campaign = campaign, Form = new DonationFormModel { CampaignId = campaign.Id } });
    }
}

public class ActivitiesController : Controller
{
    private readonly IActivityService _activities;
    private readonly ISiteSeoService _seo;

    public ActivitiesController(IActivityService activities, ISiteSeoService seo)
    {
        _activities = activities;
        _seo = seo;
    }

    [Route("activities")]
    [OutputCache(PolicyName = "PublicContent")]
    public async Task<IActionResult> Index(int page = 1, CancellationToken ct = default)
    {
        ViewData["Title"] = "Welfare activities";
        ViewData["Description"] = $"Camps, drives and welfare activities across {_seo.ServiceArea} — healthcare camps, education support, elderly care and community outreach, shown in the order we publish them.";
        ViewData["Canonical"] = page > 1 ? $"/activities?page={page}" : "/activities";
        var result = await _activities.GetPublishedAsync(page, 9, ct);
        return View(new ActivityListViewModel { Activities = result });
    }

    [Route("activities/{slug}")]
    [OutputCache(PolicyName = "PublicContent")]
    public async Task<IActionResult> Details(string slug, CancellationToken ct)
    {
        var activity = await _activities.GetBySlugAsync(slug, ct);
        if (activity is null) return NotFound();

        var related = await _activities.GetRelatedAsync(activity, 3, ct);
        ViewData["Title"] = activity.SeoTitle ?? activity.Title;
        ViewData["Description"] = activity.SeoDescription ?? activity.Summary ?? activity.Tagline
            ?? $"A welfare activity delivered by Vedhanth Janseva Foundation in {activity.Location ?? "India"}.";
        ViewData["Canonical"] = $"/activities/{activity.Slug}";
        ViewData["OgImage"] = ContentImages.ForDrive(activity) ?? "/images/demo/child-welfare.jpg";
        ViewData["OgType"] = "article";
        ViewData.AddBreadcrumbs(_seo, new SeoBreadcrumb("Activities", "/activities"), new SeoBreadcrumb(activity.Title, $"/activities/{activity.Slug}"));
        ViewData.AddStructuredData( _seo.EventJsonLd(activity));

        return View(new ActivityDetailViewModel { Activity = activity, Related = related });
    }
}

public class GalleryController : Controller
{
    private static readonly GalleryItem[] DemoGallery =
    {
        new("/images/demo/child-welfare.jpg", "Children in a classroom setting", "Learning support", "Pixabay"),
        new("/images/demo/elderly-care.jpg", "Elderly person receiving care", "Elderly care visit", "Pixabay"),
        new("/images/demo/education.jpg", "Students studying together", "Study circle", "Pixabay"),
        new("/images/demo/healthcare.jpg", "Health consultation", "Health camp", "Pixabay"),
        new("/images/demo/shelter.jpg", "Volunteers planting a sapling", "Community drive", "Pixabay")
    };

    private readonly IContentService _content;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _env;

    public GalleryController(IContentService content, IConfiguration configuration, IWebHostEnvironment env)
    {
        _content = content;
        _configuration = configuration;
        _env = env;
    }

    [Route("gallery")]
    [OutputCache(PolicyName = "PublicContent")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["Title"] = "Gallery";
        ViewData["Description"] = "Photographs from our camps, classrooms and community visits, shared with the consent of the people shown.";
        ViewData["Canonical"] = "/gallery";
        var useDemo = _configuration.GetValue<bool>("Content:UseDemoContent") && !_env.IsProduction();
        var items = new List<GalleryItem>();

        if (useDemo)
        {
            items.AddRange(DemoGallery);
        }
        else
        {
            var services = await _content.GetServicesAsync(ct);
            foreach (var service in services.Services.Where(s => s.CoverMedia is not null))
            {
                items.Add(new GalleryItem(ContentImages.MediaUrl(service.CoverMedia!.RelativePath),
                    service.CoverMedia.AltText ?? service.Title, service.Title, service.CoverMedia.Credit));
            }
        }

        return View(new GalleryPageViewModel { Items = items });
    }
}

public class TransparencyController : Controller
{
    private readonly IContentService _content;

    public TransparencyController(IContentService content) => _content = content;

    [Route("transparency")]
    [OutputCache(PolicyName = "PublicContent")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["Title"] = "Transparency and certifications";
        ViewData["Description"] = "Registrations, audit summary and the reporting commitments that make our accounts and programme spending open to inspection.";
        ViewData["Canonical"] = "/transparency";
        return View(new TransparencyPageViewModel { Content = await _content.GetTransparencyAsync(ct) });
    }
}

public class ContactController : Controller
{
    private readonly IContentService _content;
    private readonly ISiteSeoService _seo;
    private readonly IInquiryService _inquiries;
    private readonly SubmissionRateLimiter _limiter;

    public ContactController(IContentService content, ISiteSeoService seo, IInquiryService inquiries, SubmissionRateLimiter limiter)
    {
        _content = content;
        _seo = seo;
        _inquiries = inquiries;
        _limiter = limiter;
    }

    [Route("contact")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["Title"] = "Contact and location";
        ViewData["Description"] = $"Office address, phone, email and opening hours for our {_seo.ServiceArea} office — reach the foundation for assistance, volunteering or a donation receipt.";
        ViewData["Canonical"] = "/contact";
        return View(new ContactPageViewModel { Content = await _content.GetContactAsync(ct) });
    }

    [HttpPost("contact/inquiry")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitInquiry(ContactPageViewModel pageModel, CancellationToken ct)
    {
        var org = await _content.GetContactAsync(ct);
        var input = pageModel.Inquiry ?? new InquiryInput();
        input.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        // The page model carries the whole contact page; validate only the inquiry fields through the service.
        ModelState.Clear();

        if (!_limiter.IsAllowed("inquiry:" + input.IpAddress))
        {
            ModelState.AddModelError("Inquiry.Message", "Too many inquiries from this connection. Please wait a while or call the office.");
            ViewData["Title"] = "Contact and location";
            ViewData["Canonical"] = "/contact";
            return View("Index", new ContactPageViewModel { Content = org, Inquiry = input });
        }

        var result = await _inquiries.SubmitAsync(input, ct);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
            {
                var key = error.Contains("email", StringComparison.OrdinalIgnoreCase) ? "Inquiry.Email"
                    : error.Contains("name", StringComparison.OrdinalIgnoreCase) ? "Inquiry.Name"
                    : error.Contains("phone", StringComparison.OrdinalIgnoreCase) ? "Inquiry.Phone"
                    : "Inquiry.Message";
                ModelState.AddModelError(key, error);
            }
            ViewData["Title"] = "Contact and location";
            ViewData["Description"] = $"Office address, phone, email and opening hours for our {_seo.ServiceArea} office — reach the foundation for assistance, volunteering or a donation receipt.";
            ViewData["Canonical"] = "/contact";
            ViewData["InquiryOpen"] = true;
            return View("Index", new ContactPageViewModel { Content = org, Inquiry = input });
        }

        ViewData["InquirySubmitted"] = true;
        ViewData["InquiryEmailed"] = result.Emailed;
        return View("Index", new ContactPageViewModel { Content = org });
    }
}

public class PoliciesController : Controller
{
    private static readonly Dictionary<string, PolicyPageViewModel> Policies = new(StringComparer.OrdinalIgnoreCase)
    {
        ["privacy"] = new PolicyPageViewModel
        {
            Slug = "privacy",
            Title = "Privacy policy",
            Summary = "How we collect, use and protect personal information submitted to the foundation.",
            Sections = new[]
            {
                "<h2>What we collect</h2><p>We collect only the information required to review a request for assistance or a volunteer application: name, contact details, location and the details you choose to share about your situation. Documents are collected only where needed to verify a request.</p>",
                "<h2>How we use it</h2><p>Information is used to assess eligibility, coordinate assistance, maintain case records and meet statutory obligations. We do not sell personal data and we do not share beneficiary information publicly.</p>",
                "<h2>Who can see it</h2><p>Access is limited to authorised coordinators and administrators under role-based permissions. Internal notes are never shown on public tracking pages.</p>",
                "<h2>Retention</h2><p>Case records are retained for the period required by law and by our auditing obligations, then securely destroyed.</p>",
                "<h2>Your choices</h2><p>You may ask us to correct or delete your information by writing to the office. Requests that conflict with statutory retention will be explained in writing.</p>"
            }
        },
        ["terms"] = new PolicyPageViewModel
        {
            Slug = "terms",
            Title = "Terms and conditions",
            Summary = "The terms that apply to using this website and its services.",
            Sections = new[]
            {
                "<h2>Use of this website</h2><p>This website provides information about the foundation's programmes and a channel to request assistance, volunteer or donate. Content is provided in good faith and may be updated without notice.</p>",
                "<h2>Requests for assistance</h2><p>Submitting a request does not guarantee assistance. Every request is reviewed against published criteria and available resources, and decisions are communicated through the tracking page or by phone.</p>",
                "<h2>Donations</h2><p>Donations are used for the purpose described at the time of donation. Where a campaign is oversubscribed, funds are applied to closely related welfare work with the donor informed.</p>",
                "<h2>Third-party links</h2><p>External links are provided for convenience; we are not responsible for third-party content.</p>"
            }
        },
        ["donation-refund"] = new PolicyPageViewModel
        {
            Slug = "donation-refund",
            Title = "Donation and refund policy",
            Summary = "How donations are received, receipted and, exceptionally, refunded.",
            Sections = new[]
            {
                "<h2>Receiving donations</h2><p>Donations may be made by bank transfer or through approved payment partners. A receipt is issued for every confirmed donation; 80G receipts are issued where the donor provides a valid PAN.</p>",
                "<h2>Refunds</h2><p>Donations are generally non-refundable once receipted. A refund may be considered where a payment was made in error, was duplicated, or where a campaign is cancelled before any expenditure. Requests must be made in writing within 30 days of the donation.</p>",
                "<h2>Corrections</h2><p>Incorrect receipts are corrected by issuing a replacement and voiding the original; records are never edited in place.</p>",
                "<h2>Contact</h2><p>Write to the office with the receipt number and the reason for the request.</p>"
            }
        }
    };

    [Route("policies/{slug}")]
    [OutputCache(PolicyName = "PublicContent")]
    public IActionResult Index(string slug)
    {
        if (!Policies.TryGetValue(slug, out var policy)) return NotFound();
        ViewData["Title"] = policy.Title;
        ViewData["Description"] = policy.Summary;
        ViewData["Canonical"] = $"/policies/{policy.Slug}";
        return View(policy);
    }
}
