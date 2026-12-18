using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using VedhanthFoundation.Helpers;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Services.Seo;

public sealed class SiteSeoOptions
{
    public const string SectionName = "Seo";

    /// <summary>Public origin, for example https://www.example.org. Falls back to the current request.</summary>
    public string? SiteUrl { get; set; }
    public string SiteName { get; set; } = "Vedhanth Janseva Foundation";
    public string? DefaultDescription { get; set; }
    public string? DefaultImage { get; set; }
    public string? TwitterHandle { get; set; }
    public string? Logo { get; set; }

    /// <summary>City the foundation is based in, used naturally in page descriptions.</summary>
    public string? Locality { get; set; }

    /// <summary>State or region that pairs with the locality.</summary>
    public string? Region { get; set; }

    /// <summary>Optional Google Search Console verification token.</summary>
    public string? GoogleSiteVerification { get; set; }

    /// <summary>Optional Bing Webmaster Tools verification token.</summary>
    public string? BingSiteVerification { get; set; }

    /// <summary>Opt-in to the non-ranking /llms.txt summary route.</summary>
    public bool EnableLlmsTxt { get; set; }

    /// <summary>Optional IndexNow key; when set, the key verification file is served at /{key}.txt.</summary>
    public string? IndexNowKey { get; set; }
}

public sealed record SeoBreadcrumb(string Name, string Path);

public sealed record SeoUrl(string Path, DateTime? LastModified, string ChangeFrequency, double Priority);

public interface ISiteSeoService
{
    string SiteName { get; }
    string ServiceArea { get; }
    string BaseUrl { get; }
    string DefaultImageUrl { get; }
    string AbsoluteUrl(string? path);
    string CanonicalUrl(string? path = null);
    string SerializeJsonLd(object value);
    string OrganizationJsonLd(OrganizationProfile? organization);
    string WebSiteJsonLd();
    string BreadcrumbJsonLd(IEnumerable<SeoBreadcrumb> breadcrumbs);
    string EventJsonLd(WelfareDrive drive);
    IReadOnlyList<SeoUrl> StaticPages();
}

public sealed class SiteSeoService : ISiteSeoService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly SiteSeoOptions _options;
    private readonly IHttpContextAccessor _http;

    public SiteSeoService(IOptions<SiteSeoOptions> options, IHttpContextAccessor http)
    {
        _options = options.Value;
        _http = http;
    }

    public string SiteName => _options.SiteName;

    public string ServiceArea
    {
        get
        {
            var parts = new[] { _options.Locality, _options.Region }
                .Where(part => !string.IsNullOrWhiteSpace(part));
            var area = string.Join(", ", parts);
            return string.IsNullOrWhiteSpace(area) ? "India" : area;
        }
    }

    public string BaseUrl
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(_options.SiteUrl))
            {
                return _options.SiteUrl.TrimEnd('/');
            }

            var request = _http.HttpContext?.Request;
            if (request is null) return string.Empty;

            var host = request.Host.Host;
            if (!IsPublicHost(host)) return string.Empty;
            return $"{request.Scheme}://{request.Host.Value}".TrimEnd('/');
        }
    }

    private static bool IsPublicHost(string? host)
    {
        if (string.IsNullOrWhiteSpace(host)) return false;
        var value = host.Trim().Trim('[', ']').ToLowerInvariant();
        if (value is "localhost" or "0.0.0.0" or "::1") return false;
        if (value.EndsWith(".localhost") || value.EndsWith(".local") ||
            value.EndsWith(".internal") || value.EndsWith(".test")) return false;
        if (value.StartsWith("127.") || value.StartsWith("10.") || value.StartsWith("192.168.")) return false;
        if (value.StartsWith("172."))
        {
            var parts = value.Split('.');
            if (parts.Length > 1 && int.TryParse(parts[1], out var second) && second is >= 16 and <= 31)
            {
                return false;
            }
        }

        return true;
    }

    public string DefaultImageUrl => AbsoluteUrl(_options.DefaultImage ?? "/images/site/community-shelter-volunteers.jpg")!;

    public string AbsoluteUrl(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return BaseUrl + "/";

        var value = path.Trim();
        if (value.StartsWith("//")) value = "/" + value.TrimStart('/');
        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        if (!value.StartsWith('/')) value = "/" + value;
        return BaseUrl + value;
    }

    public string CanonicalUrl(string? path = null)
    {
        var value = string.IsNullOrWhiteSpace(path) ? _http.HttpContext?.Request.Path.Value : path;
        if (string.IsNullOrWhiteSpace(value)) return AbsoluteUrl("/");

        value = value.Trim();
        if (value.StartsWith("//", StringComparison.Ordinal)) value = "https:" + value;

        if (Uri.TryCreate(value, UriKind.Absolute, out var absolute) &&
            (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
        {
            value = absolute.AbsolutePath;
        }

        var queryIndex = value.IndexOfAny(new[] { '?', '#' });
        if (queryIndex >= 0) value = value[..queryIndex];

        if (value.Length > 1) value = value.TrimEnd('/');
        if (value.Length == 0) value = "/";

        return AbsoluteUrl(value);
    }

    public string SerializeJsonLd(object value)
    {
        var node = JsonSerializer.SerializeToNode(value, JsonOptions);
        PruneNulls(node);
        return node?.ToJsonString(JsonOptions) ?? "{}";
    }

    private static void PruneNulls(JsonNode? node)
    {
        if (node is JsonObject obj)
        {
            foreach (var key in obj.Where(pair => pair.Value is null).Select(pair => pair.Key).ToList())
            {
                obj.Remove(key);
            }

            foreach (var child in obj) PruneNulls(child.Value);
        }
        else if (node is JsonArray array)
        {
            for (var i = array.Count - 1; i >= 0; i--)
            {
                if (array[i] is null) array.RemoveAt(i);
                else PruneNulls(array[i]);
            }
        }
    }

    public string OrganizationJsonLd(OrganizationProfile? organization)
    {
        var name = organization?.DisplayName ?? organization?.LegalName ?? SiteName;
        Address(organization, out var street, out var city, out var state, out var postalCode, out var country);

        var contact = new Dictionary<string, object?>
        {
            ["@type"] = "ContactPoint",
            ["contactType"] = "customer support",
            ["telephone"] = organization?.PrimaryPhone,
            ["email"] = organization?.PublicEmail,
            ["areaServed"] = "IN",
            ["availableLanguage"] = new[] { "en", "hi", "te" }
        };

        var organizationJson = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "NGO",
            ["@id"] = BaseUrl + "/#organization",
            ["name"] = name,
            ["alternateName"] = organization?.LegalName,
            ["url"] = BaseUrl + "/",
            ["logo"] = AbsoluteUrl(_options.Logo ?? "/favicon.svg"),
            ["description"] = organization?.AboutSummary ?? _options.DefaultDescription,
            ["foundingDate"] = organization?.FoundedNote,
            ["email"] = organization?.PublicEmail,
            ["telephone"] = organization?.PrimaryPhone,
            ["address"] = street is null && city is null && state is null
                ? null
                : new Dictionary<string, object?>
                {
                    ["@type"] = "PostalAddress",
                    ["streetAddress"] = street,
                    ["addressLocality"] = city,
                    ["addressRegion"] = state,
                    ["postalCode"] = postalCode,
                    ["addressCountry"] = country ?? "IN"
                },
            ["contactPoint"] = organization?.PrimaryPhone is null && organization?.PublicEmail is null ? null : contact,
            ["areaServed"] = new Dictionary<string, object?>
            {
                ["@type"] = "Country",
                ["name"] = "India"
            }
        };

        return SerializeJsonLd(organizationJson);
    }

    public string WebSiteJsonLd() => SerializeJsonLd(new Dictionary<string, object?>
    {
        ["@context"] = "https://schema.org",
        ["@type"] = "WebSite",
        ["@id"] = BaseUrl + "/#website",
        ["name"] = SiteName,
        ["url"] = BaseUrl + "/",
        ["inLanguage"] = "en-IN",
        ["publisher"] = new Dictionary<string, object?> { ["@id"] = BaseUrl + "/#organization" }
    });

    public string BreadcrumbJsonLd(IEnumerable<SeoBreadcrumb> breadcrumbs)
    {
        var items = breadcrumbs.ToList();
        var elements = new List<object>
        {
            new Dictionary<string, object?>
            {
                ["@type"] = "ListItem",
                ["position"] = 1,
                ["name"] = "Home",
                ["item"] = AbsoluteUrl("/")
            }
        };

        var position = 2;
        foreach (var crumb in items)
        {
            elements.Add(new Dictionary<string, object?>
            {
                ["@type"] = "ListItem",
                ["position"] = position++,
                ["name"] = crumb.Name,
                ["item"] = AbsoluteUrl(crumb.Path)
            });
        }

        return SerializeJsonLd(new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "BreadcrumbList",
            ["itemListElement"] = elements
        });
    }

    public string EventJsonLd(WelfareDrive drive)
    {
        var status = drive.DriveState switch
        {
            DriveStatus.Completed => "https://schema.org/EventCompleted",
            DriveStatus.Archived => "https://schema.org/EventCompleted",
            DriveStatus.InProgress => "https://schema.org/EventScheduled",
            _ => "https://schema.org/EventScheduled"
        };

        var payload = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Event",
            ["name"] = drive.Title,
            ["description"] = drive.Summary ?? drive.Tagline,
            ["url"] = AbsoluteUrl($"/activities/{drive.Slug}"),
            ["startDate"] = drive.StartedAtUtc?.ToString("yyyy-MM-dd"),
            ["endDate"] = (drive.EndsAtUtc ?? drive.CompletedAtUtc)?.ToString("yyyy-MM-dd"),
            ["eventStatus"] = status,
            ["eventAttendanceMode"] = "https://schema.org/OfflineEventAttendanceMode",
            ["image"] = ContentImages.ForDrive(drive),
            ["location"] = new Dictionary<string, object?>
            {
                ["@type"] = "Place",
                ["name"] = drive.Location ?? "India",
                ["address"] = drive.Location ?? "India"
            },
            ["organizer"] = new Dictionary<string, object?>
            {
                ["@type"] = "NGO",
                ["name"] = SiteName,
                ["url"] = BaseUrl + "/"
            }
        };

        return SerializeJsonLd(payload);
    }

    public IReadOnlyList<SeoUrl> StaticPages() => new List<SeoUrl>
    {
        new("/", null, "weekly", 1.0),
        new("/about", null, "monthly", 0.7),
        new("/about/mission", null, "yearly", 0.6),
        new("/about/trustees", null, "yearly", 0.6),
        new("/our-work", null, "monthly", 0.8),
        new("/campaigns", null, "weekly", 0.8),
        new("/activities", null, "weekly", 0.9),
        new("/gallery", null, "monthly", 0.6),
        new("/transparency", null, "monthly", 0.7),
        new("/contact", null, "yearly", 0.7),
        new("/volunteer", null, "monthly", 0.6),
        new("/donate", null, "monthly", 0.8),
        new("/request-help", null, "yearly", 0.5),
        new("/policies/privacy", null, "yearly", 0.4),
        new("/policies/terms", null, "yearly", 0.4),
        new("/policies/donation-refund", null, "yearly", 0.4)
    };

    private static void Address(OrganizationProfile? organization, out string? street, out string? city,
        out string? state, out string? postalCode, out string? country)
    {
        street = string.Join(", ", new[] { organization?.AddressLine1, organization?.AddressLine2 }
            .Where(part => !string.IsNullOrWhiteSpace(part)));
        if (street.Length == 0) street = null;
        city = organization?.City;
        state = organization?.State;
        postalCode = organization?.PostalCode;
        country = organization?.Country;
    }
}
