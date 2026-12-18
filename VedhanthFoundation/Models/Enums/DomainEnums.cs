namespace VedhanthFoundation.Models.Enums;

public enum ContentStatus
{
    Draft = 0,
    Published = 1,
    Archived = 2
}

public enum AssistanceCategory
{
    ElderlyCare = 1,
    ChildWelfare = 2,
    StudentEducation = 3,
    Healthcare = 4,
    ShelterAndRehabilitation = 5,
    Other = 99
}

public enum UrgencyLevel
{
    Low = 1,
    Normal = 2,
    High = 3,
    Emergency = 4
}

public enum HelpRequestStatus
{
    Submitted = 1,
    UnderReview = 2,
    AdditionalInformationRequired = 3,
    Approved = 4,
    Rejected = 5,
    AdmissionScheduled = 6,
    AssistanceInProgress = 7,
    Completed = 8,
    Cancelled = 9
}

public enum ContactPreference
{
    Phone = 1,
    Email = 2,
    WhatsApp = 3
}

public enum CampaignStatus
{
    Draft = 0,
    Active = 1,
    Paused = 2,
    Completed = 3,
    Archived = 4
}

public enum DonationStatus
{
    Pending = 1,
    Confirmed = 2,
    Failed = 3,
    Refunded = 4,
    Reversed = 5
}

public enum PaymentStatus
{
    Initiated = 1,
    Authorized = 2,
    Captured = 3,
    Failed = 4,
    Refunded = 5
}

public enum VolunteerStatus
{
    Applied = 1,
    UnderReview = 2,
    Approved = 3,
    Active = 4,
    Inactive = 5,
    Rejected = 6
}

public enum VolunteerAssignmentStatus
{
    Assigned = 1,
    Completed = 2,
    Cancelled = 3
}

public enum PreferredParticipationMethod
{
    NotSpecified = 0,
    InPerson = 1,
    Remote = 2,
    Either = 3
}

public enum VolunteerAttendanceStatus
{
    Present = 1,
    Absent = 2,
    Cancelled = 3
}

/// <summary>Operational lifecycle of a welfare drive, independent of publication.</summary>
public enum DriveStatus
{
    Draft = 1,
    Scheduled = 2,
    InProgress = 3,
    Completed = 4,
    Archived = 5
}

public enum Gender
{
    NotSpecified = 0,
    Female = 1,
    Male = 2,
    Other = 3
}

public enum NotificationType
{
    HelpRequest = 1,
    Campaign = 2,
    Volunteer = 3,
    System = 4
}

public enum AuditAction
{
    Create = 1,
    Update = 2,
    Delete = 3,
    Login = 4,
    Logout = 5,
    StatusChange = 6,
    Export = 7,
    Publish = 8,
    View = 9,
    Approve = 10,
    Reject = 11,
    AccessDenied = 12
}

public enum AuditOutcome
{
    Success = 1,
    Failure = 2,
    Denied = 3
}

public enum MediaKind
{
    Image = 1,
    Document = 2,
    Video = 3
}

public enum ExpenseStatus
{
    Pending = 1,
    Approved = 2,
    Paid = 3,
    Rejected = 4,
    Voided = 5
}

public enum ExpensePaymentMethod
{
    Cash = 1,
    BankTransfer = 2,
    Upi = 3,
    Cheque = 4,
    Card = 5,
    Other = 6
}

/// <summary>Public-facing labels for enums that appear as text in views.</summary>
public static class DomainEnumLabels
{
    public static string Label(this AssistanceCategory value) => value switch
    {
        AssistanceCategory.ElderlyCare => "Elderly care",
        AssistanceCategory.ChildWelfare => "Child welfare",
        AssistanceCategory.StudentEducation => "Education",
        AssistanceCategory.Healthcare => "Healthcare",
        AssistanceCategory.ShelterAndRehabilitation => "Shelter & rehabilitation",
        _ => "Other support"
    };

    public static string Label(this DriveStatus value) => value switch
    {
        DriveStatus.Draft => "Draft",
        DriveStatus.Scheduled => "Scheduled",
        DriveStatus.InProgress => "In progress",
        DriveStatus.Completed => "Completed",
        _ => "Archived"
    };

    public static string Label(this ExpenseStatus value) => value switch
    {
        ExpenseStatus.Pending => "Pending approval",
        ExpenseStatus.Approved => "Approved",
        ExpenseStatus.Paid => "Paid",
        ExpenseStatus.Rejected => "Rejected",
        _ => "Voided"
    };

    public static string Label(this ExpensePaymentMethod value) => value switch
    {
        ExpensePaymentMethod.Cash => "Cash",
        ExpensePaymentMethod.BankTransfer => "Bank transfer",
        ExpensePaymentMethod.Upi => "UPI",
        ExpensePaymentMethod.Cheque => "Cheque",
        ExpensePaymentMethod.Card => "Card",
        _ => "Other"
    };
}
