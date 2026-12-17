using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.Services.Workflows;

namespace VedhanthFoundation.Services;

public class DriveAdminService : IDriveAdminService
{
    private readonly ApplicationDbContext _db;
    private readonly IAuditService _audit;
    private readonly ISlugService _slugs;
    private readonly IHttpContextAccessor _http;
    private readonly IMediaUploadService _uploads;
    private readonly ILogger<DriveAdminService> _logger;

    public DriveAdminService(ApplicationDbContext db, IAuditService audit, ISlugService slugs, IHttpContextAccessor http, IMediaUploadService uploads, ILogger<DriveAdminService> logger)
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

    public async Task<PagedResult<WelfareDrive>> SearchAsync(DriveListQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        const int pageSize = 20;
        try
        {
            var q = _db.WelfareDrives.AsNoTracking()
                .Include(d => d.CoverMedia)
                .AsQueryable();
            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.Trim();
                q = q.Where(d => d.Title.Contains(term) || d.Location!.Contains(term));
            }
            if (query.State is not null) q = q.Where(d => d.DriveState == query.State);
            if (query.Status is not null) q = q.Where(d => d.Status == query.Status);
            if (query.Category is not null) q = q.Where(d => d.Category == query.Category);

            var total = await q.CountAsync(ct);
            var items = await q
                .OrderByDescending(d => d.CreatedAtUtc)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .ToListAsync(ct);
            return new PagedResult<WelfareDrive>(items, page, pageSize, total);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Drive admin search failed.");
            return new PagedResult<WelfareDrive>(Array.Empty<WelfareDrive>(), page, pageSize, 0);
        }
    }

    public async Task<WelfareDrive?> GetAsync(Guid id, CancellationToken ct = default)
    {
        try
        {
            return await _db.WelfareDrives
                .Include(d => d.CoverMedia)
                .Include(d => d.Media).ThenInclude(m => m.MediaAsset)
                .Include(d => d.Impacts)
                .Include(d => d.Coordinators)
                .Include(d => d.Participants).ThenInclude(p => p.Volunteer)
                .Include(d => d.Participants).ThenInclude(p => p.HelpRequest)
                .FirstOrDefaultAsync(d => d.Id == id, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Drive load failed for {DriveId}.", id);
            return null;
        }
    }

    public async Task<DriveChangeResult> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var drive = await _db.WelfareDrives
            .Include(d => d.Coordinators)
            .Include(d => d.Media)
            .Include(d => d.Participants)
            .Include(d => d.Impacts)
            .FirstOrDefaultAsync(d => d.Id == id, ct);
        if (drive is null) return DriveChangeResult.Fail("This activity no longer exists.");
        if (drive.DriveState == DriveStatus.InProgress)
            return DriveChangeResult.Fail("Activities in progress cannot be deleted. Move it to Draft or Archived first.");
        if (drive.Status == ContentStatus.Published)
            return DriveChangeResult.Fail("Unpublish this activity before deleting it.");

        var hasAssignments = await _db.VolunteerAssignments.AnyAsync(a => a.DriveId == id, ct);
        var hasAttendance = await _db.VolunteerAttendances.AnyAsync(a => a.DriveId == id, ct);
        if (hasAssignments || hasAttendance)
            return DriveChangeResult.Fail("This activity has volunteer assignments or attendance records. Remove those first, or archive the activity instead.");

        var title = drive.Title;
        _db.WelfareDrives.Remove(drive);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Drive delete failed for {DriveId}.", id);
            return DriveChangeResult.Fail("The activity could not be deleted. Please try again.");
        }

        await _audit.LogAsync(AuditAction.Delete, "WelfareDrive", id.ToString(), $"Deleted drive \"{title}\".");
        return DriveChangeResult.Ok();
    }

    public async Task<DriveActionResult> CreateAsync(DriveInput input, CancellationToken ct = default)
    {
        var fieldErrors = ValidateFields(input);
        if (fieldErrors.Count > 0) return DriveActionResult.Fail(fieldErrors);

        var coverMediaId = input.CoverMediaId;
        string? coverNotice = null;
        if (input.CoverImage is not null)
        {
            var upload = await _uploads.SaveImageAsync(input.CoverImage, $"{input.Title.Trim()} cover", input.CoverImageAlt, ct);
            if (!upload.Success) return DriveActionResult.Fail(upload.Error!);
            coverMediaId = upload.Asset!.Id;
            coverNotice = upload.Stats?.ToNotice(upload.Asset.FileName ?? input.CoverImage.FileName);
        }

        var galleryFiles = input.GalleryImages.Where(f => f.Length > 0).ToList();
        if (galleryFiles.Count > 12) return DriveActionResult.Fail("Upload at most 12 gallery photos at a time.");
        var galleryAssets = new List<MediaAsset>();
        foreach (var file in galleryFiles)
        {
            var alt = $"{input.Title.Trim()} — gallery photo {galleryAssets.Count + 1}";
            var upload = await _uploads.SaveImageAsync(file, alt, alt, ct);
            if (!upload.Success) return DriveActionResult.Fail(upload.Error!);
            galleryAssets.Add(upload.Asset!);
        }

        var drive = new WelfareDrive
        {
            Title = input.Title.Trim(),
            Slug = await UniqueSlugAsync(input.Title, null, ct),
            Tagline = input.Tagline?.Trim(),
            Summary = input.Summary?.Trim(),
            Story = input.Story,
            Location = input.Location?.Trim(),
            Category = input.Category,
            StartedAtUtc = input.StartedAtUtc,
            EndsAtUtc = input.EndsAtUtc,
            CoverMediaId = coverMediaId,
            RequiresSafeguarding = input.RequiresSafeguarding,
            InternalNotes = input.InternalNotes,
            DriveState = DriveStatus.Draft,
            Status = ContentStatus.Draft
        };
        ApplyCoordinators(drive, input.CoordinatorList);
        await SyncVolunteerParticipantsAsync(drive, input.VolunteerIdList, CancellationToken.None);

        _db.WelfareDrives.Add(drive);
        for (var i = 0; i < galleryAssets.Count; i++)
            _db.WelfareDriveMedia.Add(NewDriveMediaLink(drive.Id, galleryAssets[i].Id, GalleryMeta, i));
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Drive create failed.");
            return DriveActionResult.Fail("The drive could not be saved. Please try again.");
        }

        await _audit.LogAsync(AuditAction.Create, "WelfareDrive", drive.Id.ToString(), $"Created drive \"{drive.Title}\".");
        return DriveActionResult.Ok(drive.Id, GalleryNotice(coverNotice, galleryAssets.Count));
    }

    public async Task<DriveActionResult> UpdateAsync(Guid id, DriveInput input, CancellationToken ct = default)
    {
        var drive = await _db.WelfareDrives
            .Include(d => d.Coordinators)
            .Include(d => d.Participants)
            .FirstOrDefaultAsync(d => d.Id == id, ct);
        if (drive is null) return DriveActionResult.Fail("This drive no longer exists.");

        var fieldErrors = ValidateFields(input);
        if (fieldErrors.Count > 0) return DriveActionResult.Fail(fieldErrors);

        var coverMediaId = input.CoverMediaId;
        string? coverNotice = null;
        if (input.CoverImage is not null)
        {
            var upload = await _uploads.SaveImageAsync(input.CoverImage, $"{input.Title.Trim()} cover", input.CoverImageAlt, ct);
            if (!upload.Success) return DriveActionResult.Fail(upload.Error!);
            coverMediaId = upload.Asset!.Id;
            coverNotice = upload.Stats?.ToNotice(upload.Asset.FileName ?? input.CoverImage.FileName);
        }

        drive.Title = input.Title.Trim();
        drive.Tagline = input.Tagline?.Trim();
        drive.Summary = input.Summary?.Trim();
        drive.Story = input.Story;
        drive.Location = input.Location?.Trim();
        drive.Category = input.Category;
        drive.StartedAtUtc = input.StartedAtUtc;
        drive.EndsAtUtc = input.EndsAtUtc;
        drive.CoverMediaId = coverMediaId;
        drive.RequiresSafeguarding = input.RequiresSafeguarding;
        drive.InternalNotes = input.InternalNotes;

        var galleryFiles = input.GalleryImages.Where(f => f.Length > 0).ToList();
        if (galleryFiles.Count > 12) return DriveActionResult.Fail("Upload at most 12 gallery photos at a time.");
        var galleryAssets = new List<MediaAsset>();
        foreach (var file in galleryFiles)
        {
            var alt = $"{input.Title.Trim()} — gallery photo {galleryAssets.Count + 1}";
            var upload = await _uploads.SaveImageAsync(file, alt, alt, ct);
            if (!upload.Success) return DriveActionResult.Fail(upload.Error!);
            galleryAssets.Add(upload.Asset!);
        }
        if (galleryAssets.Count > 0)
        {
            var startOrder = (await _db.WelfareDriveMedia.Where(m => m.DriveId == id).Select(m => (int?)m.DisplayOrder).MaxAsync(ct) ?? -1) + 1;
            for (var i = 0; i < galleryAssets.Count; i++)
                _db.WelfareDriveMedia.Add(NewDriveMediaLink(id, galleryAssets[i].Id, GalleryMeta, startOrder + i));
        }

        ApplyCoordinators(drive, input.CoordinatorList);
        await SyncVolunteerParticipantsAsync(drive, input.VolunteerIdList, ct);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Drive update failed for {DriveId}.", id);
            return DriveActionResult.Fail("The drive could not be saved. Please try again.");
        }

        await _audit.LogAsync(AuditAction.Update, "WelfareDrive", drive.Id.ToString(), $"Updated drive \"{drive.Title}\".");
        return DriveActionResult.Ok(drive.Id, GalleryNotice(coverNotice, galleryAssets.Count));
    }

    public async Task<DriveChangeResult> TransitionAsync(Guid id, DriveStatus target, CancellationToken ct = default)
    {
        var drive = await _db.WelfareDrives.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (drive is null) return DriveChangeResult.Fail("This drive no longer exists.");
        if (!DriveWorkflow.CanTransition(drive.DriveState, target))
            return DriveChangeResult.Fail($"A drive cannot move from {drive.DriveState} to {target}.");

        drive.DriveState = target;
        if (target == DriveStatus.InProgress && drive.StartedAtUtc is null) drive.StartedAtUtc = DateTime.UtcNow;
        if (target == DriveStatus.Completed) drive.CompletedAtUtc = DateTime.UtcNow;
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Drive transition failed for {DriveId}.", id);
            return DriveChangeResult.Fail("The change could not be saved. Please try again.");
        }

        await _audit.LogAsync(AuditAction.StatusChange, "WelfareDrive", drive.Id.ToString(), $"Drive \"{drive.Title}\" moved to {target}.");
        return DriveChangeResult.Ok();
    }

    public async Task<DriveChangeResult> SetPublishedAsync(Guid id, bool published, CancellationToken ct = default)
    {
        var drive = await _db.WelfareDrives.Include(d => d.Media).FirstOrDefaultAsync(d => d.Id == id, ct);
        if (drive is null) return DriveChangeResult.Fail("This drive no longer exists.");

        if (published)
        {
            if (!DriveWorkflow.CanPublish(drive.DriveState))
                return DriveChangeResult.Fail("Only drives past Draft can be published. Move the drive to Scheduled first.");

            var blocked = drive.Media.Where(m => !m.IsPublishableImage).ToList();
            if (blocked.Count > 0)
                return DriveChangeResult.Fail(
                    $"{blocked.Count} gallery image(s) show identifiable people without verified publication consent. Verify consent or unflag the images before publishing.");

            drive.Status = ContentStatus.Published;
            drive.PublishedAtUtc = DateTime.UtcNow;
            drive.PublishedByUserId = ActorName;
        }
        else
        {
            drive.Status = ContentStatus.Draft;
        }

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Drive publish toggle failed for {DriveId}.", id);
            return DriveChangeResult.Fail("The change could not be saved. Please try again.");
        }

        await _audit.LogAsync(published ? AuditAction.Publish : AuditAction.Update, "WelfareDrive", drive.Id.ToString(),
            published ? $"Drive \"{drive.Title}\" published." : $"Drive \"{drive.Title}\" unpublished.");
        return DriveChangeResult.Ok();
    }

    public async Task<DriveChangeResult> AddMediaAsync(Guid driveId, DriveMediaInput input, CancellationToken ct = default)
    {
        var drive = await _db.WelfareDrives.AnyAsync(d => d.Id == driveId, ct);
        if (!drive) return DriveChangeResult.Fail("This drive no longer exists.");

        var files = input.ImageFiles;
        if (files.Count == 0 && input.MediaAssetId == Guid.Empty)
            return DriveChangeResult.Fail("Upload an image file or choose a media asset from the library.");
        if (files.Count > 12)
            return DriveChangeResult.Fail("Upload at most 12 images at a time.");

        if (input.PublicationConsentVerified && (input.ShowsIdentifiablePeople || input.IncludesMinors) && string.IsNullOrWhiteSpace(input.ConsentReference))
            return DriveChangeResult.Fail("A consent reference (who consented, when, where filed) is required when consent is claimed.");

        var added = 0;
        var uploads = new List<(string Name, MediaUploadStats Stats)>();
        foreach (var file in files)
        {
            var upload = await _uploads.SaveImageAsync(file, input.Caption, input.Caption, ct);
            if (!upload.Success) return added == 0 ? DriveChangeResult.Fail(upload.Error!) : DriveChangeResult.Fail($"{upload.Error} ({added} image(s) were added before the failure.)");

            var link = NewDriveMediaLink(driveId, upload.Asset!.Id, input, added);
            _db.WelfareDriveMedia.Add(link);
            if (upload.Stats is not null) uploads.Add((upload.Asset.FileName ?? file.FileName, upload.Stats));
            added++;
        }

        if (added == 0)
        {
            var assetExists = await _db.MediaAssets.AnyAsync(m => m.Id == input.MediaAssetId, ct);
            if (!assetExists) return DriveChangeResult.Fail("Upload an image file or choose a media asset from the library.");

            _db.WelfareDriveMedia.Add(NewDriveMediaLink(driveId, input.MediaAssetId, input, 0));
            added = 1;
        }

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Drive media add failed for {DriveId}.", driveId);
            return DriveChangeResult.Fail("The image could not be added. Please try again.");
        }

        await _audit.LogAsync(AuditAction.Update, "WelfareDrive", driveId.ToString(),
            $"Added {added} gallery image(s) (consent {(input.PublicationConsentVerified ? "verified" : "not verified")}).");
        return DriveChangeResult.Ok(MediaUploadStats.Combine(uploads));
    }

    private static readonly DriveMediaInput GalleryMeta = new(Guid.Empty, null, 0, false, false, false, null);

    private static string? GalleryNotice(string? coverNotice, int galleryCount) =>
        galleryCount == 0
            ? coverNotice
            : string.Join(" ", new[] { coverNotice, $"{galleryCount} gallery photo{(galleryCount == 1 ? "" : "s")} added." }.Where(s => !string.IsNullOrWhiteSpace(s)));

    private static WelfareDriveMedia NewDriveMediaLink(Guid driveId, Guid mediaAssetId, DriveMediaInput input, int index) => new()
    {
        DriveId = driveId,
        MediaAssetId = mediaAssetId,
        Caption = input.Caption?.Trim(),
        DisplayOrder = input.DisplayOrder + index,
        ShowsIdentifiablePeople = input.ShowsIdentifiablePeople,
        IncludesMinors = input.IncludesMinors,
        PublicationConsentVerified = input.PublicationConsentVerified,
        ConsentReference = input.ConsentReference?.Trim(),
        ConsentVerifiedAtUtc = input.PublicationConsentVerified ? DateTime.UtcNow : null
    };

    public async Task<DriveChangeResult> RemoveMediaAsync(Guid driveId, Guid linkId, CancellationToken ct = default)
    {
        var link = await _db.WelfareDriveMedia.FirstOrDefaultAsync(m => m.Id == linkId && m.DriveId == driveId, ct);
        if (link is null) return DriveChangeResult.Fail("That image is no longer attached to this drive.");
        if (driveId != Guid.Empty && link.MediaAssetId != Guid.Empty)
        {
            var usedAsCover = await _db.WelfareDrives.AnyAsync(d => d.Id == driveId && d.CoverMediaId == link.MediaAssetId, ct);
            if (usedAsCover)
            {
                var drive = await _db.WelfareDrives.FirstAsync(d => d.Id == driveId, ct);
                drive.CoverMediaId = null;
            }
        }
        _db.WelfareDriveMedia.Remove(link);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Drive media remove failed for {DriveId}.", driveId);
            return DriveChangeResult.Fail("The image could not be removed. Please try again.");
        }
        await _audit.LogAsync(AuditAction.Update, "WelfareDrive", driveId.ToString(), "Removed a gallery image.");
        return DriveChangeResult.Ok();
    }

    public async Task<DriveChangeResult> AddImpactAsync(Guid driveId, DriveImpactInput input, CancellationToken ct = default)
    {
        var drive = await _db.WelfareDrives.Include(d => d.Impacts).FirstOrDefaultAsync(d => d.Id == driveId, ct);
        if (drive is null) return DriveChangeResult.Fail("This drive no longer exists.");

        if (string.IsNullOrWhiteSpace(input.Metric)) return DriveChangeResult.Fail("Name the metric (for example \"Patients screened\").");
        if (string.IsNullOrWhiteSpace(input.Value)) return DriveChangeResult.Fail("Enter the recorded value.");

        var key = input.DeduplicationKey?.Trim();
        if (input.CountsTowardTotals && !string.IsNullOrWhiteSpace(key))
        {
            var clash = await _db.WelfareDriveImpacts.AsNoTracking()
                .AnyAsync(i => i.DriveId != driveId && i.CountsTowardTotals && i.DeduplicationKey == key, ct);
            if (clash)
                return DriveChangeResult.Fail($"Another drive already counts metric key \"{key}\". The same beneficiaries must not be counted twice — adjust the key or exclude this entry from totals.");
        }
        var duplicateMetric = drive.Impacts.Any(i => i.Metric.Trim().Equals(input.Metric.Trim(), StringComparison.OrdinalIgnoreCase));
        if (duplicateMetric)
            return DriveChangeResult.Fail($"This drive already records a \"{input.Metric.Trim()}\" metric. Edit that entry instead of adding a second.");

        drive.Impacts.Add(new WelfareDriveImpact
        {
            DriveId = driveId,
            Metric = input.Metric.Trim(),
            Value = input.Value.Trim(),
            Unit = input.Unit?.Trim(),
            SourceReference = input.SourceReference?.Trim(),
            IsVerified = input.IsVerified,
            CountsTowardTotals = input.CountsTowardTotals,
            DeduplicationKey = string.IsNullOrWhiteSpace(key) ? null : key
        });
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Drive impact add failed for {DriveId}.", driveId);
            return DriveChangeResult.Fail("The impact figure could not be saved. Please try again.");
        }

        await _audit.LogAsync(AuditAction.Update, "WelfareDrive", driveId.ToString(),
            $"Added impact \"{input.Metric.Trim()} = {input.Value.Trim()}\"{(input.CountsTowardTotals ? " (counts toward totals)" : " (excluded from totals)")}");
        return DriveChangeResult.Ok();
    }

    public async Task<DriveChangeResult> RemoveImpactAsync(Guid driveId, Guid impactId, CancellationToken ct = default)
    {
        var impact = await _db.WelfareDriveImpacts.FirstOrDefaultAsync(i => i.Id == impactId && i.DriveId == driveId, ct);
        if (impact is null) return DriveChangeResult.Fail("That impact figure is no longer attached to this drive.");
        _db.WelfareDriveImpacts.Remove(impact);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Drive impact remove failed for {DriveId}.", driveId);
            return DriveChangeResult.Fail("The impact figure could not be removed. Please try again.");
        }
        await _audit.LogAsync(AuditAction.Update, "WelfareDrive", driveId.ToString(), $"Removed impact \"{impact.Metric}\".");
        return DriveChangeResult.Ok();
    }

    public async Task<DriveChangeResult> AddParticipantAsync(Guid driveId, DriveParticipantInput input, CancellationToken ct = default)
    {
        var drive = await _db.WelfareDrives.Include(d => d.Participants).FirstOrDefaultAsync(d => d.Id == driveId, ct);
        if (drive is null) return DriveChangeResult.Fail("This drive no longer exists.");
        if (input.VolunteerId is null && input.HelpRequestId is null && string.IsNullOrWhiteSpace(input.ParticipantLabel))
            return DriveChangeResult.Fail("Pick a volunteer, a beneficiary request, or enter a participant description.");

        if (input.VolunteerId is Guid volunteerId)
        {
            var volunteer = await _db.Volunteers.FirstOrDefaultAsync(v => v.Id == volunteerId, ct);
            if (volunteer is null) return DriveChangeResult.Fail("That volunteer no longer exists.");
            if (volunteer.Status != VolunteerStatus.Active)
                return DriveChangeResult.Fail("Only active volunteers can be assigned to a drive.");
            if (drive.RequiresSafeguarding && !volunteer.SafeguardingCleared)
                return DriveChangeResult.Fail("This drive requires safeguarding clearance; that volunteer is not cleared.");
            if (drive.Participants.Any(p => p.VolunteerId == volunteerId))
                return DriveChangeResult.Fail("That volunteer is already assigned to this drive.");
        }
        if (input.HelpRequestId is Guid requestId)
        {
            var exists = await _db.HelpRequests.AnyAsync(h => h.Id == requestId, ct);
            if (!exists) return DriveChangeResult.Fail("That beneficiary request no longer exists.");
            if (drive.Participants.Any(p => p.HelpRequestId == requestId))
                return DriveChangeResult.Fail("That beneficiary request is already linked to this drive.");
        }

        drive.Participants.Add(new WelfareDriveParticipation
        {
            DriveId = driveId,
            VolunteerId = input.VolunteerId,
            HelpRequestId = input.HelpRequestId,
            ParticipantLabel = input.ParticipantLabel?.Trim(),
            Role = input.Role?.Trim(),
            ParticipatedAtUtc = input.ParticipatedAtUtc ?? drive.StartedAtUtc,
            Notes = input.Notes?.Trim()
        });
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Drive participant add failed for {DriveId}.", driveId);
            return DriveChangeResult.Fail("The participant could not be added. Please try again.");
        }

        await _audit.LogAsync(AuditAction.Update, "WelfareDrive", driveId.ToString(), "Added a participant to the drive.");
        return DriveChangeResult.Ok();
    }

    public async Task<DriveChangeResult> RemoveParticipantAsync(Guid driveId, Guid participationId, CancellationToken ct = default)
    {
        var participation = await _db.WelfareDriveParticipations.FirstOrDefaultAsync(p => p.Id == participationId && p.DriveId == driveId, ct);
        if (participation is null) return DriveChangeResult.Fail("That participant is no longer attached to this drive.");
        _db.WelfareDriveParticipations.Remove(participation);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Drive participant remove failed for {DriveId}.", driveId);
            return DriveChangeResult.Fail("The participant could not be removed. Please try again.");
        }
        await _audit.LogAsync(AuditAction.Update, "WelfareDrive", driveId.ToString(), "Removed a participant from the drive.");
        return DriveChangeResult.Ok();
    }

    public async Task<IReadOnlyList<Volunteer>> VolunteerOptionsAsync(CancellationToken ct = default)
    {
        try
        {
            return await _db.Volunteers.AsNoTracking()
                .Where(v => v.Status == VolunteerStatus.Active)
                .OrderBy(v => v.FullName).Take(200).ToListAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Volunteer options failed.");
            return Array.Empty<Volunteer>();
        }
    }

    public async Task<IReadOnlyList<MediaAsset>> MediaOptionsAsync(CancellationToken ct = default)
    {
        try
        {
            return await _db.MediaAssets.AsNoTracking()
                .Where(m => m.Kind == MediaKind.Image)
                .OrderByDescending(m => m.CreatedAtUtc).Take(100).ToListAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Media options failed.");
            return Array.Empty<MediaAsset>();
        }
    }

    public async Task<IReadOnlyList<HelpRequest>> HelpRequestOptionsAsync(CancellationToken ct = default)
    {
        try
        {
            return await _db.HelpRequests.AsNoTracking()
                .OrderByDescending(h => h.CreatedAtUtc).Take(100).ToListAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Help request options failed.");
            return Array.Empty<HelpRequest>();
        }
    }

    /// <summary>Validates an activity and returns messages keyed to the form field, so the form can show them inline.</summary>
    private static IReadOnlyDictionary<string, string> ValidateFields(DriveInput input)
    {
        var fields = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(input.Title)) fields["Drive.Title"] = "Title is required.";
        else if (input.Title.Trim().Length < 3) fields["Drive.Title"] = "The title needs at least 3 characters.";
        else if (input.Title.Trim().Length > 200) fields["Drive.Title"] = "Keep the title under 200 characters.";
        if (input.StartedAtUtc is not null && input.EndsAtUtc is not null && input.EndsAtUtc < input.StartedAtUtc)
            fields["Drive.EndsAtUtc"] = "The end date cannot be before the start date.";

        var coordinators = input.CoordinatorList;
        for (var i = 0; i < coordinators.Count; i++)
        {
            var c = coordinators[i];
            var name = c.DisplayName?.Trim() ?? string.Empty;
            var email = c.ContactEmail?.Trim() ?? string.Empty;
            var responsibility = c.Responsibility?.Trim() ?? string.Empty;
            var row = $"Coordinator {i + 1}";
            if (name.Length == 0 && (email.Length > 0 || responsibility.Length > 0))
                fields[$"Drive.Coordinators[{i}].DisplayName"] = $"{row}: enter the coordinator's name, or remove this row.";
            else if (name.Length > 200)
                fields[$"Drive.Coordinators[{i}].DisplayName"] = $"{row}: keep the name under 200 characters.";
            if (email.Length > 0 && !LooksLikeEmail(email))
                fields[$"Drive.Coordinators[{i}].ContactEmail"] = $"{row}: enter a valid email address, like name@example.com, or leave it blank.";
            if (responsibility.Length > 100)
                fields[$"Drive.Coordinators[{i}].Responsibility"] = $"{row}: keep the responsibility under 100 characters.";
        }
        return fields;
    }

    private static bool LooksLikeEmail(string value)
    {
        var at = value.IndexOf('@');
        return at > 0 && at < value.Length - 1 && value.IndexOf('@', at + 1) < 0 && value.IndexOf('.', at) > at + 1;
    }

    private void ApplyCoordinators(WelfareDrive drive, IReadOnlyList<DriveCoordinatorInput> coordinators)
    {
        drive.Coordinators.Clear();
        foreach (var c in coordinators)
        {
            if (string.IsNullOrWhiteSpace(c.DisplayName)) continue;
            drive.Coordinators.Add(new WelfareDriveCoordinator
            {
                DriveId = drive.Id,
                DisplayName = c.DisplayName.Trim(),
                ContactEmail = string.IsNullOrWhiteSpace(c.ContactEmail) ? null : c.ContactEmail.Trim(),
                Responsibility = string.IsNullOrWhiteSpace(c.Responsibility) ? null : c.Responsibility.Trim()
            });
        }
    }

    private async Task SyncVolunteerParticipantsAsync(WelfareDrive drive, IReadOnlyList<Guid> volunteerIds, CancellationToken ct)
    {
        var wanted = volunteerIds.Distinct().ToHashSet();
        foreach (var stale in drive.Participants.Where(p => p.VolunteerId is not null && !wanted.Contains(p.VolunteerId.Value)).ToList())
            drive.Participants.Remove(stale);

        foreach (var id in wanted)
        {
            if (drive.Participants.Any(p => p.VolunteerId == id)) continue;
            var volunteer = await _db.Volunteers.FirstOrDefaultAsync(v => v.Id == id, ct);
            if (volunteer is null) continue;
            if (drive.RequiresSafeguarding && !volunteer.SafeguardingCleared) continue;
            drive.Participants.Add(new WelfareDriveParticipation
            {
                DriveId = drive.Id,
                VolunteerId = id,
                Role = "Volunteer",
                ParticipatedAtUtc = drive.StartedAtUtc
            });
        }
    }

    private async Task<string> UniqueSlugAsync(string title, Guid? existingId, CancellationToken ct)
    {
        var baseSlug = _slugs.Slugify(title);
        var candidate = baseSlug;
        var n = 2;
        while (await _db.WelfareDrives.AsNoTracking().AnyAsync(d => d.Slug == candidate && (existingId == null || d.Id != existingId.Value), ct))
        {
            candidate = $"{baseSlug}-{n++}";
            if (n > 50) return $"{baseSlug}-{Guid.NewGuid():N}".Substring(0, 60);
        }
        return candidate;
    }
}
