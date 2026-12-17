using Microsoft.AspNetCore.Http;
using VedhanthFoundation.Models.Entities;

namespace VedhanthFoundation.Services.Contracts;

public sealed record MediaUploadStats(long OriginalBytes, long StoredBytes, int? Width, int? Height, bool Compressed, string? Note = null)
{
    public long SavedBytes => Math.Max(0, OriginalBytes - StoredBytes);
    public int SavedPercent => OriginalBytes > 0 ? (int)Math.Round(SavedBytes * 100.0 / OriginalBytes) : 0;

    /// <summary>Short human-readable sentence describing what happened to the uploaded file.</summary>
    public string ToNotice(string fileName)
    {
        var name = string.IsNullOrWhiteSpace(fileName) ? "Image" : fileName;
        if (SavedBytes <= 0 || SavedPercent <= 0)
            return Note is not null
                ? $"{name}: {Note}."
                : $"{name} was already optimised ({FormatSize(StoredBytes)}).";
        var size = $"{FormatSize(OriginalBytes)} \u2192 {FormatSize(StoredBytes)}, saved {SavedPercent}%";
        var dims = Width.HasValue && Height.HasValue ? $" at {Width}\u00d7{Height} px" : string.Empty;
        return $"{name} compressed {size}{dims}.";
    }

    public static string? Combine(IReadOnlyList<(string Name, MediaUploadStats Stats)> items)
    {
        if (items.Count == 0) return null;
        if (items.Count == 1) return items[0].Stats.ToNotice(items[0].Name);

        var original = items.Sum(i => i.Stats.OriginalBytes);
        var stored = items.Sum(i => i.Stats.StoredBytes);
        var saved = Math.Max(0, original - stored);
        var percent = original > 0 ? (int)Math.Round(saved * 100.0 / original) : 0;
        var compressedCount = items.Count(i => i.Stats.Compressed);
        if (saved <= 0 || percent <= 0)
            return $"{items.Count} images ready ({FormatSize(stored)} total, already optimised).";
        return $"{items.Count} images ready: {compressedCount} of {items.Count} compressed, {FormatSize(original)} \u2192 {FormatSize(stored)} (saved {percent}%).";
    }

    public static string FormatSize(long bytes)
    {
        if (bytes >= 1024 * 1024) return $"{bytes / 1024.0 / 1024.0:0.0} MB";
        if (bytes >= 1024) return $"{Math.Max(1, (int)Math.Round(bytes / 1024.0))} KB";
        return $"{bytes} B";
    }
}

public sealed record MediaUploadResult(bool Success, MediaAsset? Asset, string? Error, MediaUploadStats? Stats = null)
{
    public static MediaUploadResult Ok(MediaAsset asset, MediaUploadStats stats) => new(true, asset, null, stats);
    public static MediaUploadResult Fail(string error) => new(false, null, error);
}

public interface IMediaUploadService
{
    /// <summary>Validates an uploaded image (type, signature, size), compresses it and stores it as a MediaAsset.</summary>
    Task<MediaUploadResult> SaveImageAsync(IFormFile? file, string? title, string? altText, CancellationToken ct = default);
}
