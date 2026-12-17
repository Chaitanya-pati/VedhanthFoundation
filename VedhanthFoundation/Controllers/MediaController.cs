using Microsoft.AspNetCore.Mvc;
using VedhanthFoundation.Services;

namespace VedhanthFoundation.Controllers;

/// <summary>
/// Serves R2-stored media on the site's own origin. The S3 API host is private, so
/// "/media/&lt;key&gt;" reads the object with a signed GET and streams it to the browser.
/// </summary>
[Route("media")]
public sealed class MediaController : Controller
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".webp", ".jpg", ".jpeg", ".png", ".gif", ".avif"
    };

    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".webp"] = "image/webp",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".gif"] = "image/gif",
        [".avif"] = "image/avif"
    };

    private readonly IR2StorageService _r2;
    private readonly ILogger<MediaController> _logger;

    public MediaController(IR2StorageService r2, ILogger<MediaController> logger)
    {
        _r2 = r2;
        _logger = logger;
    }

    [HttpGet("{**key}")]
    [ResponseCache(Duration = 31536000, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Get(string? key, CancellationToken ct)
    {
        var normalized = R2StorageService.NormalizeRelativeKey(key);
        if (!IsAllowedKey(normalized))
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return new EmptyResult();
        }

        if (!_r2.IsConfigured)
        {
            // Local development without R2: serve the site's own file if one exists.
            var local = Path.Combine(AppContext.BaseDirectory, "wwwroot", normalized.Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(local)) return PhysicalFile(local, ContentTypes[Path.GetExtension(normalized)]);
            return NotFound();
        }

        var obj = await _r2.GetObjectAsync(normalized, ct);
        if (obj is null) return NotFound();

        var contentType = obj.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
            ? obj.ContentType
            : ContentTypes[Path.GetExtension(normalized)];

        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        return File(obj.Content, contentType);
    }

    private static bool IsAllowedKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return false;
        var segments = key.Split('/');
        if (segments.Any(s => s.Length == 0 || s is "." or "..")) return false;
        // Any uploaded image key is served, regardless of which folder it was stored under.
        return AllowedExtensions.Contains(Path.GetExtension(key));
    }
}
