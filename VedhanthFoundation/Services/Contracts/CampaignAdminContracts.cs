using Microsoft.AspNetCore.Http;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Services.Contracts;

public sealed record CampaignInput(
    string Title,
    string? Slug,
    string? Tagline,
    string? ShortDescription,
    string? Story,
    decimal TargetAmount,
    decimal RaisedAmount,
    DateTime? StartsAtUtc,
    DateTime? EndsAtUtc,
    bool IsUrgent,
    bool DonationsEnabled,
    CampaignStatus CampaignState,
    ContentStatus Status,
    bool IsFeatured,
    int DisplayOrder,
    bool ShowOnWebsite,
    Guid? CoverMediaId,
    string? CoverImageAlt,
    string? SeoTitle,
    string? SeoDescription,
    IFormFile? CoverImage = null)
{
    /// <summary>Optional extra gallery photos uploaded with the form (up to 12 per save).</summary>
    public IReadOnlyList<IFormFile> GalleryImages { get; init; } = Array.Empty<IFormFile>();
}

public sealed record CampaignListQuery(string? Search, CampaignStatus? State, ContentStatus? Status, int Page = 1);

public sealed record CampaignMediaInput(
    Guid MediaAssetId,
    string? Caption,
    int DisplayOrder,
    bool ShowsIdentifiablePeople,
    bool IncludesMinors,
    bool PublicationConsentVerified,
    string? ConsentReference,
    IFormFile? ImageFile = null)
{
    public IReadOnlyList<IFormFile> ImageFiles =>
        ImageFilesRaw is { Count: > 0 } ? ImageFilesRaw
        : ImageFile is not null ? new[] { ImageFile }
        : Array.Empty<IFormFile>();

    public IFormFileCollection? ImageFilesRaw { get; init; }
}

public sealed record CampaignActionResult(bool Success, Guid? Id, IReadOnlyList<string> Errors, string? Notice = null)
{
    public static CampaignActionResult Ok(Guid id, string? notice = null) => new(true, id, Array.Empty<string>(), notice);
    public static CampaignActionResult Fail(params string[] errors) => new(false, null, errors);
}

public sealed record CampaignChangeResult(bool Success, string? Error, string? Notice = null)
{
    public static CampaignChangeResult Ok(string? notice = null) => new(true, null, notice);
    public static CampaignChangeResult Fail(string error) => new(false, error);
}

public interface ICampaignAdminService
{
    Task<PagedResult<FundraisingCampaign>> SearchAsync(CampaignListQuery query, CancellationToken ct = default);
    Task<FundraisingCampaign?> GetAsync(Guid id, CancellationToken ct = default);
    Task<CampaignActionResult> CreateAsync(CampaignInput input, CancellationToken ct = default);
    Task<CampaignActionResult> UpdateAsync(Guid id, CampaignInput input, CancellationToken ct = default);
    Task<CampaignChangeResult> SetPublishedAsync(Guid id, bool published, CancellationToken ct = default);
    Task<CampaignChangeResult> AddMediaAsync(Guid campaignId, CampaignMediaInput input, CancellationToken ct = default);
    Task<CampaignChangeResult> RemoveMediaAsync(Guid campaignId, Guid linkId, CancellationToken ct = default);
    Task<CampaignChangeResult> SetStateAsync(Guid id, CampaignStatus state, CancellationToken ct = default);
    Task<CampaignChangeResult> DeleteAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<MediaAsset>> MediaOptionsAsync(CancellationToken ct = default);
}
