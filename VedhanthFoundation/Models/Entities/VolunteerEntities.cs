using System.ComponentModel.DataAnnotations;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Models.Entities;

public class Volunteer : ConcurrencyTrackedEntity
{
    [MaxLength(40)] public string ReferenceNumber { get; set; } = string.Empty;
    [MaxLength(200)] public string FullName { get; set; } = string.Empty;
    [MaxLength(200)] public string? Email { get; set; }
    [MaxLength(40)] public string Phone { get; set; } = string.Empty;
    [MaxLength(120)] public string? City { get; set; }
    [MaxLength(120)] public string? State { get; set; }
    public int? Age { get; set; }
    public Gender Gender { get; set; } = Gender.NotSpecified;
    [MaxLength(160)] public string? Occupation { get; set; }
    [MaxLength(2000)] public string? Motivation { get; set; }
    [MaxLength(300)] public string? PreferredServiceArea { get; set; }
    public bool ConsentGiven { get; set; }
    public DateTime? ConsentAtUtc { get; set; }
    public PreferredParticipationMethod ParticipationMethod { get; set; } = PreferredParticipationMethod.NotSpecified;
    [MaxLength(500)] public string? AvailabilityNote { get; set; }
    public bool SafeguardingCleared { get; set; }
    public DateTime? SafeguardingClearedAtUtc { get; set; }
    [MaxLength(450)] public string? SafeguardingClearedByUserId { get; set; }
    [MaxLength(1000)] public string? SafeguardingNote { get; set; }
    public VolunteerStatus Status { get; set; } = VolunteerStatus.Applied;
    public DateTime AppliedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAtUtc { get; set; }
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public Guid? CoordinatorId { get; set; }
    public ApplicationUser? Coordinator { get; set; }
    public ICollection<VolunteerSkill> Skills { get; set; } = new List<VolunteerSkill>();
    public ICollection<VolunteerAvailability> Availability { get; set; } = new List<VolunteerAvailability>();
    public ICollection<VolunteerAssignment> Assignments { get; set; } = new List<VolunteerAssignment>();
    public ICollection<VolunteerAttendance> Attendance { get; set; } = new List<VolunteerAttendance>();
    public ICollection<VolunteerStatusHistory> StatusHistory { get; set; } = new List<VolunteerStatusHistory>();
}

public class VolunteerSkill : BaseEntity
{
    public Guid VolunteerId { get; set; }
    public Volunteer Volunteer { get; set; } = null!;
    [MaxLength(120)] public string SkillName { get; set; } = string.Empty;
    [MaxLength(40)] public string? ProficiencyLevel { get; set; }
    [MaxLength(200)] public string? Notes { get; set; }
}

public class VolunteerAvailability : BaseEntity
{
    public Guid VolunteerId { get; set; }
    public Volunteer Volunteer { get; set; } = null!;
    [MaxLength(20)] public string DayOfWeek { get; set; } = string.Empty;
    public TimeOnly? FromTime { get; set; }
    public TimeOnly? ToTime { get; set; }
    public bool IsFlexible { get; set; }
}

public class VolunteerAssignment : ConcurrencyTrackedEntity
{
    public Guid VolunteerId { get; set; }
    public Volunteer Volunteer { get; set; } = null!;
    public Guid? DriveId { get; set; }
    public WelfareDrive? Drive { get; set; }
    [MaxLength(300)] public string Title { get; set; } = string.Empty;
    [MaxLength(2000)] public string? Description { get; set; }
    public DateTime? ScheduledAtUtc { get; set; }
    public VolunteerAssignmentStatus Status { get; set; } = VolunteerAssignmentStatus.Assigned;
    [MaxLength(450)] public string? AssignedByUserId { get; set; }
    [MaxLength(1000)] public string? CompletionNotes { get; set; }
}

public class VolunteerAttendance : ConcurrencyTrackedEntity
{
    public Guid VolunteerId { get; set; }
    public Volunteer Volunteer { get; set; } = null!;
    public Guid? AssignmentId { get; set; }
    public VolunteerAssignment? Assignment { get; set; }
    public Guid? DriveId { get; set; }
    public WelfareDrive? Drive { get; set; }
    public DateOnly AttendanceDate { get; set; }
    public decimal Hours { get; set; }
    public VolunteerAttendanceStatus Status { get; set; } = VolunteerAttendanceStatus.Present;
    public bool IsVerified { get; set; }
    [MaxLength(450)] public string? VerifiedByUserId { get; set; }
    public DateTime? VerifiedAtUtc { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
}

public class VolunteerStatusHistory : BaseEntity
{
    public Guid VolunteerId { get; set; }
    public Volunteer Volunteer { get; set; } = null!;
    public VolunteerStatus FromStatus { get; set; }
    public VolunteerStatus ToStatus { get; set; }
    [MaxLength(1000)] public string? Note { get; set; }
    [MaxLength(450)] public string? ChangedByUserId { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
}
