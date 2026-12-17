using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.ViewModels;

public class VolunteerFormViewModel
{
    public Guid? Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? City { get; set; }
    public string? State { get; set; }
    public int? Age { get; set; }
    public Gender Gender { get; set; } = Gender.NotSpecified;
    public string? Occupation { get; set; }
    public string? Motivation { get; set; }
    public string? PreferredServiceArea { get; set; }
    public PreferredParticipationMethod ParticipationMethod { get; set; } = PreferredParticipationMethod.NotSpecified;
    public string? AvailabilityNote { get; set; }
    public bool ConsentGiven { get; set; }
    public VolunteerStatus Status { get; set; } = VolunteerStatus.Applied;

    public bool IsEdit => Id is not null;

    public VolunteerAdminInput ToInput() => new(
        FullName, Email, Phone, City, State, Age, Gender, Occupation, Motivation,
        PreferredServiceArea, ParticipationMethod, AvailabilityNote, ConsentGiven, Status);

    public static VolunteerFormViewModel FromVolunteer(Volunteer v) => new()
    {
        Id = v.Id,
        FullName = v.FullName,
        Email = v.Email,
        Phone = v.Phone,
        City = v.City,
        State = v.State,
        Age = v.Age,
        Gender = v.Gender,
        Occupation = v.Occupation,
        Motivation = v.Motivation,
        PreferredServiceArea = v.PreferredServiceArea,
        ParticipationMethod = v.ParticipationMethod,
        AvailabilityNote = v.AvailabilityNote,
        ConsentGiven = v.ConsentGiven,
        Status = v.Status
    };
}
