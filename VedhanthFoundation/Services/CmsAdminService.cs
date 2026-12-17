using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.Services;

public sealed class CmsAdminService : ICmsAdminService
{
    private const int MaxOrder = 999;

    private readonly ApplicationDbContext _db;
    private readonly IAuditService _audit;
    private readonly ILogger<CmsAdminService> _logger;

    public CmsAdminService(ApplicationDbContext db, IAuditService audit, ILogger<CmsAdminService> logger)
    {
        _db = db;
        _audit = audit;
        _logger = logger;
    }

    public async Task<CmsOverview> GetOverviewAsync(CancellationToken ct = default)
    {
        try
        {
            var campaigns = await _db.FundraisingCampaigns.AsNoTracking()
                .Include(c => c.CoverMedia)
                .OrderBy(c => c.DisplayOrder == 0).ThenBy(c => c.DisplayOrder)
                .ThenByDescending(c => c.UpdatedAtUtc ?? c.CreatedAtUtc)
                .Select(c => new CmsItemRow(
                    c.Id, c.Title, c.Slug ?? string.Empty,
                    c.CoverMedia != null ? c.CoverMedia.RelativePath : null,
                    c.CoverMedia != null ? (c.CoverMedia.AltText ?? c.Title) : null,
                    c.Status, c.CampaignState.ToString(), c.ShowOnWebsite, c.DisplayOrder))
                .ToListAsync(ct);

            var activities = await _db.WelfareDrives.AsNoTracking()
                .Include(d => d.CoverMedia)
                .OrderBy(d => d.DisplayOrder == 0).ThenBy(d => d.DisplayOrder)
                .ThenByDescending(d => d.UpdatedAtUtc ?? d.CreatedAtUtc)
                .Select(d => new CmsItemRow(
                    d.Id, d.Title, d.Slug ?? string.Empty,
                    d.CoverMedia != null ? d.CoverMedia.RelativePath : null,
                    d.CoverMedia != null ? (d.CoverMedia.AltText ?? d.Title) : null,
                    d.Status, d.DriveState.ToString(), d.ShowOnWebsite, d.DisplayOrder))
                .ToListAsync(ct);

            return new CmsOverview(campaigns, activities);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "CMS overview load failed.");
            return new CmsOverview(Array.Empty<CmsItemRow>(), Array.Empty<CmsItemRow>());
        }
    }

    public async Task<CmsSaveResult> SaveCampaignsAsync(IReadOnlyList<CmsItemInput> items, CancellationToken ct = default)
    {
        var errors = Validate(items);
        if (errors.Count > 0) return CmsSaveResult.Fail(errors.ToArray());

        try
        {
            var ids = items.Select(i => i.Id).ToList();
            var entities = await _db.FundraisingCampaigns.Where(c => ids.Contains(c.Id)).ToListAsync(ct);
            var now = DateTime.UtcNow;
            foreach (var entity in entities)
            {
                var input = items.First(i => i.Id == entity.Id);
                entity.ShowOnWebsite = input.ShowOnWebsite;
                entity.DisplayOrder = input.DisplayOrder;
                entity.UpdatedAtUtc = now;
            }
            await _db.SaveChangesAsync(ct);
            await _audit.LogAsync(AuditAction.Update, "Cms", null,
                $"Updated website visibility/order for {entities.Count} campaign(s).");
            return CmsSaveResult.Ok();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "CMS campaign save failed.");
            return CmsSaveResult.Fail("The website settings could not be saved. Please try again.");
        }
    }

    public async Task<CmsSaveResult> SaveActivitiesAsync(IReadOnlyList<CmsItemInput> items, CancellationToken ct = default)
    {
        var errors = Validate(items);
        if (errors.Count > 0) return CmsSaveResult.Fail(errors.ToArray());

        try
        {
            var ids = items.Select(i => i.Id).ToList();
            var entities = await _db.WelfareDrives.Where(d => ids.Contains(d.Id)).ToListAsync(ct);
            var now = DateTime.UtcNow;
            foreach (var entity in entities)
            {
                var input = items.First(i => i.Id == entity.Id);
                entity.ShowOnWebsite = input.ShowOnWebsite;
                entity.DisplayOrder = input.DisplayOrder;
                entity.UpdatedAtUtc = now;
            }
            await _db.SaveChangesAsync(ct);
            await _audit.LogAsync(AuditAction.Update, "Cms", null,
                $"Updated website visibility/order for {entities.Count} activity(s).");
            return CmsSaveResult.Ok();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "CMS activity save failed.");
            return CmsSaveResult.Fail("The website settings could not be saved. Please try again.");
        }
    }

    private static List<string> Validate(IReadOnlyList<CmsItemInput> items)
    {
        var errors = new List<string>();
        if (items.Count == 0) errors.Add("There are no items to save.");
        if (items.Any(i => i.DisplayOrder < 0 || i.DisplayOrder > MaxOrder))
            errors.Add($"Display order must be between 0 and {MaxOrder}.");
        if (items.GroupBy(i => i.Id).Any(g => g.Count() > 1))
            errors.Add("The same item appears more than once. Reload the page and try again.");
        return errors;
    }
}
