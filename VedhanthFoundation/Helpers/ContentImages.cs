using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Services;

namespace VedhanthFoundation.Helpers;

/// <summary>
/// Maps content to an image source. Database media wins; the development demo set is
/// used only while sample content is enabled.
/// </summary>
public static class ContentImages
{
    private static string? _r2PublicBaseUrl;
    private static string? _r2FolderPrefix = "uploads/";
    private static bool _r2ProxyEnabled;

    /// <summary>
    /// Set once at startup from configuration ("R2:Folder" and, when the bucket is served
    /// publicly, "R2:PublicBaseUrl" or a public endpoint). Public hosts link to "BaseUrl/&lt;key&gt;".
    /// When no public host is configured but R2 storage is, image URLs point at the app's
    /// same-origin "/media/&lt;key&gt;" proxy, which reads the object from R2 with a signed GET.
    /// Everything else keeps serving from the site's own files.
    /// </summary>
    public static void Configure(string? r2PublicBaseUrl, string? r2Folder = null, bool proxyR2 = false)
    {
        _r2PublicBaseUrl = string.IsNullOrWhiteSpace(r2PublicBaseUrl) ? null : r2PublicBaseUrl.Trim().TrimEnd('/');
        var folder = (r2Folder ?? string.Empty).Trim().Trim('/');
        _r2FolderPrefix = folder.Length == 0 ? null : folder + "/";
        _r2ProxyEnabled = proxyR2;
    }

    /// <summary>Turns a stored object key (MediaAsset.RelativePath) into a browser URL.</summary>
    public static string MediaUrl(string? relativePath)
    {
        var raw = (relativePath ?? string.Empty).Trim();
        if (raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return raw;
        var key = R2StorageService.NormalizeRelativeKey(relativePath);
        if (IsR2Key(key))
        {
            if (_r2PublicBaseUrl is not null)
                return $"{_r2PublicBaseUrl}/{key}";
            if (_r2ProxyEnabled)
                return "/media/" + string.Join("/", key.Split('/').Select(Uri.EscapeDataString));
        }
        return "/" + key;
    }

    private static bool IsR2Key(string key)
    {
        if (key.Length == 0) return false;
        if (_r2FolderPrefix is not null && key.StartsWith(_r2FolderPrefix, StringComparison.OrdinalIgnoreCase))
            return key.Length > _r2FolderPrefix.Length;
        if (_r2PublicBaseUrl is null && !_r2ProxyEnabled) return false;
        // R2 display is active: anything outside the site's own static images folder is an
        // R2 object, even if it was uploaded under an older folder setting.
        return !key.StartsWith("images/", StringComparison.OrdinalIgnoreCase);
    }
    private static readonly Dictionary<string, string> DemoServiceImages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["elderly-care"] = "/images/site/elderly-care-support.jpg",
        ["child-welfare"] = "/images/site/community-shelter-volunteers.jpg",
        ["student-education"] = "/images/site/education-classroom.jpg",
        ["healthcare"] = "/images/site/elderly-care-support.jpg",
        ["shelter-rehabilitation"] = "/images/site/community-shelter-volunteers.jpg"
    };

    private static readonly string[] CampaignFallback =
    {
        "/images/site/community-shelter-volunteers.jpg",
        "/images/site/education-classroom.jpg",
        "/images/site/elderly-care-support.jpg"
    };

    private static readonly Dictionary<string, (int Width, int Height)> DemoDimensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/images/site/education-classroom.jpg"] = (1920, 1280),
        ["/images/site/elderly-care-support.jpg"] = (6000, 4000),
        ["/images/site/community-shelter-volunteers.jpg"] = (4928, 3264)
    };

    private static readonly Dictionary<string, string> DemoWebp = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Renders a responsive picture: a WebP srcset for the demo set, a lazy or eager image
    /// otherwise, dimensions to reserve layout space and async decoding.
    /// </summary>
    public static IHtmlContent Picture(string src, string alt, string? cssClass = null, bool eager = false,
        string? sizes = "(max-width: 720px) 100vw, 50vw")
    {
        var encodedAlt = HtmlEncoder.Default.Encode(alt ?? string.Empty);
        var encodedSrc = HtmlEncoder.Default.Encode(src ?? string.Empty);
        var classAttribute = string.IsNullOrWhiteSpace(cssClass)
            ? string.Empty
            : $" class=\"{HtmlEncoder.Default.Encode(cssClass)}\"";

        var loading = eager ? "eager" : "lazy";
        var priority = eager ? " fetchpriority=\"high\"" : string.Empty;
        var dimensions = DemoDimensions.TryGetValue(src ?? string.Empty, out var size)
            ? $" width=\"{size.Width}\" height=\"{size.Height}\""
            : string.Empty;
        var sizesAttribute = string.IsNullOrWhiteSpace(sizes) || DemoWebp.ContainsKey(src ?? string.Empty)
            ? string.Empty
            : $" sizes=\"{HtmlEncoder.Default.Encode(sizes)}\"";

        if (DemoWebp.TryGetValue(src ?? string.Empty, out var basePath))
        {
            var srcSet = $"{basePath}-480.webp 480w, {basePath}-960.webp 960w, {basePath}.webp 1280w";
            var sizesForSet = string.IsNullOrWhiteSpace(sizes) ? string.Empty : $" sizes=\"{HtmlEncoder.Default.Encode(sizes)}\"";
            return new HtmlString(
                $"<picture><source type=\"image/webp\" srcset=\"{srcSet}\"{sizesForSet}>" +
                $"<img src=\"{encodedSrc}\" alt=\"{encodedAlt}\"{dimensions}{classAttribute} loading=\"{loading}\" decoding=\"async\"{priority}></picture>");
        }

        return new HtmlString(
            $"<img src=\"{encodedSrc}\" alt=\"{encodedAlt}\"{dimensions}{classAttribute} loading=\"{loading}\" decoding=\"async\"{priority}{sizesAttribute}>");
    }

    public static string ForService(WelfareService service)
    {
        if (service.CoverMedia is not null)
        {
            return MediaUrl(service.CoverMedia.RelativePath);
        }

        return service.Slug is not null && DemoServiceImages.TryGetValue(service.Slug, out var path)
            ? path
            : "/images/site/community-shelter-volunteers.jpg";
    }

    public static string AltForService(WelfareService service) =>
        service.CoverMedia?.AltText ?? service.Title;

    public static string Url(MediaAsset asset) => MediaUrl(asset.RelativePath);

    public static string ForCampaign(FundraisingCampaign campaign, int index = 0)
    {
        if (campaign.CoverMedia is not null)
        {
            return MediaUrl(campaign.CoverMedia.RelativePath);
        }

        return CampaignFallback[Math.Abs(index) % CampaignFallback.Length];
    }

    public static string ForDrive(WelfareDrive drive, int index = 0)
    {
        if (drive.CoverMedia is not null)
        {
            return MediaUrl(drive.CoverMedia.RelativePath);
        }

        return CampaignFallback[Math.Abs(index + 1) % CampaignFallback.Length];
    }

    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "VJF";
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1) return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
        return string.Concat(parts[0][0], parts[^1][0]).ToUpperInvariant();
    }

    public static string Money(decimal amount) => "INR " + amount.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("en-IN"));
}

public static class DateDisplay
{
    private static readonly TimeZoneInfo IndiaZone = ResolveIndiaZone();

    private static TimeZoneInfo ResolveIndiaZone()
    {
        foreach (var id in new[] { "Asia/Kolkata", "India Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { }
        }
        return TimeZoneInfo.Utc;
    }

    public static string ToIst(DateTime? utc, string format = "dd MMM yyyy") =>
        utc is null ? "—" : TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc), IndiaZone).ToString(format);

    public static string ToIst(DateTime utc, string format = "dd MMM yyyy") => ToIst((DateTime?)utc, format);
}
