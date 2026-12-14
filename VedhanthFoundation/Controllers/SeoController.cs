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

    public SeoController(IContentService content, ICampaignService campaigns, IActivityService activities,
        ISiteSeoService seo)
    {
        _content = content;
        _campaigns = campaigns;
        _activities = activities;
        _seo = seo;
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

    private static DateTime? LastTouched(BaseEntity entity) =>
        entity.UpdatedAtUtc ?? entity.CreatedAtUtc;
}
