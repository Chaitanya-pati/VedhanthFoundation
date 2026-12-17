using Microsoft.AspNetCore.Http;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Services.Contracts;

public sealed record DriveListQuery(string? Search, DriveStatus? State, ContentStatus? Status, AssistanceCategory? Category, int Page);

public sealed record DriveInput(
    string Title,
    string? Tagline,
    string? Summary,
    string? Story,
    string? Location,
    AssistanceCategory? Category,
    DateTime? StartedAtUtc,
    DateTime? EndsAtUtc,
    Guid? CoverMediaId,
    bool RequiresSafeguarding,
    string? InternalNotes,
    IReadOnlyList<DriveCoordinatorInput>? Coordinators,
    IReadOnlyList<Guid>? VolunteerIds,
    IFormFile? CoverImage = null,
    string? CoverImageAlt = null)
{
    public IReadOnlyList<DriveCoordinatorInput> CoordinatorList => Coordinators ?? Array.Empty<DriveCoordinatorInput>();
    public IReadOnlyList<Guid> VolunteerIdList => VolunteerIds ?? Array.Empty<Guid>();
    /// <summary>Optional extra gallery photos uploaded with the form (up to 12 per save).</summary>
    public IReadOnlyList<IFormFile> GalleryImages { get; init; } = Array.Empty<IFormFile>();

    public static DriveInput Empty(IReadOnlyList<DriveCoordinatorInput>? coordinators = null, IReadOnlyList<Guid>? volunteers = null) =>
        new(string.Empty, null, null, null, null, null, null, null, null, false, null,
            coordinators ?? Array.Empty<DriveCoordinatorInput>(), volunteers ?? Array.Empty<Guid>());
}

public sealed record DriveCoordinatorInput(string? DisplayName, string? ContactEmail, string? Responsibility);

public sealed record DriveMediaInput(
    Guid MediaAssetId,
    string? Caption,
    int DisplayOrder,
    bool ShowsIdentifiablePeople,
    bool IncludesMinors,
    bool PublicationConsentVerified,
    string? ConsentReference,
    IFormFile? ImageFile = null)
{
    /// <summary>All image files selected at once; ImageFile stays for the single-file path.</summary>
    public IReadOnlyList<IFormFile> ImageFiles =>
        ImageFilesRaw is { Count: > 0 } ? ImageFilesRaw
        : ImageFile is not null ? new[] { ImageFile }
        : Array.Empty<IFormFile>();

    public IFormFileCollection? ImageFilesRaw { get; init; }
}

public sealed record DriveImpactInput(
    string Metric,
    string Value,
    string? Unit,
    string? SourceReference,
    bool IsVerified,
    bool CountsTowardTotals,
    string? DeduplicationKey);

public sealed record DriveParticipantInput(
    Guid? VolunteerId,
    Guid? HelpRequestId,
    string? ParticipantLabel,
    string? Role,
    DateTime? ParticipatedAtUtc,
    string? Notes);

public sealed record DriveActionResult(bool Success, Guid? Id, IReadOnlyList<string> Errors, IReadOnlyDictionary<string, string>? FieldErrors = null, string? Notice = null)
{
    public static DriveActionResult Ok(Guid id, string? notice = null) => new(true, id, Array.Empty<string>(), null, notice);
    public static DriveActionResult Fail(params string[] errors) => new(false, null, errors);
    public static DriveActionResult Fail(IReadOnlyDictionary<string, string> fieldErrors) =>
        new(false, null, fieldErrors.Values.ToList(), fieldErrors);
}

public sealed record DriveChangeResult(bool Success, string? Error, string? Notice = null)
{
    public static DriveChangeResult Ok(string? notice = null) => new(true, null, notice);
    public static DriveChangeResult Fail(string error) => new(false, error);
}

public interface IDriveAdminService
{
    Task<PagedResult<WelfareDrive>> SearchAsync(DriveListQuery query, CancellationToken ct = default);
    Task<WelfareDrive?> GetAsync(Guid id, CancellationToken ct = default);
    Task<DriveActionResult> CreateAsync(DriveInput input, CancellationToken ct = default);
    Task<DriveActionResult> UpdateAsync(Guid id, DriveInput input, CancellationToken ct = default);
    Task<DriveChangeResult> DeleteAsync(Guid id, CancellationToken ct = default);
    Task<DriveChangeResult> TransitionAsync(Guid id, DriveStatus target, CancellationToken ct = default);
    Task<DriveChangeResult> SetPublishedAsync(Guid id, bool published, CancellationToken ct = default);
    Task<DriveChangeResult> AddMediaAsync(Guid driveId, DriveMediaInput input, CancellationToken ct = default);
    Task<DriveChangeResult> RemoveMediaAsync(Guid driveId, Guid linkId, CancellationToken ct = default);
    Task<DriveChangeResult> AddImpactAsync(Guid driveId, DriveImpactInput input, CancellationToken ct = default);
    Task<DriveChangeResult> RemoveImpactAsync(Guid driveId, Guid impactId, CancellationToken ct = default);
    Task<DriveChangeResult> AddParticipantAsync(Guid driveId, DriveParticipantInput input, CancellationToken ct = default);
    Task<DriveChangeResult> RemoveParticipantAsync(Guid driveId, Guid participationId, CancellationToken ct = default);
    Task<IReadOnlyList<Volunteer>> VolunteerOptionsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MediaAsset>> MediaOptionsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<HelpRequest>> HelpRequestOptionsAsync(CancellationToken ct = default);
}
