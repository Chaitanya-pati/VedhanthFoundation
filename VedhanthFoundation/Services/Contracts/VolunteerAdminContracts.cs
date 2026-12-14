using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Services.Contracts;

public sealed record VolunteerQuery(
    string? Search = null,
    VolunteerStatus? Status = null,
    string? ServiceArea = null,
    string? Skill = null,
    PreferredParticipationMethod? Method = null,
    bool? SafeguardingCleared = null,
    int Page = 1,
    int PageSize = 20);

public sealed record VolunteerProfileView(
    Volunteer Volunteer,
    IReadOnlyList<VolunteerAssignment> Assignments,
    IReadOnlyList<VolunteerAttendance> Attendance,
    IReadOnlyList<VolunteerStatusHistory> StatusHistory,
    decimal VerifiedHours);

public sealed record VolunteerAssignmentInput(
    Guid? DriveId,
    string Title,
    DateTime? ScheduledAtUtc,
    string? Description);

public sealed record VolunteerAttendanceInput(
    DateOnly Date,
    decimal Hours,
    VolunteerAttendanceStatus Status,
    string? Notes,
    Guid? AssignmentId = null,
    Guid? DriveId = null);

public sealed record VolunteerAvailabilityInput(
    string DayOfWeek,
    TimeOnly? FromTime,
    TimeOnly? ToTime,
    bool IsFlexible);

public interface IVolunteerAdminService
{
    Task<PagedResult<VolunteerListItem>> SearchAsync(VolunteerQuery query, CancellationToken ct = default);
    Task<VolunteerProfileView?> GetProfileAsync(Guid id, CancellationToken ct = default);
    Task<(bool Ok, string? Error)> SetSkillsAsync(Guid id, IReadOnlyList<string> skills, Guid userId, CancellationToken ct = default);
    Task<(bool Ok, string? Error)> SetAvailabilityAsync(Guid id, IReadOnlyList<VolunteerAvailabilityInput> slots, string? note, Guid userId, CancellationToken ct = default);
    Task<(bool Ok, string? Error)> AssignAsync(Guid id, VolunteerAssignmentInput input, Guid userId, string userName, CancellationToken ct = default);
    Task<(bool Ok, string? Error)> RecordAttendanceAsync(Guid id, VolunteerAttendanceInput input, Guid userId, CancellationToken ct = default);
    Task<(bool Ok, string? Error)> VerifyAttendanceAsync(Guid attendanceId, bool verified, Guid userId, CancellationToken ct = default);
    Task<(bool Ok, string? Error)> SetSafeguardingAsync(Guid id, bool cleared, string? note, Guid userId, CancellationToken ct = default);
    Task<string> ExportCsvAsync(VolunteerQuery query, CancellationToken ct = default);
}
