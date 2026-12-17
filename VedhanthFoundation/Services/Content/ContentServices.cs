using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.Services.Content;

public class ContentService : IContentService
{
    private readonly ApplicationDbContext _db;
    private readonly DemoContentSource _demo;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ContentService> _logger;

    public ContentService(ApplicationDbContext db, DemoContentSource demo, IConfiguration config, IWebHostEnvironment env, ILogger<ContentService> logger)
    {
        _db = db;
        _demo = demo;
        _config = config;
        _env = env;
        _logger = logger;
    }

    private bool UseDemo => _config.GetValue("Content:UseDemoContent", false) && !_env.IsProduction();

    private async Task<T?> QueryAsync<T>(Func<Task<T>> query)
    {
        try
        {
            return await query();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Content read failed; serving a degraded response.");
            return default;
        }
    }

    public async Task<HomeContent> GetHomeAsync(CancellationToken ct = default)
    {
        var organization = await QueryAsync(() => _db.OrganizationProfiles.AsNoTracking().OrderBy(o => o.CreatedAtUtc).FirstOrDefaultAsync(ct));
        var hero = await QueryAsync(() => _db.HeroContents.AsNoTracking()
            .Where(h => h.Status == ContentStatus.Published).OrderBy(h => h.DisplayOrder).FirstOrDefaultAsync(ct));
        var services = await QueryAsync(() => _db.WelfareServices.AsNoTracking()
            .Where(s => s.Status == ContentStatus.Published).OrderBy(s => s.DisplayOrder).Take(6).ToListAsync(ct));
        var stats = await QueryAsync(() => _db.ImpactStatistics.AsNoTracking()
            .Where(s => s.Status == ContentStatus.Published && s.IsVerified).OrderBy(s => s.DisplayOrder).Take(6).ToListAsync(ct));
        var testimonials = await QueryAsync(() => _db.Testimonials.AsNoTracking()
            .Where(t => t.Status == ContentStatus.Published).OrderBy(t => t.DisplayOrder).Take(3).ToListAsync(ct));
        var trustees = await QueryAsync(() => _db.Trustees.AsNoTracking()
            .Where(t => t.Status == ContentStatus.Published).OrderBy(t => t.DisplayOrder).Take(4).ToListAsync(ct));
        var certifications = await QueryAsync(() => _db.CertificationDocuments.AsNoTracking()
            .Where(c => c.Status == ContentStatus.Published && c.IsVerified).OrderBy(c => c.DisplayOrder).ToListAsync(ct));

        var hasDbContent = hero is not null || (services?.Count ?? 0) > 0;
        if (hasDbContent)
        {
            return new HomeContent(organization, hero, services ?? new List<WelfareService>(),
                stats ?? new List<ImpactStatistic>(), testimonials ?? new List<Testimonial>(),
                trustees ?? new List<Trustee>(), certifications ?? new List<CertificationDocument>(), true, false);
        }

        if (UseDemo)
        {
            return new HomeContent(_demo.Organization, _demo.Hero, _demo.Services, _demo.Statistics,
                _demo.Testimonials, _demo.Trustees, _demo.Certifications, true, true);
        }

        return new HomeContent(organization, null, Array.Empty<WelfareService>(), Array.Empty<ImpactStatistic>(),
            Array.Empty<Testimonial>(), Array.Empty<Trustee>(), Array.Empty<CertificationDocument>(), false, false);
    }

    public async Task<AboutContent> GetAboutAsync(CancellationToken ct = default)
    {
        var organization = await QueryAsync(() => _db.OrganizationProfiles.AsNoTracking().OrderBy(o => o.CreatedAtUtc).FirstOrDefaultAsync(ct));
        var trustees = await QueryAsync(() => _db.Trustees.AsNoTracking().Where(t => t.Status == ContentStatus.Published).OrderBy(t => t.DisplayOrder).ToListAsync(ct));
        var stats = await QueryAsync(() => _db.ImpactStatistics.AsNoTracking().Where(s => s.Status == ContentStatus.Published && s.IsVerified).OrderBy(s => s.DisplayOrder).ToListAsync(ct));
        var certs = await QueryAsync(() => _db.CertificationDocuments.AsNoTracking().Where(c => c.Status == ContentStatus.Published && c.IsVerified).OrderBy(c => c.DisplayOrder).ToListAsync(ct));

        if ((trustees?.Count ?? 0) > 0 || organization is not null)
        {
            return new AboutContent(organization, trustees ?? new List<Trustee>(), stats ?? new List<ImpactStatistic>(), certs ?? new List<CertificationDocument>(), true, false);
        }

        if (UseDemo)
        {
            return new AboutContent(_demo.Organization, _demo.Trustees, _demo.Statistics, _demo.Certifications, true, true);
        }

        return new AboutContent(organization, Array.Empty<Trustee>(), Array.Empty<ImpactStatistic>(), Array.Empty<CertificationDocument>(), false, false);
    }

    public async Task<ServicesContent> GetServicesAsync(CancellationToken ct = default)
    {
        var services = await QueryAsync(() => _db.WelfareServices.AsNoTracking().Where(s => s.Status == ContentStatus.Published).OrderBy(s => s.DisplayOrder).ToListAsync(ct));
        if ((services?.Count ?? 0) > 0)
        {
            return new ServicesContent(services!, true, false);
        }

        return UseDemo
            ? new ServicesContent(_demo.Services, true, true)
            : new ServicesContent(Array.Empty<WelfareService>(), false, false);
    }

    public async Task<WelfareService?> GetServiceBySlugAsync(string slug, CancellationToken ct = default)
    {
        var service = await QueryAsync(() => _db.WelfareServices.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Slug == slug && s.Status == ContentStatus.Published, ct));

        if (service is not null) return service;
        return UseDemo ? _demo.Services.FirstOrDefault(s => s.Slug == slug) : null;
    }

    public async Task<TransparencyContent> GetTransparencyAsync(CancellationToken ct = default)
    {
        var organization = await QueryAsync(() => _db.OrganizationProfiles.AsNoTracking().OrderBy(o => o.CreatedAtUtc).FirstOrDefaultAsync(ct));
        var certs = await QueryAsync(() => _db.CertificationDocuments.AsNoTracking().Where(c => c.Status == ContentStatus.Published).OrderBy(c => c.DisplayOrder).ToListAsync(ct));
        var docs = await QueryAsync(() => _db.TransparencyDocuments.AsNoTracking().Where(d => d.Status == ContentStatus.Published).OrderBy(d => d.DisplayOrder).ToListAsync(ct));

        if ((certs?.Count ?? 0) > 0 || (docs?.Count ?? 0) > 0)
        {
            return new TransparencyContent(certs ?? new List<CertificationDocument>(), docs ?? new List<TransparencyDocument>(), organization, true, false);
        }

        return UseDemo
            ? new TransparencyContent(_demo.Certifications, _demo.TransparencyDocuments, _demo.Organization, true, true)
            : new TransparencyContent(Array.Empty<CertificationDocument>(), Array.Empty<TransparencyDocument>(), organization, false, false);
    }

    public async Task<ContactContent> GetContactAsync(CancellationToken ct = default)
    {
        var organization = await QueryAsync(() => _db.OrganizationProfiles.AsNoTracking().OrderBy(o => o.CreatedAtUtc).FirstOrDefaultAsync(ct));
        if (organization is not null) return new ContactContent(organization, true, false);
        return UseDemo ? new ContactContent(_demo.Organization, true, true) : new ContactContent(null, false, false);
    }

    public async Task<OrganizationProfile?> GetOrganizationAsync(CancellationToken ct = default)
    {
        var organization = await QueryAsync(() => _db.OrganizationProfiles.AsNoTracking().OrderBy(o => o.CreatedAtUtc).FirstOrDefaultAsync(ct));
        return organization ?? (UseDemo ? _demo.Organization : null);
    }
}

public class CampaignService : ICampaignService
{
    private readonly ApplicationDbContext _db;
    private readonly DemoContentSource _demo;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<CampaignService> _logger;

    public CampaignService(ApplicationDbContext db, DemoContentSource demo, IConfiguration config, IWebHostEnvironment env, ILogger<CampaignService> logger)
    {
        _db = db;
        _demo = demo;
        _config = config;
        _env = env;
        _logger = logger;
    }

    private bool UseDemo => _config.GetValue("Content:UseDemoContent", false) && !_env.IsProduction();

    public async Task<PagedResult<FundraisingCampaign>> GetPublishedAsync(int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 24);
        try
        {
            var query = _db.FundraisingCampaigns.AsNoTracking()
                .Include(c => c.CoverMedia)
                .Where(c => c.ShowOnWebsite && c.Status == ContentStatus.Published && c.CampaignState != CampaignStatus.Archived)
                .OrderBy(c => c.DisplayOrder == 0).ThenBy(c => c.DisplayOrder)
                .ThenByDescending(c => c.IsFeatured).ThenByDescending(c => c.CreatedAtUtc);
            var total = await query.CountAsync(ct);
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
            if (items.Count > 0 || total > 0) return new PagedResult<FundraisingCampaign>(items, page, pageSize, total);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Campaign query failed.");
        }

        if (UseDemo)
        {
            var all = _demo.Campaigns.ToList();
            return new PagedResult<FundraisingCampaign>(all.Skip((page - 1) * pageSize).Take(pageSize).ToList(), page, pageSize, all.Count);
        }

        return new PagedResult<FundraisingCampaign>(Array.Empty<FundraisingCampaign>(), page, pageSize, 0);
    }

    public async Task<FundraisingCampaign?> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        try
        {
            var campaign = await _db.FundraisingCampaigns.AsNoTracking()
                .Include(c => c.CoverMedia)
                .Include(c => c.Media).ThenInclude(m => m.MediaAsset)
                .FirstOrDefaultAsync(c => c.Slug == slug && c.ShowOnWebsite && c.Status == ContentStatus.Published && c.CampaignState != CampaignStatus.Archived, ct);
            if (campaign is not null) return campaign;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Campaign detail query failed.");
        }

        return UseDemo ? _demo.Campaigns.FirstOrDefault(c => c.Slug == slug) : null;
    }

    public async Task<IReadOnlyList<FundraisingCampaign>> GetFeaturedAsync(int take, CancellationToken ct = default)
    {
        try
        {
            var items = await _db.FundraisingCampaigns.AsNoTracking()
                .Include(c => c.CoverMedia)
                .Where(c => c.ShowOnWebsite && c.Status == ContentStatus.Published && c.CampaignState == CampaignStatus.Active)
                .OrderBy(c => c.DisplayOrder == 0).ThenBy(c => c.DisplayOrder)
                .ThenByDescending(c => c.IsFeatured).ThenByDescending(c => c.CreatedAtUtc)
                .Take(take).ToListAsync(ct);
            if (items.Count > 0) return items;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Featured campaign query failed.");
        }

        return UseDemo ? _demo.Campaigns.Take(take).ToList() : Array.Empty<FundraisingCampaign>();
    }
}

public class ActivityService : IActivityService
{
    private readonly ApplicationDbContext _db;
    private readonly DemoContentSource _demo;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ActivityService> _logger;

    public ActivityService(ApplicationDbContext db, DemoContentSource demo, IConfiguration config, IWebHostEnvironment env, ILogger<ActivityService> logger)
    {
        _db = db;
        _demo = demo;
        _config = config;
        _env = env;
        _logger = logger;
    }

    private bool UseDemo => _config.GetValue("Content:UseDemoContent", false) && !_env.IsProduction();

    public async Task<PagedResult<WelfareDrive>> GetPublishedAsync(int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 24);
        try
        {
            var query = _db.WelfareDrives.AsNoTracking()
                .Include(d => d.CoverMedia)
                .Where(d => d.ShowOnWebsite && d.Status == ContentStatus.Published)
                .OrderBy(d => d.DisplayOrder == 0).ThenBy(d => d.DisplayOrder)
                .ThenByDescending(d => d.StartedAtUtc).ThenByDescending(d => d.CreatedAtUtc);
            var total = await query.CountAsync(ct);
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
            if (items.Count > 0 || total > 0) return new PagedResult<WelfareDrive>(items, page, pageSize, total);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Activity query failed.");
        }

        if (UseDemo)
        {
            var all = _demo.Drives.ToList();
            return new PagedResult<WelfareDrive>(all.Skip((page - 1) * pageSize).Take(pageSize).ToList(), page, pageSize, all.Count);
        }

        return new PagedResult<WelfareDrive>(Array.Empty<WelfareDrive>(), page, pageSize, 0);
    }

    public async Task<WelfareDrive?> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        try
        {
            var drive = await _db.WelfareDrives.AsNoTracking()
                .Include(d => d.CoverMedia)
                .Include(d => d.Media).ThenInclude(m => m.MediaAsset)
                .Include(d => d.Impacts)
                .FirstOrDefaultAsync(d => d.Slug == slug && d.ShowOnWebsite && d.Status == ContentStatus.Published, ct);
            if (drive is not null) return drive;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Activity detail query failed.");
        }

        return UseDemo ? _demo.Drives.FirstOrDefault(d => d.Slug == slug) : null;
    }

    public async Task<IReadOnlyList<WelfareDrive>> GetRecentAsync(int take, CancellationToken ct = default)
    {
        try
        {
            var items = await _db.WelfareDrives.AsNoTracking()
                .Include(d => d.CoverMedia)
                .Where(d => d.ShowOnWebsite && d.Status == ContentStatus.Published)
                .OrderBy(d => d.DisplayOrder == 0).ThenBy(d => d.DisplayOrder)
                .ThenByDescending(d => d.StartedAtUtc).ThenByDescending(d => d.CreatedAtUtc)
                .Take(take).ToListAsync(ct);
            if (items.Count > 0) return items;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Recent activity query failed.");
        }

        return UseDemo ? _demo.Drives.Take(take).ToList() : Array.Empty<WelfareDrive>();
    }

    public async Task<ActivityFilterPage> GetFilteredAsync(ActivityFilter filter, CancellationToken ct = default)
    {
        filter = filter ?? new ActivityFilter(null, null, null, null);
        var page = 1;
        const int pageSize = 9;
        try
        {
            var now = DateTime.UtcNow;
            var query = _db.WelfareDrives.AsNoTracking()
                .Include(d => d.CoverMedia)
                .Where(d => d.ShowOnWebsite && d.Status == ContentStatus.Published);
            if (filter.Category is not null) query = query.Where(d => d.Category == filter.Category);
            if (filter.FromUtc is not null) query = query.Where(d => d.StartedAtUtc >= filter.FromUtc || d.EndsAtUtc >= filter.FromUtc);
            if (filter.ToUtc is not null) query = query.Where(d => d.StartedAtUtc <= filter.ToUtc || d.StartedAtUtc == null);
            if (filter.Period == "upcoming") query = query.Where(d => d.DriveState == DriveStatus.Scheduled || d.DriveState == DriveStatus.InProgress || (d.EndsAtUtc != null && d.EndsAtUtc >= now));
            if (filter.Period == "completed") query = query.Where(d => d.DriveState == DriveStatus.Completed || d.DriveState == DriveStatus.Archived);

            var ordered = filter.Period == "upcoming"
                ? query.OrderBy(d => d.DisplayOrder == 0).ThenBy(d => d.DisplayOrder).ThenBy(d => d.StartedAtUtc ?? DateTime.MaxValue).ThenBy(d => d.Title)
                : query.OrderBy(d => d.DisplayOrder == 0).ThenBy(d => d.DisplayOrder).ThenByDescending(d => d.StartedAtUtc).ThenByDescending(d => d.CreatedAtUtc);
            var total = await ordered.CountAsync(ct);
            var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

            var upcoming = filter.Period == "upcoming"
                ? items
                : await query.Where(d => d.DriveState == DriveStatus.Scheduled || d.DriveState == DriveStatus.InProgress)
                    .OrderBy(d => d.DisplayOrder == 0).ThenBy(d => d.DisplayOrder).ThenBy(d => d.StartedAtUtc ?? DateTime.MaxValue).Take(3).ToListAsync(ct);
            var completed = filter.Period == "completed"
                ? items
                : await query.Where(d => d.DriveState == DriveStatus.Completed || d.DriveState == DriveStatus.Archived)
                    .OrderBy(d => d.DisplayOrder == 0).ThenBy(d => d.DisplayOrder).ThenByDescending(d => d.CompletedAtUtc ?? d.StartedAtUtc).Take(3).ToListAsync(ct);

            if (items.Count > 0 || total > 0 || upcoming.Count > 0 || completed.Count > 0)
                return new ActivityFilterPage(new PagedResult<WelfareDrive>(items, page, pageSize, total), upcoming, completed);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Filtered activity query failed.");
        }

        if (UseDemo)
        {
            var all = ApplyDemoFilter(filter);
            var upcoming = all.Where(d => d.DriveState is DriveStatus.Scheduled or DriveStatus.InProgress)
                .OrderBy(d => d.StartedAtUtc ?? DateTime.MaxValue).ToList();
            var completed = all.Where(d => d.DriveState is DriveStatus.Completed or DriveStatus.Archived)
                .OrderByDescending(d => d.CompletedAtUtc ?? d.StartedAtUtc).ToList();
            return new ActivityFilterPage(
                new PagedResult<WelfareDrive>(all.Take(pageSize).ToList(), page, pageSize, all.Count),
                upcoming.Take(3).ToList(), completed.Take(3).ToList());
        }

        return new ActivityFilterPage(new PagedResult<WelfareDrive>(Array.Empty<WelfareDrive>(), page, pageSize, 0),
            Array.Empty<WelfareDrive>(), Array.Empty<WelfareDrive>());
    }

    public async Task<IReadOnlyList<WelfareDrive>> GetUpcomingAsync(int take, CancellationToken ct = default)
    {
        try
        {
            var now = DateTime.UtcNow;
            var items = await _db.WelfareDrives.AsNoTracking()
                .Include(d => d.CoverMedia)
                .Where(d => d.ShowOnWebsite && d.Status == ContentStatus.Published && (d.DriveState == DriveStatus.Scheduled || d.DriveState == DriveStatus.InProgress))
                .OrderBy(d => d.DisplayOrder == 0).ThenBy(d => d.DisplayOrder).ThenBy(d => d.StartedAtUtc ?? DateTime.MaxValue).Take(take).ToListAsync(ct);
            if (items.Count > 0) return items;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Upcoming activity query failed.");
        }
        return UseDemo
            ? _demo.Drives.Where(d => d.DriveState is DriveStatus.Scheduled or DriveStatus.InProgress).Take(take).ToList()
            : Array.Empty<WelfareDrive>();
    }

    public async Task<IReadOnlyList<WelfareDrive>> GetCompletedFeedAsync(int take, CancellationToken ct = default)
    {
        try
        {
            var items = await _db.WelfareDrives.AsNoTracking()
                .Include(d => d.CoverMedia)
                .Where(d => d.ShowOnWebsite && d.Status == ContentStatus.Published && (d.DriveState == DriveStatus.Completed || d.DriveState == DriveStatus.Archived))
                .OrderBy(d => d.DisplayOrder == 0).ThenBy(d => d.DisplayOrder).ThenByDescending(d => d.CompletedAtUtc ?? d.StartedAtUtc).Take(take).ToListAsync(ct);
            if (items.Count > 0) return items;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Completed activity query failed.");
        }
        return UseDemo
            ? _demo.Drives.Where(d => d.DriveState is DriveStatus.Completed or DriveStatus.Archived).Take(take).ToList()
            : Array.Empty<WelfareDrive>();
    }

    public async Task<IReadOnlyList<WelfareDrive>> GetRelatedAsync(WelfareDrive drive, int take, CancellationToken ct = default)
    {
        try
        {
            var items = await _db.WelfareDrives.AsNoTracking()
                .Include(d => d.CoverMedia)
                .Where(d => d.ShowOnWebsite && d.Status == ContentStatus.Published && d.Id != drive.Id
                    && (d.Category == drive.Category || d.Location == drive.Location))
                .OrderBy(d => d.DisplayOrder == 0).ThenBy(d => d.DisplayOrder).ThenByDescending(d => d.StartedAtUtc).Take(take).ToListAsync(ct);
            if (items.Count > 0) return items;
            return await _db.WelfareDrives.AsNoTracking()
                .Include(d => d.CoverMedia)
                .Where(d => d.ShowOnWebsite && d.Status == ContentStatus.Published && d.Id != drive.Id)
                .OrderBy(d => d.DisplayOrder == 0).ThenBy(d => d.DisplayOrder).ThenByDescending(d => d.StartedAtUtc).Take(take).ToListAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Related activity query failed.");
        }
        return UseDemo
            ? _demo.Drives.Where(d => d.Id != drive.Id).Take(take).ToList()
            : Array.Empty<WelfareDrive>();
    }

    private IReadOnlyList<WelfareDrive> ApplyDemoFilter(ActivityFilter filter)
    {
        IEnumerable<WelfareDrive> all = _demo.Drives
            .Where(d => d.Status == ContentStatus.Published && d.DriveState != DriveStatus.Draft);
        if (filter.Category is not null) all = all.Where(d => d.Category == filter.Category);
        if (filter.Period == "upcoming") all = all.Where(d => d.DriveState is DriveStatus.Scheduled or DriveStatus.InProgress);
        if (filter.Period == "completed") all = all.Where(d => d.DriveState is DriveStatus.Completed or DriveStatus.Archived);
        return all
            .OrderByDescending(d => (d.StartedAtUtc ?? DateTime.MinValue).Ticks)
            .ToList();
    }
}
