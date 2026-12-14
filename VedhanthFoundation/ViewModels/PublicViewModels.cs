using System.ComponentModel.DataAnnotations;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.ViewModels;

public class HomePageViewModel
{
    public HomeContent Content { get; set; } = null!;
    public IReadOnlyList<FundraisingCampaign> Campaigns { get; set; } = Array.Empty<FundraisingCampaign>();
    public IReadOnlyList<WelfareDrive> Activities { get; set; } = Array.Empty<WelfareDrive>();
}

public class AboutPageViewModel
{
    public AboutContent Content { get; set; } = null!;
}

public class ServiceDetailViewModel
{
    public WelfareService Service { get; set; } = null!;
    public IReadOnlyList<WelfareService> Others { get; set; } = Array.Empty<WelfareService>();
}

public class CampaignListViewModel
{
    public PagedResult<FundraisingCampaign> Campaigns { get; set; } = new(Array.Empty<FundraisingCampaign>(), 1, 9, 0);
}

public class CampaignDetailViewModel
{
    public FundraisingCampaign Campaign { get; set; } = null!;
    public DonationFormModel Form { get; set; } = new();
    public decimal ProgressPercent => Campaign.TargetAmount <= 0 ? 0 : Math.Min(100, Math.Round(Campaign.RaisedAmount / Campaign.TargetAmount * 100, 1));
}

public class ActivityListViewModel
{
    public PagedResult<WelfareDrive> Activities { get; set; } = new(Array.Empty<WelfareDrive>(), 1, 9, 0);
    public IReadOnlyList<WelfareDrive> Upcoming { get; set; } = Array.Empty<WelfareDrive>();
    public IReadOnlyList<WelfareDrive> Completed { get; set; } = Array.Empty<WelfareDrive>();
}

public class ActivityDetailViewModel
{
    public WelfareDrive Activity { get; set; } = null!;
    public IReadOnlyList<WelfareDrive> Related { get; set; } = Array.Empty<WelfareDrive>();
}

public class TransparencyPageViewModel
{
    public TransparencyContent Content { get; set; } = null!;
}

public class ContactPageViewModel
{
    public ContactContent Content { get; set; } = null!;
}

public class GalleryPageViewModel
{
    public IReadOnlyList<GalleryItem> Items { get; set; } = Array.Empty<GalleryItem>();
}

public sealed record GalleryItem(string Src, string Alt, string? Caption, string? Credit);

public class PolicyPageViewModel
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public IReadOnlyList<string> Sections { get; set; } = Array.Empty<string>();
    public bool IsDraft { get; set; } = true;
}

public class HelpRequestPageViewModel
{
    public HelpRequestFormModel Form { get; set; } = new();
    public string? ReferenceNumber { get; set; }
    public string? TrackingToken { get; set; }
}

public class TrackPageViewModel
{
    public string Reference { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public HelpRequestTrackingView? Result { get; set; }
    public string? Error { get; set; }
    public bool Searched { get; set; }
}

public class VolunteerPageViewModel
{
    public VolunteerFormModel Form { get; set; } = new();
    public string? ReferenceNumber { get; set; }
}

public class DonatePageViewModel
{
    public DonationFormModel Form { get; set; } = new();
    public IReadOnlyList<FundraisingCampaign> Campaigns { get; set; } = Array.Empty<FundraisingCampaign>();
    public string? ReferenceNumber { get; set; }
}

/* ------------------------------ form models ------------------------------ */

public class HelpRequestFormModel
{
    [Required(ErrorMessage = "Please enter the applicant's full name.")]
    [StringLength(200, MinimumLength = 3)]
    [Display(Name = "Applicant full name")]
    public string ApplicantName { get; set; } = string.Empty;

    [Required(ErrorMessage = "A contact phone number is required.")]
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [Display(Name = "Contact phone")]
    public string ApplicantPhone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [Display(Name = "Email (optional)")]
    public string? ApplicantEmail { get; set; }

    [Range(0, 120, ErrorMessage = "Enter a valid age.")]
    [Display(Name = "Age (optional)")]
    public int? ApplicantAge { get; set; }

    [Display(Name = "Gender")]
    public Gender Gender { get; set; } = Gender.NotSpecified;

    [Display(Name = "Guardian or representative name")]
    public string? GuardianName { get; set; }

    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [Display(Name = "Guardian phone")]
    public string? GuardianPhone { get; set; }

    [Display(Name = "Relationship")]
    public string? GuardianRelation { get; set; }

    [Display(Name = "Address")]
    public string? AddressLine1 { get; set; }

    [Display(Name = "City or village")]
    public string? City { get; set; }

    [Display(Name = "District / State")]
    public string? State { get; set; }

    [Display(Name = "PIN code")]
    public string? PostalCode { get; set; }

    [Required(ErrorMessage = "Please choose the type of assistance needed.")]
    [Display(Name = "Assistance category")]
    public AssistanceCategory Category { get; set; } = AssistanceCategory.ElderlyCare;

    [Display(Name = "Urgency")]
    public UrgencyLevel Urgency { get; set; } = UrgencyLevel.Normal;

    [Required(ErrorMessage = "Please describe the situation.")]
    [StringLength(4000, MinimumLength = 20, ErrorMessage = "Please describe the situation in at least 20 characters.")]
    [Display(Name = "What is the situation?")]
    public string RequestSummary { get; set; } = string.Empty;

    [StringLength(8000)]
    [Display(Name = "Household details (optional)")]
    public string? HouseholdDetails { get; set; }

    [StringLength(8000)]
    [Display(Name = "Assistance required (optional)")]
    public string? AssistanceRequired { get; set; }

    [Display(Name = "Preferred contact method")]
    public ContactPreference PreferredContact { get; set; } = ContactPreference.Phone;

    [Range(typeof(bool), "true", "true", ErrorMessage = "Consent is required before submitting.")]
    [Display(Name = "Consent")]
    public bool ConsentGiven { get; set; }

    public HelpRequestInput ToInput() => new(
        ApplicantName, ApplicantPhone, ApplicantEmail, ApplicantAge, Gender,
        GuardianName, GuardianPhone, GuardianRelation, AddressLine1, City, State, PostalCode,
        Category, Urgency, RequestSummary, HouseholdDetails, AssistanceRequired, PreferredContact, ConsentGiven);
}

public class VolunteerFormModel
{
    [Required(ErrorMessage = "Please enter your full name.")]
    [StringLength(200, MinimumLength = 3)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "A contact phone number is required.")]
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [Display(Name = "Phone")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [Display(Name = "Email (optional)")]
    public string? Email { get; set; }

    [Display(Name = "City or village")]
    public string? City { get; set; }

    [Display(Name = "State")]
    public string? State { get; set; }

    [Range(16, 100, ErrorMessage = "Volunteers must be 16 or older.")]
    [Display(Name = "Age")]
    public int? Age { get; set; }

    [Display(Name = "Gender")]
    public Gender Gender { get; set; } = Gender.NotSpecified;

    [Display(Name = "Occupation")]
    public string? Occupation { get; set; }

    [Display(Name = "Preferred service area")]
    public string? PreferredServiceArea { get; set; }

    [StringLength(2000)]
    [Display(Name = "Why would you like to volunteer?")]
    public string? Motivation { get; set; }

    [Display(Name = "Skills")]
    public string? SkillsCsv { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "Consent is required to register.")]
    [Display(Name = "Consent")]
    public bool ConsentGiven { get; set; }

    [Display(Name = "Preferred participation")]
    public PreferredParticipationMethod ParticipationMethod { get; set; } = PreferredParticipationMethod.Either;

    [StringLength(500)]
    [Display(Name = "When are you usually available?")]
    public string? AvailabilityNote { get; set; }

    public VolunteerInput ToInput() => new(
        FullName, Phone, Email, City, State, Age, Gender, Occupation, PreferredServiceArea, Motivation,
        (SkillsCsv ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        ConsentGiven, ParticipationMethod, AvailabilityNote);
}

public class DonationFormModel
{
    [Range(1, 10000000, ErrorMessage = "Enter an amount between INR 1 and INR 1,00,00,000.")]
    [Display(Name = "Amount (INR)")]
    public decimal Amount { get; set; } = 1000m;

    public Guid? CampaignId { get; set; }

    [Required(ErrorMessage = "Please enter the donor name.")]
    [StringLength(200)]
    [Display(Name = "Your name")]
    public string DonorName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [Display(Name = "Phone")]
    public string? Phone { get; set; }

    [Display(Name = "PAN (for 80G receipt)")]
    public string? PanNumber { get; set; }

    [Display(Name = "Donate anonymously")]
    public bool IsAnonymous { get; set; }

    [Display(Name = "I need an 80G receipt")]
    public bool Wants80GReceipt { get; set; }

    [StringLength(2000)]
    [Display(Name = "Dedication note (optional)")]
    public string? DedicationNote { get; set; }

    public DonationInput ToInput() => new(Amount, CampaignId, DonorName, Email, Phone, PanNumber, IsAnonymous, Wants80GReceipt, DedicationNote);
}
