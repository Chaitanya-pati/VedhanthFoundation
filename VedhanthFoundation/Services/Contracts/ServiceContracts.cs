using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Services.Contracts;

public sealed record HomeContent(
    OrganizationProfile? Organization,
    HeroContent? Hero,
    IReadOnlyList<WelfareService> Services,
    IReadOnlyList<ImpactStatistic> Statistics,
    IReadOnlyList<Testimonial> Testimonials,
    IReadOnlyList<Trustee> Trustees,
    IReadOnlyList<CertificationDocument> Certifications,
    bool ContentAvailable,
    bool IsDemoContent);

public sealed record AboutContent(
    OrganizationProfile? Organization,
    IReadOnlyList<Trustee> Trustees,
    IReadOnlyList<ImpactStatistic> Statistics,
    IReadOnlyList<CertificationDocument> Certifications,
    bool ContentAvailable,
    bool IsDemoContent);

public sealed record ServicesContent(
    IReadOnlyList<WelfareService> Services,
    bool ContentAvailable,
    bool IsDemoContent);

public sealed record TransparencyContent(
    IReadOnlyList<CertificationDocument> Certifications,
    IReadOnlyList<TransparencyDocument> Documents,
    OrganizationProfile? Organization,
    bool ContentAvailable,
    bool IsDemoContent);

public sealed record ContactContent(
    OrganizationProfile? Organization,
    bool ContentAvailable,
    bool IsDemoContent);

public interface IContentService
{
    Task<HomeContent> GetHomeAsync(CancellationToken ct = default);
    Task<AboutContent> GetAboutAsync(CancellationToken ct = default);
    Task<ServicesContent> GetServicesAsync(CancellationToken ct = default);
    Task<WelfareService?> GetServiceBySlugAsync(string slug, CancellationToken ct = default);
    Task<TransparencyContent> GetTransparencyAsync(CancellationToken ct = default);
    Task<ContactContent> GetContactAsync(CancellationToken ct = default);
    Task<OrganizationProfile?> GetOrganizationAsync(CancellationToken ct = default);
}

public interface ICampaignService
{
    Task<PagedResult<FundraisingCampaign>> GetPublishedAsync(int page, int pageSize, CancellationToken ct = default);
    Task<FundraisingCampaign?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<IReadOnlyList<FundraisingCampaign>> GetFeaturedAsync(int take, CancellationToken ct = default);
}

public interface IActivityService
{
    Task<PagedResult<WelfareDrive>> GetPublishedAsync(int page, int pageSize, CancellationToken ct = default);
    Task<WelfareDrive?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<IReadOnlyList<WelfareDrive>> GetRecentAsync(int take, CancellationToken ct = default);
    Task<ActivityFilterPage> GetFilteredAsync(ActivityFilter filter, CancellationToken ct = default);
    Task<IReadOnlyList<WelfareDrive>> GetUpcomingAsync(int take, CancellationToken ct = default);
    Task<IReadOnlyList<WelfareDrive>> GetCompletedFeedAsync(int take, CancellationToken ct = default);
    Task<IReadOnlyList<WelfareDrive>> GetRelatedAsync(WelfareDrive drive, int take, CancellationToken ct = default);
}

public sealed record ActivityFilter(AssistanceCategory? Category, DateTime? FromUtc, DateTime? ToUtc, string? Period);

public sealed record ActivityFilterPage(
    PagedResult<WelfareDrive> Activities,
    IReadOnlyList<WelfareDrive> Upcoming,
    IReadOnlyList<WelfareDrive> Completed);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}

public sealed record HelpRequestInput(
    string ApplicantName,
    string ApplicantPhone,
    string? ApplicantEmail,
    int? ApplicantAge,
    Gender Gender,
    string? GuardianName,
    string? GuardianPhone,
    string? GuardianRelation,
    string? AddressLine1,
    string? City,
    string? State,
    string? PostalCode,
    AssistanceCategory Category,
    UrgencyLevel Urgency,
    string RequestSummary,
    string? HouseholdDetails,
    string? AssistanceRequired,
    ContactPreference PreferredContact,
    bool ConsentGiven);

public sealed record HelpRequestResult(bool Success, string? ReferenceNumber, string? TrackingToken, IReadOnlyList<string> Errors)
{
    public static HelpRequestResult Fail(params string[] errors) => new(false, null, null, errors);
    public static HelpRequestResult Ok(string reference, string token) => new(true, reference, token, Array.Empty<string>());
}

public sealed record HelpRequestTrackingView(
    string ReferenceNumber,
    HelpRequestStatus Status,
    AssistanceCategory Category,
    DateTime? SubmittedAtUtc,
    IReadOnlyList<TrackingStep> Steps,
    string? PublicMessage);

public sealed record TrackingStep(HelpRequestStatus Status, DateTime ChangedAtUtc, string? Note);

public sealed record HelpRequestListItem(
    Guid Id,
    string ReferenceNumber,
    string ApplicantName,
    string Phone,
    AssistanceCategory Category,
    HelpRequestStatus Status,
    UrgencyLevel Urgency,
    DateTime? SubmittedAtUtc,
    string? CoordinatorName);

public sealed record HelpRequestDetailView(
    HelpRequest Request,
    IReadOnlyList<HelpRequestStatusHistory> History,
    IReadOnlyList<InternalCaseNote> Notes,
    IReadOnlyList<HelpRequestDocument> Documents,
    AdmissionRecord? Admission);

public sealed record HelpRequestFilter(
    string? Search,
    HelpRequestStatus? Status,
    AssistanceCategory? Category,
    UrgencyLevel? Urgency,
    int Page,
    int PageSize);

public interface IHelpRequestService
{
    Task<HelpRequestResult> SubmitAsync(HelpRequestInput input, string? ip, CancellationToken ct = default);
    Task<HelpRequestTrackingView?> TrackAsync(string reference, string token, CancellationToken ct = default);
    Task<PagedResult<HelpRequestListItem>> ListAsync(HelpRequestFilter filter, CancellationToken ct = default);
    Task<HelpRequestDetailView?> GetDetailAsync(Guid id, CancellationToken ct = default);
    Task<(bool Ok, string? Error)> ChangeStatusAsync(Guid id, HelpRequestStatus target, string? publicNote, string? internalNote, Guid userId, string userName, CancellationToken ct = default);
    Task<bool> AddNoteAsync(Guid id, string note, Guid userId, string userName, CancellationToken ct = default);
    Task<bool> AssignAsync(Guid id, Guid? coordinatorId, CancellationToken ct = default);
    Task<IReadOnlyList<HelpRequestDocument>> GetDocumentsAsync(Guid id, CancellationToken ct = default);
}

public sealed record VolunteerInput(
    string FullName,
    string Phone,
    string? Email,
    string? City,
    string? State,
    int? Age,
    Gender Gender,
    string? Occupation,
    string? PreferredServiceArea,
    string? Motivation,
    IReadOnlyList<string> Skills,
    bool ConsentGiven,
    PreferredParticipationMethod ParticipationMethod = PreferredParticipationMethod.NotSpecified,
    string? AvailabilityNote = null);

public sealed record VolunteerResult(bool Success, string? ReferenceNumber, IReadOnlyList<string> Errors)
{
    public static VolunteerResult Fail(params string[] errors) => new(false, null, errors);
    public static VolunteerResult Ok(string reference) => new(true, reference, Array.Empty<string>());
}

public sealed record VolunteerListItem(
    Guid Id,
    string ReferenceNumber,
    string FullName,
    string Phone,
    string? City,
    string? PreferredServiceArea,
    VolunteerStatus Status,
    DateTime AppliedAtUtc);

public interface IVolunteerService
{
    Task<VolunteerResult> ApplyAsync(VolunteerInput input, CancellationToken ct = default);
    Task<PagedResult<VolunteerListItem>> ListAsync(string? search, VolunteerStatus? status, int page, int pageSize, CancellationToken ct = default);
    Task<Volunteer?> GetAsync(Guid id, CancellationToken ct = default);
    Task<(bool Ok, string? Error)> ChangeStatusAsync(Guid id, VolunteerStatus target, string? note, Guid userId, string userName, CancellationToken ct = default);
}

public sealed record DonationInput(
    decimal Amount,
    Guid? CampaignId,
    string DonorName,
    string? Email,
    string? Phone,
    string? PanNumber,
    bool IsAnonymous,
    bool Wants80GReceipt,
    string? DedicationNote);

public sealed record DonationResult(bool Success, string? ReferenceNumber, IReadOnlyList<string> Errors)
{
    public static DonationResult Fail(params string[] errors) => new(false, null, errors);
    public static DonationResult Ok(string reference) => new(true, reference, Array.Empty<string>());
}

public sealed record DonationSummary(decimal TotalConfirmed, int Count, decimal ThisMonthTotal, int ThisMonthCount);

public interface IDonationService
{
    Task<DonationResult> RecordAsync(DonationInput input, CancellationToken ct = default);
    Task<DonationSummary> GetSummaryAsync(CancellationToken ct = default);
    Task<PagedResult<Donation>> ListAsync(int page, int pageSize, CancellationToken ct = default);
}

public interface IAuditService
{
    Task LogAsync(AuditAction action, string entityType, string? entityId, string summary, string? changesJson = null, CancellationToken ct = default);

    Task LogAsync(AuditAction action, string entityType, string? entityId, string summary, AuditOutcome outcome, string? changesJson = null, CancellationToken ct = default);
}

public interface INotificationService
{
    Task NotifyAdminsAsync(string title, string message, NotificationType type, string? linkUrl = null, CancellationToken ct = default);
}

public interface IReferenceNumberService
{
    string NextHelpRequestReference();
    string NextVolunteerReference();
    string NextDonationReceipt();
    string NextDonationReceiptCertificate();
    string NextExpenseVoucher();
    string NextAdmissionNumber();
}

public interface ITrackingTokenService
{
    string CreateToken();
    string Hash(string token);
    bool Matches(string token, string storedHash);
}

public interface ISlugService
{
    string Slugify(string value);
}
