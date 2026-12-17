using Microsoft.AspNetCore.Http;
using VedhanthFoundation.Models.Entities;

namespace VedhanthFoundation.Services.Contracts;

public sealed record MediaUploadResult(bool Success, MediaAsset? Asset, string? Error)
{
    public static MediaUploadResult Ok(MediaAsset asset) => new(true, asset, null);
    public static MediaUploadResult Fail(string error) => new(false, null, error);
}

public interface IMediaUploadService
{
    /// <summary>Validates an uploaded image (type, signature, size) and stores it as a MediaAsset.</summary>
    Task<MediaUploadResult> SaveImageAsync(IFormFile? file, string? title, string? altText, CancellationToken ct = default);
}
