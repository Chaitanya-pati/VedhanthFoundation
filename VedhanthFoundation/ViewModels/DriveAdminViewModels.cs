using Microsoft.AspNetCore.Http;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.ViewModels;

public class DriveFormViewModel
{
    public DriveInput Drive { get; set; } = DriveInput.Empty();
    public Guid? CoverMediaId => Drive.CoverMediaId;

    public static DriveFormViewModel From(WelfareDrive drive) => new()
    {
        Drive = new DriveInput(
            drive.Title,
            drive.Tagline,
            drive.Summary,
            drive.Story,
            drive.Location,
            drive.Category,
            drive.StartedAtUtc,
            drive.EndsAtUtc,
            drive.CoverMediaId,
            drive.RequiresSafeguarding,
            drive.InternalNotes,
            drive.Coordinators
                .OrderBy(c => c.DisplayName)
                .Select(c => new DriveCoordinatorInput(c.DisplayName, c.ContactEmail, c.Responsibility))
                .ToList(),
            drive.Participants
                .Where(p => p.VolunteerId is not null)
                .Select(p => p.VolunteerId!.Value)
                .ToList())
    };
}

public class DriveMediaFormViewModel
{
    public Guid MediaAssetId { get; set; }
    public string? Caption { get; set; }
    public int DisplayOrder { get; set; }
    public bool ShowsIdentifiablePeople { get; set; }
    public bool IncludesMinors { get; set; }
    public bool PublicationConsentVerified { get; set; }
    public string? ConsentReference { get; set; }
    public IFormFile? ImageFile { get; set; }
    public IFormFileCollection? ImageFiles { get; set; }

    public DriveMediaInput ToInput() => new(MediaAssetId, Caption, DisplayOrder, ShowsIdentifiablePeople, IncludesMinors, PublicationConsentVerified, ConsentReference, ImageFile)
    {
        ImageFilesRaw = ImageFiles
    };
}

public class DriveImpactFormViewModel
{
    public string? Metric { get; set; }
    public string? Value { get; set; }
    public string? Unit { get; set; }
    public string? SourceReference { get; set; }
    public bool IsVerified { get; set; }
    public bool CountsTowardTotals { get; set; }
    public string? DeduplicationKey { get; set; }

    public DriveImpactInput ToInput() => new(Metric ?? string.Empty, Value ?? string.Empty, Unit, SourceReference, IsVerified, CountsTowardTotals, DeduplicationKey);
}

public class DriveParticipantFormViewModel
{
    public Guid? VolunteerId { get; set; }
    public Guid? HelpRequestId { get; set; }
    public string? ParticipantLabel { get; set; }
    public string? Role { get; set; }
    public DateTime? ParticipatedAtUtc { get; set; }
    public string? Notes { get; set; }

    public DriveParticipantInput ToInput() => new(VolunteerId, HelpRequestId, ParticipantLabel, Role, ParticipatedAtUtc, Notes);
}
