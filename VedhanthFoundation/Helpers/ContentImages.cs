using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using VedhanthFoundation.Models.Entities;

namespace VedhanthFoundation.Helpers;

/// <summary>
/// Maps content to an image source. Database media wins; the development demo set is
/// used only while sample content is enabled.
/// </summary>
public static class ContentImages
{
    private static readonly Dictionary<string, string> DemoServiceImages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["elderly-care"] = "/images/demo/elderly-care.jpg",
        ["child-welfare"] = "/images/demo/child-welfare.jpg",
        ["student-education"] = "/images/demo/education.jpg",
        ["healthcare"] = "/images/demo/healthcare.jpg",
        ["shelter-rehabilitation"] = "/images/demo/shelter.jpg"
    };

    private static readonly string[] CampaignFallback =
    {
        "/images/demo/shelter.jpg", "/images/demo/child-welfare.jpg", "/images/demo/education.jpg"
    };

    private static readonly Dictionary<string, (int Width, int Height)> DemoDimensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/images/demo/child-welfare.jpg"] = (1280, 853),
        ["/images/demo/education.jpg"] = (1280, 961),
        ["/images/demo/elderly-care.jpg"] = (1280, 868),
        ["/images/demo/healthcare.jpg"] = (1280, 854),
        ["/images/demo/shelter.jpg"] = (1280, 512)
    };

    private static readonly Dictionary<string, string> DemoWebp = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/images/demo/child-welfare.jpg"] = "/images/demo/child-welfare",
        ["/images/demo/education.jpg"] = "/images/demo/education",
        ["/images/demo/elderly-care.jpg"] = "/images/demo/elderly-care",
        ["/images/demo/healthcare.jpg"] = "/images/demo/healthcare",
        ["/images/demo/shelter.jpg"] = "/images/demo/shelter"
    };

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
            return "/" + service.CoverMedia.RelativePath.TrimStart('/');
        }

        return service.Slug is not null && DemoServiceImages.TryGetValue(service.Slug, out var path)
            ? path
            : "/images/demo/child-welfare.jpg";
    }

    public static string AltForService(WelfareService service) =>
        service.CoverMedia?.AltText ?? service.Title;

    public static string ForCampaign(FundraisingCampaign campaign, int index = 0)
    {
        if (campaign.CoverMedia is not null)
        {
            return "/" + campaign.CoverMedia.RelativePath.TrimStart('/');
        }

        return CampaignFallback[Math.Abs(index) % CampaignFallback.Length];
    }

    public static string ForDrive(WelfareDrive drive, int index = 0)
    {
        if (drive.CoverMedia is not null)
        {
            return "/" + drive.CoverMedia.RelativePath.TrimStart('/');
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
