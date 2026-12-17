using System.Text;
using System.Xml;
using Microsoft.AspNetCore.Mvc;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.Services.Seo;

namespace VedhanthFoundation.Controllers;

public class SeoController : Controller
{
    private readonly IContentService _content;
    private readonly ICampaignService _campaigns;
    private readonly IActivityService _activities;
    private readonly ISiteSeoService _seo;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public SeoController(IContentService content, ICampaignService campaigns, IActivityService activities,
        ISiteSeoService seo, IConfiguration configuration, IWebHostEnvironment environment)
    {
        _content = content;
        _campaigns = campaigns;
        _activities = activities;
        _seo = seo;
        _configuration = configuration;
        _environment = environment;
    }

    [HttpGet("/sitemap.xml")]
    [ResponseCache(Duration = 900, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Sitemap(CancellationToken ct)
    {
        var entries = new List<SeoUrl>(_seo.StaticPages());

        var services = await _content.GetServicesAsync(ct);
        entries.AddRange(services.Services
            .Where(service => service.Slug is { Length: > 0 })
            .Select(service => new SeoUrl($"/our-work/{service.Slug}", LastTouched(service), "monthly", 0.7)));

        var campaigns = await _campaigns.GetPublishedAsync(1, 500, ct);
        entries.AddRange(campaigns.Items
            .Where(campaign => campaign.Slug is { Length: > 0 })
            .Select(campaign => new SeoUrl($"/campaigns/{campaign.Slug}", LastTouched(campaign), "weekly", 0.7)));

        var activities = await _activities.GetPublishedAsync(1, 500, ct);
        entries.AddRange(activities.Items
            .Where(activity => activity.Slug is { Length: > 0 })
            .Select(activity => new SeoUrl($"/activities/{activity.Slug}", LastTouched(activity), "weekly", 0.8)));

        var builder = new StringBuilder();
        var settings = new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false), Async = true };

        await using (var writer = XmlWriter.Create(builder, settings))
        {
            await writer.WriteStartDocumentAsync();
            await writer.WriteStartElementAsync(null, "urlset", "http://www.sitemaps.org/schemas/sitemap/0.9");

            foreach (var entry in entries.DistinctBy(entry => entry.Path))
            {
                await writer.WriteStartElementAsync(null, "url", null);
                await writer.WriteElementStringAsync(null, "loc", null, _seo.AbsoluteUrl(entry.Path));
                if (entry.LastModified is { } lastModified)
                {
                    await writer.WriteElementStringAsync(null, "lastmod", null, lastModified.ToString("yyyy-MM-dd"));
                }
                await writer.WriteElementStringAsync(null, "changefreq", null, entry.ChangeFrequency);
                await writer.WriteElementStringAsync(null, "priority", null, entry.Priority.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
                await writer.WriteEndElementAsync();
            }

            await writer.WriteEndElementAsync();
            await writer.WriteEndDocumentAsync();
        }

        return Content(builder.ToString(), "application/xml", Encoding.UTF8);
    }

    [HttpGet("/robots.txt")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
    public IActionResult Robots()
    {
        if (!SeoIndexPolicy.AllowIndexing(_environment.EnvironmentName, _configuration))
        {
            return Content("User-agent: *\nDisallow: /\n", "text/plain", Encoding.UTF8);
        }

        var builder = new StringBuilder();
        builder.AppendLine("User-agent: *");
        builder.AppendLine("Allow: /");
        builder.AppendLine("Disallow: /admin");
        builder.AppendLine("Disallow: /admin/");
        builder.AppendLine("Disallow: /track");
        builder.AppendLine("Disallow: /request-help/received");
        builder.AppendLine("Disallow: /home/status");
        builder.AppendLine("Disallow: /status/");
        builder.AppendLine("Disallow: /health");
        builder.AppendLine("Disallow: /donate/thanks");
        builder.AppendLine("Disallow: /volunteer/thanks");
        builder.AppendLine("Disallow: /*?s=");
        builder.AppendLine();
        builder.AppendLine($"Sitemap: {_seo.AbsoluteUrl("/sitemap.xml")}");
        builder.AppendLine($"Host: {_seo.BaseUrl}");

        return Content(builder.ToString(), "text/plain", Encoding.UTF8);
    }

    [HttpGet("/llms.txt")]
    public async Task<IActionResult> LlmsTxt(CancellationToken ct)
    {
        if (!_configuration.GetValue<bool>("Seo:EnableLlmsTxt")) return NotFound();

        var builder = new StringBuilder();
        builder.AppendLine($"# {_seo.SiteName}");
        builder.AppendLine();
        builder.AppendLine("> Vedhanth Janseva Foundation is a non-profit based in Belagavi, Karnataka, India, providing care for elderly persons, children, education support, healthcare assistance, shelter support and community welfare.");
        builder.AppendLine();
        builder.AppendLine("## Key pages");
        foreach (var page in _seo.StaticPages())
        {
            builder.AppendLine($"- [{page.Path}]({_seo.AbsoluteUrl(page.Path)})");
        }

        var services = await _content.GetServicesAsync(ct);
        var publishedServices = services.Services.Where(service => service.Slug is { Length: > 0 }).ToList();
        if (publishedServices.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("## Services");
            foreach (var service in publishedServices)
            {
                builder.AppendLine($"- [{service.Title}]({_seo.AbsoluteUrl($"/our-work/{service.Slug}")})");
            }
        }

        var campaigns = await _campaigns.GetPublishedAsync(1, 500, ct);
        var publishedCampaigns = campaigns.Items.Where(campaign => campaign.Slug is { Length: > 0 }).ToList();
        if (publishedCampaigns.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("## Campaigns");
            foreach (var campaign in publishedCampaigns)
            {
                builder.AppendLine($"- [{campaign.Title}]({_seo.AbsoluteUrl($"/campaigns/{campaign.Slug}")})");
            }
        }

        var activities = await _activities.GetPublishedAsync(1, 500, ct);
        var publishedActivities = activities.Items.Where(activity => activity.Slug is { Length: > 0 }).ToList();
        if (publishedActivities.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("## Activities");
            foreach (var activity in publishedActivities)
            {
                builder.AppendLine($"- [{activity.Title}]({_seo.AbsoluteUrl($"/activities/{activity.Slug}")})");
            }
        }

        return Content(builder.ToString(), "text/plain", Encoding.UTF8);
    }

    [HttpGet("/{key}.txt")]
    public IActionResult IndexNowKey(string key)
    {
        var configured = _configuration["Seo:IndexNowKey"];
        if (string.IsNullOrWhiteSpace(configured) || !string.Equals(key, configured, StringComparison.Ordinal))
        {
            return NotFound();
        }

        return Content(configured, "text/plain", Encoding.UTF8);
    }

    private static DateTime? LastTouched(BaseEntity entity) =>
        entity.UpdatedAtUtc ?? entity.CreatedAtUtc;
}
