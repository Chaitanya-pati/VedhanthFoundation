using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.Services;

public sealed class CampaignAdminService : ICampaignAdminService
{
    private const int PageSize = 15;
    private const int MaxOrder = 999;
    private const decimal MaxAmount = 50_000_000m;

    private readonly ApplicationDbContext _db;
    private readonly IAuditService _audit;
    private readonly ISlugService _slugs;
    private readonly IHttpContextAccessor _http;
    private readonly IMediaUploadService _uploads;
    private readonly ILogger<CampaignAdminService> _logger;

    public CampaignAdminService(ApplicationDbContext db, IAuditService audit, ISlugService slugs,
        IHttpContextAccessor http, IMediaUploadService uploads, ILogger<CampaignAdminService> logger)
    {
        _db = db;
        _audit = audit;
        _slugs = slugs;
        _http = http;
        _uploads = uploads;
        _logger = logger;
    }

    private string ActorName =>
        _http.HttpContext?.User?.FindFirst("FullName")?.Value
        ?? _http.HttpContext?.User?.Identity?.Name
        ?? "system";

    private string? ActorId =>
        _http.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? ActorName;

    public async Task<PagedResult<FundraisingCampaign>> SearchAsync(CampaignListQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        try
        {
            var q = _db.FundraisingCampaigns.AsNoTracking().Include(c => c.CoverMedia).AsQueryable();
            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.Trim();
                q = q.Where(c => c.Title.Contains(term) || (c.Slug != null && c.Slug.Contains(term)));
            }
            if (query.State is not null) q = q.Where(c => c.CampaignState == query.State);
            if (query.Status is not null) q = q.Where(c => c.Status == query.Status);

            var total = await q.CountAsync(ct);
            var items = await q
                .OrderBy(c => c.DisplayOrder == 0).ThenBy(c => c.DisplayOrder)
                .ThenByDescending(c => c.UpdatedAtUtc ?? c.CreatedAtUtc)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(ct);
            return new PagedResult<FundraisingCampaign>(items, page, PageSize, total);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Campaign admin search failed.");
            return new PagedResult<FundraisingCampaign>(Array.Empty<FundraisingCampaign>(), page, PageSize, 0);
        }
    }

    public async Task<FundraisingCampaign?> GetAsync(Guid id, CancellationToken ct = default)
    {
        try
        {
            return await _db.FundraisingCampaigns.AsNoTracking()
                .Include(c => c.CoverMedia)
                .Include(c => c.Media).ThenInclude(m => m.MediaAsset)
                .FirstOrDefaultAsync(c => c.Id == id, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Campaign load failed for {CampaignId}.", id);
            return null;
        }
    }

    public async Task<CampaignActionResult> CreateAsync(CampaignInput input, CancellationToken ct = default)
    {
        var errors = Validate(input);
        if (errors.Count > 0) return CampaignActionResult.Fail(errors.ToArray());

        var coverMediaId = input.CoverMediaId;
        string? coverNotice = null;
        if (input.CoverImage is not null)
        {
            var upload = await _uploads.SaveImageAsync(input.CoverImage, $"{input.Title.Trim()} cover", input.CoverImageAlt, ct);
            if (!upload.Success) return CampaignActionResult.Fail(upload.Error!);
            coverMediaId = upload.Asset!.Id;
            coverNotice = upload.Stats?.ToNotice(upload.Asset.FileName ?? input.CoverImage.FileName);
        }

        var galleryFiles = input.GalleryImages.Where(f => f.Length > 0).ToList();
        if (galleryFiles.Count > 12) return CampaignActionResult.Fail("Upload at most 12 gallery photos at a time.");
        var galleryAssets = new List<MediaAsset>();
        foreach (var file in galleryFiles)
        {
            var alt = $"{input.Title.Trim()} — gallery photo {galleryAssets.Count + 1}";
            var upload = await _uploads.SaveImageAsync(file, alt, alt, ct);
            if (!upload.Success) return CampaignActionResult.Fail(upload.Error!);
            galleryAssets.Add(upload.Asset!);
        }

        var slug = await ResolveSlugAsync(input.Slug, input.Title, null, ct);
        var state = input.CampaignState;
        if (input.Status == ContentStatus.Published && state == CampaignStatus.Draft) state = CampaignStatus.Active;

        var campaign = new FundraisingCampaign
        {
            Title = input.Title.Trim(),
            Slug = slug,
            Tagline = input.Tagline?.Trim(),
            ShortDescription = input.ShortDescription?.Trim(),
            Story = input.Story,
            TargetAmount = input.TargetAmount,
            RaisedAmount = input.RaisedAmount,
            Currency = "INR",
            StartsAtUtc = input.StartsAtUtc,
            EndsAtUtc = input.EndsAtUtc,
            IsUrgent = input.IsUrgent,
            DonationsEnabled = input.DonationsEnabled,
            CampaignState = state,
            Status = input.Status,
            IsFeatured = input.IsFeatured,
            DisplayOrder = Math.Clamp(input.DisplayOrder, 0, MaxOrder),
            ShowOnWebsite = input.ShowOnWebsite,
            CoverMediaId = coverMediaId,
            SeoTitle = input.SeoTitle?.Trim(),
            SeoDescription = input.SeoDescription?.Trim(),
            PublishedAtUtc = input.Status == ContentStatus.Published ? DateTime.UtcNow : null,
            PublishedByUserId = input.Status == ContentStatus.Published ? ActorId : null
        };

        _db.FundraisingCampaigns.Add(campaign);
        for (var i = 0; i < galleryAssets.Count; i++)
            _db.FundraisingCampaignMedia.Add(NewCampaignMediaLink(campaign.Id, galleryAssets[i].Id, GalleryMeta, i));
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Campaign create failed.");
            return CampaignActionResult.Fail("The campaign could not be saved. Please try again.");
        }

        await _audit.LogAsync(AuditAction.Create, "FundraisingCampaign", campaign.Id.ToString(), $"Created campaign \"{campaign.Title}\".");
        return CampaignActionResult.Ok(campaign.Id, GalleryNotice(coverNotice, galleryAssets.Count));
    }

    public async Task<CampaignActionResult> UpdateAsync(Guid id, CampaignInput input, CancellationToken ct = default)
    {
        var campaign = await _db.FundraisingCampaigns.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (campaign is null) return CampaignActionResult.Fail("This campaign no longer exists.");

        var errors = Validate(input);
        if (errors.Count > 0) return CampaignActionResult.Fail(errors.ToArray());

        var coverMediaId = input.CoverMediaId;
        string? coverNotice = null;
        if (input.CoverImage is not null)
        {
            var upload = await _uploads.SaveImageAsync(input.CoverImage, $"{input.Title.Trim()} cover", input.CoverImageAlt, ct);
            if (!upload.Success) return CampaignActionResult.Fail(upload.Error!);
            coverMediaId = upload.Asset!.Id;
            coverNotice = upload.Stats?.ToNotice(upload.Asset.FileName ?? input.CoverImage.FileName);
        }
        if (coverMediaId is not null && !await _db.MediaAssets.AnyAsync(m => m.Id == coverMediaId, ct))
            return CampaignActionResult.Fail("The selected cover image no longer exists. Upload a new image or clear the selection.");

        var slug = await ResolveSlugAsync(input.Slug, input.Title, campaign.Id, ct);
        var state = input.CampaignState;
        if (input.Status == ContentStatus.Published && state == CampaignStatus.Draft) state = CampaignStatus.Active;

        var wasPublished = campaign.Status == ContentStatus.Published;
        campaign.Title = input.Title.Trim();
        campaign.Slug = slug;
        campaign.Tagline = input.Tagline?.Trim();
        campaign.ShortDescription = input.ShortDescription?.Trim();
        campaign.Story = input.Story;
        campaign.TargetAmount = input.TargetAmount;
        campaign.RaisedAmount = input.RaisedAmount;
        campaign.StartsAtUtc = input.StartsAtUtc;
        campaign.EndsAtUtc = input.EndsAtUtc;
        campaign.IsUrgent = input.IsUrgent;
        campaign.DonationsEnabled = input.DonationsEnabled;
        campaign.CampaignState = state;
        campaign.Status = input.Status;
        campaign.IsFeatured = input.IsFeatured;
        campaign.DisplayOrder = Math.Clamp(input.DisplayOrder, 0, MaxOrder);
        campaign.ShowOnWebsite = input.ShowOnWebsite;
        campaign.CoverMediaId = coverMediaId;
        campaign.SeoTitle = input.SeoTitle?.Trim();
        campaign.SeoDescription = input.SeoDescription?.Trim();
        campaign.UpdatedAtUtc = DateTime.UtcNow;
        if (input.Status == ContentStatus.Published && !wasPublished)
        {
            campaign.PublishedAtUtc = DateTime.UtcNow;
            campaign.PublishedByUserId = ActorId;
        }

        var galleryFiles = input.GalleryImages.Where(f => f.Length > 0).ToList();
        if (galleryFiles.Count > 12) return CampaignActionResult.Fail("Upload at most 12 gallery photos at a time.");
        var galleryAssets = new List<MediaAsset>();
        foreach (var file in galleryFiles)
        {
            var alt = $"{input.Title.Trim()} — gallery photo {galleryAssets.Count + 1}";
            var upload = await _uploads.SaveImageAsync(file, alt, alt, ct);
            if (!upload.Success) return CampaignActionResult.Fail(upload.Error!);
            galleryAssets.Add(upload.Asset!);
        }
        if (galleryAssets.Count > 0)
        {
            var startOrder = (await _db.FundraisingCampaignMedia.Where(m => m.CampaignId == id).Select(m => (int?)m.DisplayOrder).MaxAsync(ct) ?? -1) + 1;
            for (var i = 0; i < galleryAssets.Count; i++)
                _db.FundraisingCampaignMedia.Add(NewCampaignMediaLink(id, galleryAssets[i].Id, GalleryMeta, startOrder + i));
        }

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Campaign update failed for {CampaignId}.", id);
            return CampaignActionResult.Fail("The campaign could not be saved. Please try again.");
        }

        await _audit.LogAsync(AuditAction.Update, "FundraisingCampaign", campaign.Id.ToString(), $"Updated campaign \"{campaign.Title}\".");
        return CampaignActionResult.Ok(campaign.Id, GalleryNotice(coverNotice, galleryAssets.Count));
    }

    public async Task<CampaignChangeResult> SetPublishedAsync(Guid id, bool published, CancellationToken ct = default)
    {
        var campaign = await _db.FundraisingCampaigns.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (campaign is null) return CampaignChangeResult.Fail("This campaign no longer exists.");

        if (published)
        {
            if (campaign.CampaignState == CampaignStatus.Archived)
                return CampaignChangeResult.Fail("An archived campaign cannot be published. Move it out of Archived first.");
            if (campaign.CampaignState == CampaignStatus.Draft) campaign.CampaignState = CampaignStatus.Active;
            campaign.Status = ContentStatus.Published;
            campaign.PublishedAtUtc = DateTime.UtcNow;
            campaign.PublishedByUserId = ActorId;
        }
        else
        {
            campaign.Status = ContentStatus.Draft;
        }
        campaign.UpdatedAtUtc = DateTime.UtcNow;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Campaign publish toggle failed for {CampaignId}.", id);
            return CampaignChangeResult.Fail("The change could not be saved. Please try again.");
        }

        await _audit.LogAsync(published ? AuditAction.Publish : AuditAction.StatusChange, "FundraisingCampaign", campaign.Id.ToString(),
            $"Campaign \"{campaign.Title}\" {(published ? "published" : "unpublished")}.");
        return CampaignChangeResult.Ok();
    }

    public async Task<CampaignChangeResult> SetStateAsync(Guid id, CampaignStatus state, CancellationToken ct = default)
    {
        var campaign = await _db.FundraisingCampaigns.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (campaign is null) return CampaignChangeResult.Fail("This campaign no longer exists.");
        if (state == CampaignStatus.Archived && campaign.Status == ContentStatus.Published)
            return CampaignChangeResult.Fail("Unpublish this campaign before archiving it.");

        campaign.CampaignState = state;
        campaign.UpdatedAtUtc = DateTime.UtcNow;
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Campaign state change failed for {CampaignId}.", id);
            return CampaignChangeResult.Fail("The change could not be saved. Please try again.");
        }

        await _audit.LogAsync(AuditAction.StatusChange, "FundraisingCampaign", campaign.Id.ToString(),
            $"Campaign \"{campaign.Title}\" moved to {state}.");
        return CampaignChangeResult.Ok();
    }

    public async Task<CampaignChangeResult> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var campaign = await _db.FundraisingCampaigns.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (campaign is null) return CampaignChangeResult.Fail("This campaign no longer exists.");
        if (campaign.Status == ContentStatus.Published)
            return CampaignChangeResult.Fail("Unpublish this campaign before deleting it.");

        var hasDonations = await _db.Donations.AnyAsync(d => d.CampaignId == id, ct);
        if (hasDonations)
            return CampaignChangeResult.Fail("This campaign has donations recorded against it and cannot be deleted. Archive it instead.");

        var title = campaign.Title;
        campaign.IsDeleted = true;
        campaign.DeletedAtUtc = DateTime.UtcNow;
        campaign.UpdatedAtUtc = DateTime.UtcNow;
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Campaign delete failed for {CampaignId}.", id);
            return CampaignChangeResult.Fail("The campaign could not be deleted. Please try again.");
        }

        await _audit.LogAsync(AuditAction.Delete, "FundraisingCampaign", id.ToString(), $"Deleted campaign \"{title}\".");
        return CampaignChangeResult.Ok();
    }

    public async Task<IReadOnlyList<MediaAsset>> MediaOptionsAsync(CancellationToken ct = default)
    {
        try
        {
            return await _db.MediaAssets.AsNoTracking()
                .Where(m => m.Kind == MediaKind.Image)
                .OrderByDescending(m => m.CreatedAtUtc)
                .Take(100).ToListAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Campaign media options failed.");
            return Array.Empty<MediaAsset>();
        }
    }

    public async Task<CampaignChangeResult> AddMediaAsync(Guid campaignId, CampaignMediaInput input, CancellationToken ct = default)
    {
        var campaign = await _db.FundraisingCampaigns.AnyAsync(c => c.Id == campaignId, ct);
        if (!campaign) return CampaignChangeResult.Fail("This campaign no longer exists.");

        var files = input.ImageFiles;
        if (files.Count == 0 && input.MediaAssetId == Guid.Empty)
            return CampaignChangeResult.Fail("Upload an image file or choose a media asset from the library.");
        if (files.Count > 12)
            return CampaignChangeResult.Fail("Upload at most 12 images at a time.");
        if (input.PublicationConsentVerified && (input.ShowsIdentifiablePeople || input.IncludesMinors) && string.IsNullOrWhiteSpace(input.ConsentReference))
            return CampaignChangeResult.Fail("A consent reference (who consented, when, where filed) is required when consent is claimed.");

        var added = 0;
        var uploads = new List<(string Name, MediaUploadStats Stats)>();
        foreach (var file in files)
        {
            var upload = await _uploads.SaveImageAsync(file, input.Caption, input.Caption, ct);
            if (!upload.Success) return added == 0 ? CampaignChangeResult.Fail(upload.Error!) : CampaignChangeResult.Fail($"{upload.Error} ({added} image(s) were added before the failure.)");

            _db.FundraisingCampaignMedia.Add(NewCampaignMediaLink(campaignId, upload.Asset!.Id, input, added));
            if (upload.Stats is not null) uploads.Add((upload.Asset.FileName ?? file.FileName, upload.Stats));
            added++;
        }

        if (added == 0)
        {
            var assetExists = await _db.MediaAssets.AnyAsync(m => m.Id == input.MediaAssetId, ct);
            if (!assetExists) return CampaignChangeResult.Fail("Upload an image file or choose a media asset from the library.");

            _db.FundraisingCampaignMedia.Add(NewCampaignMediaLink(campaignId, input.MediaAssetId, input, 0));
            added = 1;
        }

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Campaign media add failed for {CampaignId}.", campaignId);
            return CampaignChangeResult.Fail("The image could not be added. Please try again.");
        }

        await _audit.LogAsync(AuditAction.Update, "FundraisingCampaign", campaignId.ToString(),
            $"Added {added} gallery image(s) (consent {(input.PublicationConsentVerified ? "verified" : "not verified")}).");
        return CampaignChangeResult.Ok(MediaUploadStats.Combine(uploads));
    }

    public async Task<CampaignChangeResult> RemoveMediaAsync(Guid campaignId, Guid linkId, CancellationToken ct = default)
    {
        var link = await _db.FundraisingCampaignMedia.FirstOrDefaultAsync(m => m.Id == linkId && m.CampaignId == campaignId, ct);
        if (link is null) return CampaignChangeResult.Fail("This gallery image no longer exists.");

        _db.FundraisingCampaignMedia.Remove(link);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Campaign media remove failed for {CampaignId}.", campaignId);
            return CampaignChangeResult.Fail("The image could not be removed. Please try again.");
        }

        await _audit.LogAsync(AuditAction.Update, "FundraisingCampaign", campaignId.ToString(), "Removed a gallery image.");
        return CampaignChangeResult.Ok();
    }

    private static readonly CampaignMediaInput GalleryMeta = new(Guid.Empty, null, 0, false, false, false, null);

    private static string? GalleryNotice(string? coverNotice, int galleryCount) =>
        galleryCount == 0
            ? coverNotice
            : string.Join(" ", new[] { coverNotice, $"{galleryCount} gallery photo{(galleryCount == 1 ? "" : "s")} added." }.Where(s => !string.IsNullOrWhiteSpace(s)));

    private static FundraisingCampaignMedia NewCampaignMediaLink(Guid campaignId, Guid mediaAssetId, CampaignMediaInput input, int index) => new()
    {
        CampaignId = campaignId,
        MediaAssetId = mediaAssetId,
        Caption = input.Caption?.Trim(),
        DisplayOrder = input.DisplayOrder + index,
        ShowsIdentifiablePeople = input.ShowsIdentifiablePeople,
        IncludesMinors = input.IncludesMinors,
        PublicationConsentVerified = input.PublicationConsentVerified,
        ConsentReference = input.ConsentReference?.Trim(),
        ConsentVerifiedAtUtc = input.PublicationConsentVerified ? DateTime.UtcNow : null
    };

    private async Task<string> ResolveSlugAsync(string? requested, string title, Guid? excludeId, CancellationToken ct)
    {
        var baseSlug = _slugs.Slugify(string.IsNullOrWhiteSpace(requested) ? title : requested);
        if (string.IsNullOrWhiteSpace(baseSlug)) baseSlug = "campaign";
        var slug = baseSlug;
        var suffix = 2;
        while (await _db.FundraisingCampaigns.AnyAsync(c => c.Slug == slug && c.Id != excludeId, ct))
        {
            slug = $"{baseSlug}-{suffix++}";
            if (suffix > 200) break;
        }
        return slug;
    }

    private static List<string> Validate(CampaignInput input)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(input.Title)) errors.Add("Title is required.");
        else if (input.Title.Trim().Length > 200) errors.Add("Title must be 200 characters or fewer.");
        if (input.Tagline?.Trim().Length > 300) errors.Add("Tagline must be 300 characters or fewer.");
        if (input.ShortDescription?.Trim().Length > 2000) errors.Add("Short description must be 2000 characters or fewer.");
        if (input.TargetAmount < 0 || input.TargetAmount > MaxAmount) errors.Add($"Target amount must be between 0 and {MaxAmount:N0}.");
        if (input.RaisedAmount < 0 || input.RaisedAmount > MaxAmount) errors.Add($"Raised amount must be between 0 and {MaxAmount:N0}.");
        if (input.StartsAtUtc is not null && input.EndsAtUtc is not null && input.EndsAtUtc <= input.StartsAtUtc)
            errors.Add("End date must be after the start date.");
        if (input.DisplayOrder < 0 || input.DisplayOrder > MaxOrder) errors.Add($"Display order must be between 0 and {MaxOrder}.");
        if (input.Status == ContentStatus.Published && input.CampaignState == CampaignStatus.Archived)
            errors.Add("An archived campaign cannot be published. Choose another state or set the status to Draft.");
        if (input.CoverImageAlt?.Trim().Length > 300) errors.Add("Cover image alt text must be 300 characters or fewer.");
        if (input.SeoTitle?.Trim().Length > 200) errors.Add("SEO title must be 200 characters or fewer.");
        if (input.SeoDescription?.Trim().Length > 320) errors.Add("SEO description must be 320 characters or fewer.");
        return errors;
    }
}
