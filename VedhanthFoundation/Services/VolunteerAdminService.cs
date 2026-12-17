using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.Services;

public class VolunteerAdminService : IVolunteerAdminService
{
    private readonly ApplicationDbContext _db;
    private readonly IAuditService _audit;
    private readonly IReferenceNumberService _references;
    private readonly ILogger<VolunteerAdminService> _logger;

    public VolunteerAdminService(ApplicationDbContext db, IAuditService audit, IReferenceNumberService references, ILogger<VolunteerAdminService> logger)
    {
        _db = db;
        _audit = audit;
        _references = references;
        _logger = logger;
    }

    public async Task<(bool Ok, string? Error, Guid? Id)> CreateAsync(VolunteerAdminInput input, Guid userId, CancellationToken ct = default)
    {
        var errors = Validate(input);
        if (errors.Count > 0) return (false, errors[0], null);

        try
        {
            var volunteer = new Volunteer
            {
                ReferenceNumber = _references.NextVolunteerReference(),
                AppliedAtUtc = DateTime.UtcNow,
                Status = input.Status,
                ConsentGiven = input.ConsentGiven,
                ConsentAtUtc = input.ConsentGiven ? DateTime.UtcNow : null,
                ApprovedAtUtc = input.Status is VolunteerStatus.Active or VolunteerStatus.Approved ? DateTime.UtcNow : null,
                ApprovedByUserId = input.Status is VolunteerStatus.Active or VolunteerStatus.Approved ? userId.ToString() : null
            };
            ApplyProfile(volunteer, input);
            volunteer.StatusHistory.Add(new VolunteerStatusHistory
            {
                FromStatus = input.Status,
                ToStatus = input.Status,
                Note = "Volunteer added by administrator"
            });

            _db.Volunteers.Add(volunteer);
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.Create, nameof(Volunteer), volunteer.Id.ToString(),
                $"Volunteer {volunteer.ReferenceNumber} added by administrator", ct: ct);
            return (true, null, volunteer.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Admin volunteer create failed.");
            return (false, "The volunteer could not be saved right now. Please try again.", null);
        }
    }

    public async Task<(bool Ok, string? Error)> UpdateAsync(Guid id, VolunteerAdminInput input, Guid userId, CancellationToken ct = default)
    {
        var errors = Validate(input);
        if (errors.Count > 0) return (false, errors[0]);

        var volunteer = await _db.Volunteers.FirstOrDefaultAsync(v => v.Id == id, ct);
        if (volunteer is null) return (false, "Volunteer not found.");

        try
        {
            var previousStatus = volunteer.Status;
            ApplyProfile(volunteer, input);

            if (input.ConsentGiven && !volunteer.ConsentGiven) volunteer.ConsentAtUtc = DateTime.UtcNow;
            volunteer.ConsentGiven = input.ConsentGiven;
            if (!input.ConsentGiven) volunteer.ConsentAtUtc = null;

            if (input.Status != previousStatus)
            {
                volunteer.Status = input.Status;
                if (input.Status is VolunteerStatus.Active or VolunteerStatus.Approved)
                {
                    volunteer.ApprovedAtUtc ??= DateTime.UtcNow;
                    volunteer.ApprovedByUserId ??= userId.ToString();
                }
                volunteer.StatusHistory.Add(new VolunteerStatusHistory
                {
                    FromStatus = previousStatus,
                    ToStatus = input.Status,
                    Note = "Updated by administrator"
                });
            }

            await _db.SaveChangesAsync(ct);
            await _audit.LogAsync(AuditAction.Update, nameof(Volunteer), volunteer.Id.ToString(),
                $"Volunteer {volunteer.ReferenceNumber} updated", ct: ct);
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Admin volunteer update failed for {VolunteerId}.", id);
            return (false, "The volunteer could not be updated right now. Please try again.");
        }
    }

    public async Task<(bool Ok, string? Error)> DeleteAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        var volunteer = await _db.Volunteers
            .Include(v => v.Assignments)
            .Include(v => v.Attendance)
            .FirstOrDefaultAsync(v => v.Id == id, ct);
        if (volunteer is null) return (false, "Volunteer not found.");

        if (volunteer.Assignments.Count > 0 || volunteer.Attendance.Count > 0)
            return (false, "This volunteer has assignments or attendance records, so they cannot be deleted. Set their status to Inactive or Rejected instead.");

        try
        {
            var reference = volunteer.ReferenceNumber;
            var name = volunteer.FullName;
            _db.Volunteers.Remove(volunteer);
            await _db.SaveChangesAsync(ct);
            await _audit.LogAsync(AuditAction.Delete, nameof(Volunteer), id.ToString(),
                $"Volunteer {reference} ({name}) deleted", ct: ct);
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Admin volunteer delete failed for {VolunteerId}.", id);
            return (false, "The volunteer could not be deleted right now. Please try again.");
        }
    }

    private static List<string> Validate(VolunteerAdminInput input)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(input.FullName) || input.FullName.Trim().Length < 3)
            errors.Add("Enter the volunteer's full name (at least 3 characters).");
        else if (input.FullName.Trim().Length > 200)
            errors.Add("Full name must be 200 characters or fewer.");
        if (string.IsNullOrWhiteSpace(input.Phone) || input.Phone.Trim().Length < 7)
            errors.Add("Enter a contact phone number (at least 7 digits).");
        else if (input.Phone.Trim().Length > 40)
            errors.Add("Phone number must be 40 characters or fewer.");
        if (!string.IsNullOrWhiteSpace(input.Email) && !System.Text.RegularExpressions.Regex.IsMatch(input.Email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            errors.Add("Enter a valid email address, or leave it blank.");
        if (input.Age is < 16 or > 100) errors.Add("Age must be between 16 and 100, or left blank.");
        if (!Enum.IsDefined(input.Gender)) errors.Add("Choose a valid gender option.");
        if (!Enum.IsDefined(input.ParticipationMethod)) errors.Add("Choose a valid participation method.");
        if (!Enum.IsDefined(input.Status)) errors.Add("Choose a valid volunteer status.");
        if (input.City is not null && input.City.Trim().Length > 120) errors.Add("City must be 120 characters or fewer.");
        if (input.State is not null && input.State.Trim().Length > 120) errors.Add("State must be 120 characters or fewer.");
        if (input.Occupation is not null && input.Occupation.Trim().Length > 160) errors.Add("Occupation must be 160 characters or fewer.");
        if (input.PreferredServiceArea is not null && input.PreferredServiceArea.Trim().Length > 300) errors.Add("Preferred service area must be 300 characters or fewer.");
        if (input.AvailabilityNote is not null && input.AvailabilityNote.Trim().Length > 500) errors.Add("Availability note must be 500 characters or fewer.");
        if (input.Motivation is not null && input.Motivation.Trim().Length > 2000) errors.Add("Motivation must be 2000 characters or fewer.");
        return errors;
    }

    private static void ApplyProfile(Volunteer volunteer, VolunteerAdminInput input)
    {
        volunteer.FullName = input.FullName.Trim();
        volunteer.Phone = input.Phone.Trim();
        volunteer.Email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim();
        volunteer.City = string.IsNullOrWhiteSpace(input.City) ? null : input.City.Trim();
        volunteer.State = string.IsNullOrWhiteSpace(input.State) ? null : input.State.Trim();
        volunteer.Age = input.Age;
        volunteer.Gender = input.Gender;
        volunteer.Occupation = string.IsNullOrWhiteSpace(input.Occupation) ? null : input.Occupation.Trim();
        volunteer.Motivation = string.IsNullOrWhiteSpace(input.Motivation) ? null : input.Motivation.Trim();
        volunteer.PreferredServiceArea = string.IsNullOrWhiteSpace(input.PreferredServiceArea) ? null : input.PreferredServiceArea.Trim();
        volunteer.ParticipationMethod = input.ParticipationMethod;
        volunteer.AvailabilityNote = string.IsNullOrWhiteSpace(input.AvailabilityNote) ? null : input.AvailabilityNote.Trim();
    }

    public async Task<PagedResult<VolunteerListItem>> SearchAsync(VolunteerQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        try
        {
            var volunteers = _db.Volunteers.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.Trim();
                volunteers = volunteers.Where(v =>
                    v.FullName.Contains(term) ||
                    v.ReferenceNumber.Contains(term) ||
                    v.Phone.Contains(term) ||
                    (v.Email != null && v.Email.Contains(term)) ||
                    (v.City != null && v.City.Contains(term)));
            }

            if (query.Status is { } status) volunteers = volunteers.Where(v => v.Status == status);
            if (!string.IsNullOrWhiteSpace(query.ServiceArea)) volunteers = volunteers.Where(v => v.PreferredServiceArea == query.ServiceArea);
            if (query.Method is { } method) volunteers = volunteers.Where(v => v.ParticipationMethod == method);
            if (query.SafeguardingCleared is { } cleared) volunteers = volunteers.Where(v => v.SafeguardingCleared == cleared);
            if (!string.IsNullOrWhiteSpace(query.Skill)) volunteers = volunteers.Where(v => v.Skills.Any(s => s.SkillName == query.Skill));

            var total = await volunteers.CountAsync(ct);
            var items = await volunteers
                .OrderByDescending(v => v.AppliedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(v => new VolunteerListItem(
                    v.Id,
                    v.ReferenceNumber,
                    v.FullName,
                    v.Phone,
                    v.City,
                    v.PreferredServiceArea,
                    v.Status,
                    v.AppliedAtUtc))
                .ToListAsync(ct);

            return new PagedResult<VolunteerListItem>(items, page, pageSize, total);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Volunteer search failed.");
            return new PagedResult<VolunteerListItem>(Array.Empty<VolunteerListItem>(), page, pageSize, 0);
        }
    }

    public async Task<VolunteerProfileView?> GetProfileAsync(Guid id, CancellationToken ct = default)
    {
        try
        {
            var volunteer = await _db.Volunteers.AsNoTracking()
                .Include(v => v.Skills)
                .Include(v => v.Availability)
                .Include(v => v.Assignments)
                .Include(v => v.Attendance)
                .Include(v => v.StatusHistory)
                .FirstOrDefaultAsync(v => v.Id == id, ct);

            if (volunteer is null) return null;

            var verifiedHours = volunteer.Attendance
                .Where(a => a.IsVerified && a.Status == VolunteerAttendanceStatus.Present)
                .Sum(a => a.Hours);

            return new VolunteerProfileView(
                volunteer,
                volunteer.Assignments.OrderByDescending(a => a.ScheduledAtUtc).ToList(),
                volunteer.Attendance.OrderByDescending(a => a.AttendanceDate).ToList(),
                volunteer.StatusHistory.OrderByDescending(h => h.CreatedAtUtc).ToList(),
                verifiedHours);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Volunteer profile load failed.");
            return null;
        }
    }

    public async Task<(bool Ok, string? Error)> SetSkillsAsync(Guid id, IReadOnlyList<string> skills, Guid userId, CancellationToken ct = default)
    {
        var volunteer = await _db.Volunteers.Include(v => v.Skills).FirstOrDefaultAsync(v => v.Id == id, ct);
        if (volunteer is null) return (false, "Volunteer not found.");

        var cleaned = skills
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(20)
            .ToList();

        _db.VolunteerSkills.RemoveRange(volunteer.Skills);
        volunteer.Skills.Clear();
        foreach (var skill in cleaned) volunteer.Skills.Add(new VolunteerSkill { SkillName = skill });

        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(AuditAction.Update, nameof(Volunteer), id.ToString(), $"Skills updated ({cleaned.Count})", null, ct);
        return (true, null);
    }

    public async Task<(bool Ok, string? Error)> SetAvailabilityAsync(Guid id, IReadOnlyList<VolunteerAvailabilityInput> slots, string? note, Guid userId, CancellationToken ct = default)
    {
        var volunteer = await _db.Volunteers.Include(v => v.Availability).FirstOrDefaultAsync(v => v.Id == id, ct);
        if (volunteer is null) return (false, "Volunteer not found.");

        _db.VolunteerAvailabilities.RemoveRange(volunteer.Availability);
        volunteer.Availability.Clear();

        foreach (var slot in slots.Take(7))
        {
            volunteer.Availability.Add(new VolunteerAvailability
            {
                DayOfWeek = slot.DayOfWeek,
                FromTime = slot.FromTime,
                ToTime = slot.ToTime,
                IsFlexible = slot.IsFlexible
            });
        }

        volunteer.AvailabilityNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(AuditAction.Update, nameof(Volunteer), id.ToString(), "Availability updated", null, ct);
        return (true, null);
    }

    public async Task<(bool Ok, string? Error)> AssignAsync(Guid id, VolunteerAssignmentInput input, Guid userId, string userName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(input.Title)) return (false, "Give the assignment a title.");

        var volunteer = await _db.Volunteers.Include(v => v.Assignments).FirstOrDefaultAsync(v => v.Id == id, ct);
        if (volunteer is null) return (false, "Volunteer not found.");

        if (volunteer.Status is not (VolunteerStatus.Approved or VolunteerStatus.Active))
            return (false, "Approve the volunteer before assigning work.");

        WelfareDrive? drive = null;
        if (input.DriveId is { } driveId)
        {
            drive = await _db.WelfareDrives.FirstOrDefaultAsync(d => d.Id == driveId, ct);
            if (drive is null) return (false, "That welfare activity no longer exists.");
            if (drive.RequiresSafeguarding && !volunteer.SafeguardingCleared)
                return (false, "This activity needs safeguarding clearance before an assignment can be made.");
        }

        if (input.ScheduledAtUtc is { } scheduled)
        {
            var windowStart = scheduled.AddHours(-2);
            var windowEnd = scheduled.AddHours(2);
            var clash = volunteer.Assignments.Any(a =>
                a.Status == VolunteerAssignmentStatus.Assigned &&
                a.ScheduledAtUtc is { } other &&
                other >= windowStart && other <= windowEnd);
            if (clash) return (false, "This volunteer already has an assignment within two hours of that time.");
        }

        volunteer.Assignments.Add(new VolunteerAssignment
        {
            DriveId = drive?.Id,
            Title = input.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(),
            ScheduledAtUtc = input.ScheduledAtUtc,
            Status = VolunteerAssignmentStatus.Assigned,
            AssignedByUserId = userId.ToString()
        });

        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(AuditAction.Create, nameof(VolunteerAssignment), id.ToString(), $"Assigned: {input.Title}", null, ct);
        return (true, null);
    }

    public async Task<(bool Ok, string? Error)> RecordAttendanceAsync(Guid id, VolunteerAttendanceInput input, Guid userId, CancellationToken ct = default)
    {
        if (input.Date > DateOnly.FromDateTime(DateTime.UtcNow)) return (false, "Attendance cannot be recorded for a future date.");
        if (input.Hours is < 0 or > 24) return (false, "Hours must be between 0 and 24.");

        var volunteer = await _db.Volunteers.FirstOrDefaultAsync(v => v.Id == id, ct);
        if (volunteer is null) return (false, "Volunteer not found.");

        _db.VolunteerAttendances.Add(new VolunteerAttendance
        {
            VolunteerId = id,
            AssignmentId = input.AssignmentId,
            DriveId = input.DriveId,
            AttendanceDate = input.Date,
            Hours = input.Hours,
            Status = input.Status,
            Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim(),
            IsVerified = false
        });

        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(AuditAction.Create, nameof(VolunteerAttendance), id.ToString(), $"Attendance {input.Date:yyyy-MM-dd} ({input.Hours}h)", null, ct);
        return (true, null);
    }

    public async Task<(bool Ok, string? Error)> VerifyAttendanceAsync(Guid attendanceId, bool verified, Guid userId, CancellationToken ct = default)
    {
        var entry = await _db.VolunteerAttendances.FirstOrDefaultAsync(a => a.Id == attendanceId, ct);
        if (entry is null) return (false, "Attendance entry not found.");

        entry.IsVerified = verified;
        entry.VerifiedByUserId = verified ? userId.ToString() : null;
        entry.VerifiedAtUtc = verified ? DateTime.UtcNow : null;

        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(AuditAction.Update, nameof(VolunteerAttendance), attendanceId.ToString(), verified ? "Hours verified" : "Hours verification withdrawn", null, ct);
        return (true, null);
    }

    public async Task<(bool Ok, string? Error)> SetSafeguardingAsync(Guid id, bool cleared, string? note, Guid userId, CancellationToken ct = default)
    {
        var volunteer = await _db.Volunteers.FirstOrDefaultAsync(v => v.Id == id, ct);
        if (volunteer is null) return (false, "Volunteer not found.");

        volunteer.SafeguardingCleared = cleared;
        volunteer.SafeguardingClearedAtUtc = cleared ? DateTime.UtcNow : null;
        volunteer.SafeguardingClearedByUserId = cleared ? userId.ToString() : null;
        volunteer.SafeguardingNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(AuditAction.Update, nameof(Volunteer), id.ToString(), cleared ? "Safeguarding clearance recorded" : "Safeguarding clearance withdrawn", null, ct);
        return (true, null);
    }

    public async Task<string> ExportCsvAsync(VolunteerQuery query, CancellationToken ct = default)
    {
        var exportQuery = query with { Page = 1, PageSize = 5000 };
        var rows = await SearchAsync(exportQuery, ct);

        var builder = new System.Text.StringBuilder();
        builder.AppendLine("Reference,Name,Phone,Email,City,ServiceArea,Participation,Status,AppliedOn");
        foreach (var row in rows.Items)
        {
            builder.AppendLine(string.Join(',',
                Csv(row.ReferenceNumber),
                Csv(row.FullName),
                Csv(row.Phone),
                Csv(string.Empty),
                Csv(row.City ?? string.Empty),
                Csv(row.PreferredServiceArea ?? string.Empty),
                Csv(string.Empty),
                Csv(row.Status.ToString()),
                Csv(row.AppliedAtUtc.ToString("yyyy-MM-dd"))));
        }

        await _audit.LogAsync(AuditAction.Export, nameof(Volunteer), null, $"Volunteer export ({rows.Items.Count} rows)", null, ct);
        return builder.ToString();
    }

    private static string Csv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
