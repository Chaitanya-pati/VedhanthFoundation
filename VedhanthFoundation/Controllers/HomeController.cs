using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using VedhanthFoundation.Models;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.Services.Seo;
using VedhanthFoundation.ViewModels;

namespace VedhanthFoundation.Controllers;

public class HomeController : Controller
{
    private readonly IContentService _content;
    private readonly ICampaignService _campaigns;
    private readonly IActivityService _activities;
    private readonly ISiteSeoService _seo;

    public HomeController(IContentService content, ICampaignService campaigns, IActivityService activities,
        ISiteSeoService seo)
    {
        _content = content;
        _campaigns = campaigns;
        _activities = activities;
        _seo = seo;
    }

    [OutputCache(PolicyName = "PublicContent")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var content = await _content.GetHomeAsync(ct);
        var model = new HomePageViewModel
        {
            Content = content,
            Campaigns = await _campaigns.GetFeaturedAsync(3, ct),
            Activities = await _activities.GetRecentAsync(2, ct)
        };

        ViewData["Title"] = "Care, dignity and opportunity";
        ViewData["Description"] =
            $"Vedhanth Janseva Foundation is a charitable foundation in {_seo.ServiceArea} supporting elderly people, children and students through healthcare camps, education support, nutrition, shelter and emergency relief.";
        ViewData["OgImage"] = content.Hero?.BackgroundMedia is null
            ? "/images/demo/child-welfare.jpg"
            : VedhanthFoundation.Helpers.ContentImages.MediaUrl(content.Hero.BackgroundMedia.RelativePath);
        ViewData["Canonical"] = "/";
        ViewData["StructuredData"] = new List<string>
        {
            _seo.OrganizationJsonLd(content.Organization),
            _seo.SerializeJsonLd(new Dictionary<string, object?>
            {
                ["@context"] = "https://schema.org",
                ["@type"] = "WebPage",
                ["@id"] = _seo.AbsoluteUrl("/") + "#webpage",
                ["url"] = _seo.AbsoluteUrl("/"),
                ["name"] = "Vedhanth Janseva Foundation",
                ["isPartOf"] = new Dictionary<string, object?> { ["@id"] = _seo.BaseUrl + "/#website" },
                ["about"] = new Dictionary<string, object?> { ["@id"] = _seo.BaseUrl + "/#organization" },
                ["inLanguage"] = "en-IN"
            })
        };

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        Response.StatusCode = 500;
        ViewData["Title"] = "Something went wrong";
        ViewData["Robots"] = "noindex, nofollow";
        return View(new ErrorViewModel
        {
            RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }

    [Route("status/{code:int}")]
    public IActionResult Status(int code)
    {
        if (code is < 400 or > 599) code = 500;

        Response.StatusCode = code;
        ViewData["StatusCode"] = code;
        ViewData["Robots"] = "noindex, nofollow";
        ViewData["Description"] = "The page you asked for could not be shown.";

        return code switch
        {
            404 => View("NotFound"),
            403 => View("Forbidden"),
            _ => View("Status")
        };
    }
}
