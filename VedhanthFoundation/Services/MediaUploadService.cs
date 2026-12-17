using ImageMagick;
using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.Services;

public sealed class MediaUploadService : IMediaUploadService
{
    public const long MaxBytes = 15 * 1024 * 1024;
    public const int MaxDimension = 1920;
    public const int WebpQuality = 80;

    private static readonly Dictionary<string, string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".gif"] = "image/gif"
    };

    private readonly ApplicationDbContext _db;
    private readonly IR2StorageService _storage;
    private readonly ILogger<MediaUploadService> _logger;

    public MediaUploadService(ApplicationDbContext db, IR2StorageService storage, ILogger<MediaUploadService> logger)
    {
        _db = db;
        _storage = storage;
        _logger = logger;
    }

    private sealed record PreparedImage(byte[] Bytes, string Extension, string MimeType, int? Width, int? Height, bool Compressed, string? Note);

    public async Task<MediaUploadResult> SaveImageAsync(IFormFile? file, string? title, string? altText, CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
            return MediaUploadResult.Fail("Choose an image file to upload.");
        if (file.Length > MaxBytes)
            return MediaUploadResult.Fail($"Image is larger than {MediaUploadStats.FormatSize(MaxBytes)}. Choose a smaller file.");

        var originalName = Path.GetFileName(file.FileName ?? string.Empty);
        var ext = Path.GetExtension(originalName);
        if (!AllowedExtensions.TryGetValue(ext, out var mime))
            return MediaUploadResult.Fail("Only JPG, PNG, WebP or GIF images can be uploaded.");

        byte[] bytes;
        try
        {
            using var ms = new MemoryStream((int)file.Length);
            await file.CopyToAsync(ms, ct);
            bytes = ms.ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Image upload stream failed.");
            return MediaUploadResult.Fail("The image could not be read. Please try again.");
        }

        if (bytes.Length == 0 || bytes.Length > MaxBytes)
            return MediaUploadResult.Fail($"Image is larger than {MediaUploadStats.FormatSize(MaxBytes)}. Choose a smaller file.");
        if (!MatchesSignature(bytes, ext))
            return MediaUploadResult.Fail("The file is not a valid image of the chosen type.");

        var prepared = PrepareImage(bytes, ext, mime);
        if (prepared.Error is not null || prepared.Image is null)
            return MediaUploadResult.Fail(prepared.Error ?? "The file is not a valid image.");
        var image = prepared.Image;

        var now = DateTime.UtcNow;
        // The database stores only this object key; the bytes live in Cloudflare R2.
        var relativeFolder = $"media/{now:yyyy}/{now:MM}";
        var storedName = $"{Guid.NewGuid():N}{image.Extension.ToLowerInvariant()}";
        var objectKey = _storage.BuildObjectKey($"{relativeFolder}/{storedName}");

        if (!_storage.IsConfigured)
            return MediaUploadResult.Fail(
                "Image storage is not configured. Set the Cloudflare R2 settings (AccountId, AccessKeyId, SecretAccessKey, Endpoint, Bucket) and try again.");

        var uploaded = await _storage.PutObjectAsync(objectKey, image.Bytes, image.MimeType, ct);
        if (!uploaded)
            return MediaUploadResult.Fail("The image could not be saved to Cloudflare R2. Please try again.");

        var cleanTitle = Clean(title, 160) ?? Clean(Path.GetFileNameWithoutExtension(originalName), 160);
        var asset = new MediaAsset
        {
            FileName = Clean(originalName, 300) ?? storedName,
            RelativePath = objectKey,
            Title = cleanTitle,
            AltText = Clean(altText, 400) ?? cleanTitle,
            MimeType = image.MimeType,
            SizeBytes = image.Bytes.Length,
            Width = image.Width,
            Height = image.Height,
            Kind = MediaKind.Image,
            IsApprovedForPublicUse = true
        };

        try
        {
            _db.MediaAssets.Add(asset);
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Image upload record failed.");
            return MediaUploadResult.Fail("The image could not be saved. Please try again.");
        }

        var stats = new MediaUploadStats(bytes.Length, image.Bytes.Length, image.Width, image.Height, image.Compressed, image.Note);
        return MediaUploadResult.Ok(asset, stats);
    }

    private sealed record PrepareOutcome(PreparedImage? Image, string? Error);

    private PrepareOutcome PrepareImage(byte[] bytes, string ext, string mime)
    {
        var extLower = ext.ToLowerInvariant();
        if (extLower == ".gif")
        {
            var (gw, gh) = ReadDimensions(bytes, ext);
            return new PrepareOutcome(new PreparedImage(bytes, ext, mime, gw, gh, false, "GIF kept as uploaded so animation is preserved"), null);
        }

        try
        {
            using var image = new MagickImage(bytes);
            if ((long)image.Width * image.Height > 80_000_000L)
                return new PrepareOutcome(null, "The image dimensions are too large to process. Choose a smaller image.");

            if (image.Format == MagickFormat.WebP)
            {
                using var frames = new MagickImageCollection(bytes);
                if (frames.Count > 1)
                {
                    var (aw, ah) = ReadDimensions(bytes, ext);
                    return new PrepareOutcome(new PreparedImage(bytes, ext, mime, aw, ah, false, "animated image kept as uploaded"), null);
                }
            }

            image.AutoOrient();
            if (image.Width > MaxDimension || image.Height > MaxDimension)
                image.Resize(new MagickGeometry(MaxDimension, MaxDimension) { IgnoreAspectRatio = false });
            image.Strip();
            image.Format = MagickFormat.WebP;
            image.Quality = WebpQuality;
            var webp = image.ToByteArray();
            var width = (int)image.Width;
            var height = (int)image.Height;

            if (webp.Length < bytes.Length)
                return new PrepareOutcome(new PreparedImage(webp, ".webp", "image/webp", width, height, true, null), null);

            var (w, h) = ReadDimensions(bytes, ext);
            return new PrepareOutcome(new PreparedImage(bytes, ext, mime, w ?? width, h ?? height, false, "kept original because compression was not smaller"), null);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Image compression failed for {Extension}.", extLower);
            return new PrepareOutcome(null, "The file is not a valid image or is damaged. Choose another file.");
        }
    }

    private static string? Clean(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length <= max ? trimmed : trimmed[..max];
    }

    private static bool MatchesSignature(byte[] b, string ext)
    {
        switch (ext.ToLowerInvariant())
        {
            case ".jpg":
            case ".jpeg":
                return b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF;
            case ".png":
                return b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47
                    && b[4] == 0x0D && b[5] == 0x0A && b[6] == 0x1A && b[7] == 0x0A;
            case ".gif":
                return b.Length > 6 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F' && b[3] == '8'
                    && (b[4] == '7' || b[4] == '9') && b[5] == 'a';
            case ".webp":
                return b.Length > 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F'
                    && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P';
            default:
                return false;
        }
    }

    private static (int? Width, int? Height) ReadDimensions(byte[] b, string ext)
    {
        try
        {
            switch (ext.ToLowerInvariant())
            {
                case ".png":
                    if (b.Length >= 24)
                        return (ReadBigEndian(b, 16), ReadBigEndian(b, 20));
                    break;
                case ".gif":
                    if (b.Length >= 10)
                        return (b[6] | (b[7] << 8), b[8] | (b[9] << 8));
                    break;
                case ".jpg":
                case ".jpeg":
                    return JpegDimensions(b);
                case ".webp":
                    return WebpDimensions(b);
            }
        }
        catch
        {
            // dimensions are optional metadata; never fail an upload over them
        }
        return (null, null);
    }

    private static int ReadBigEndian(byte[] b, int offset) =>
        (b[offset] << 24) | (b[offset + 1] << 16) | (b[offset + 2] << 8) | b[offset + 3];

    private static (int? Width, int? Height) JpegDimensions(byte[] b)
    {
        var i = 2;
        while (i + 9 < b.Length)
        {
            if (b[i] != 0xFF) { i++; continue; }
            while (i < b.Length && b[i] == 0xFF) i++;
            if (i >= b.Length) break;
            var marker = b[i++];
            if (marker == 0xD8 || marker == 0xD9 || marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7)) continue;
            if (i + 1 >= b.Length) break;
            var length = (b[i] << 8) | b[i + 1];
            if (length < 2) break;
            var isSof = (marker >= 0xC0 && marker <= 0xC3) || (marker >= 0xC5 && marker <= 0xC7)
                || (marker >= 0xC9 && marker <= 0xCB) || (marker >= 0xCD && marker <= 0xCF);
            if (isSof && i + 6 < b.Length)
            {
                var height = (b[i + 3] << 8) | b[i + 4];
                var width = (b[i + 5] << 8) | b[i + 6];
                return (width, height);
            }
            i += length;
        }
        return (null, null);
    }

    private static (int? Width, int? Height) WebpDimensions(byte[] b)
    {
        if (b.Length < 30) return (null, null);
        var chunk = System.Text.Encoding.ASCII.GetString(b, 12, 4);
        if (chunk == "VP8X")
        {
            var width = 1 + (b[24] | (b[25] << 8) | (b[26] << 16));
            var height = 1 + (b[27] | (b[28] << 8) | (b[29] << 16));
            return (width, height);
        }
        if (chunk == "VP8 ")
        {
            var width = (b[26] | (b[27] << 8)) & 0x3FFF;
            var height = (b[28] | (b[29] << 8)) & 0x3FFF;
            return (width, height);
        }
        if (chunk == "VP8L")
        {
            var bits = b[21] | (b[22] << 8) | (b[23] << 16) | (b[24] << 24);
            var width = (bits & 0x3FFF) + 1;
            var height = ((bits >> 14) & 0x3FFF) + 1;
            return (width, height);
        }
        return (null, null);
    }
}
