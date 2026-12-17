using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Services.Contracts;

public sealed record CmsItemInput(Guid Id, bool ShowOnWebsite, int DisplayOrder);

public sealed record CmsItemRow(
    Guid Id,
    string Title,
    string Slug,
    string? CoverPath,
    string? CoverAlt,
    ContentStatus Status,
    string State,
    bool ShowOnWebsite,
    int DisplayOrder);

public sealed record CmsOverview(IReadOnlyList<CmsItemRow> Campaigns, IReadOnlyList<CmsItemRow> Activities);

public sealed record CmsSaveResult(bool Success, IReadOnlyList<string> Errors)
{
    public static CmsSaveResult Ok() => new(true, Array.Empty<string>());
    public static CmsSaveResult Fail(params string[] errors) => new(false, errors);
}

public interface ICmsAdminService
{
    Task<CmsOverview> GetOverviewAsync(CancellationToken ct = default);
    Task<CmsSaveResult> SaveCampaignsAsync(IReadOnlyList<CmsItemInput> items, CancellationToken ct = default);
    Task<CmsSaveResult> SaveActivitiesAsync(IReadOnlyList<CmsItemInput> items, CancellationToken ct = default);
}
