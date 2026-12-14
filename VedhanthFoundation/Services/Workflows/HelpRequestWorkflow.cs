using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Services.Workflows;

/// <summary>
/// Authoritative help-request lifecycle. Status is never edited free-form; every
/// change goes through <see cref="CanTransition"/>.
/// </summary>
public static class HelpRequestWorkflow
{
    private static readonly IReadOnlyDictionary<HelpRequestStatus, HelpRequestStatus[]> Allowed =
        new Dictionary<HelpRequestStatus, HelpRequestStatus[]>
        {
            [HelpRequestStatus.Submitted] = new[] { HelpRequestStatus.UnderReview, HelpRequestStatus.Cancelled },
            [HelpRequestStatus.UnderReview] = new[]
            {
                HelpRequestStatus.AdditionalInformationRequired, HelpRequestStatus.Approved,
                HelpRequestStatus.Rejected, HelpRequestStatus.Cancelled
            },
            [HelpRequestStatus.AdditionalInformationRequired] = new[] { HelpRequestStatus.UnderReview, HelpRequestStatus.Cancelled },
            [HelpRequestStatus.Approved] = new[]
            {
                HelpRequestStatus.AdmissionScheduled, HelpRequestStatus.AssistanceInProgress,
                HelpRequestStatus.Completed, HelpRequestStatus.Cancelled
            },
            [HelpRequestStatus.AdmissionScheduled] = new[]
            {
                HelpRequestStatus.AssistanceInProgress, HelpRequestStatus.Completed, HelpRequestStatus.Cancelled
            },
            [HelpRequestStatus.AssistanceInProgress] = new[] { HelpRequestStatus.Completed, HelpRequestStatus.Cancelled },
            [HelpRequestStatus.Completed] = Array.Empty<HelpRequestStatus>(),
            [HelpRequestStatus.Rejected] = Array.Empty<HelpRequestStatus>(),
            [HelpRequestStatus.Cancelled] = Array.Empty<HelpRequestStatus>()
        };

    public static bool CanTransition(HelpRequestStatus from, HelpRequestStatus to) =>
        to != from && Allowed.TryGetValue(from, out var targets) && targets.Contains(to);

    public static IReadOnlyList<HelpRequestStatus> NextStates(HelpRequestStatus from) =>
        Allowed.TryGetValue(from, out var targets) ? targets : Array.Empty<HelpRequestStatus>();

    public static bool IsTerminal(HelpRequestStatus status) =>
        status is HelpRequestStatus.Completed or HelpRequestStatus.Rejected or HelpRequestStatus.Cancelled;

    public static string ToPublicLabel(HelpRequestStatus status) => status switch
    {
        HelpRequestStatus.Submitted => "Submitted",
        HelpRequestStatus.UnderReview => "Under review",
        HelpRequestStatus.AdditionalInformationRequired => "Additional information required",
        HelpRequestStatus.Approved => "Approved",
        HelpRequestStatus.Rejected => "Not approved",
        HelpRequestStatus.AdmissionScheduled => "Admission scheduled",
        HelpRequestStatus.AssistanceInProgress => "Assistance in progress",
        HelpRequestStatus.Completed => "Completed",
        HelpRequestStatus.Cancelled => "Cancelled",
        _ => status.ToString()
    };
}

public static class VolunteerWorkflow
{
    public static bool CanTransition(VolunteerStatus from, VolunteerStatus to)
    {
        if (from == to) return false;
        return (from, to) switch
        {
            (VolunteerStatus.Applied, VolunteerStatus.UnderReview) => true,
            (VolunteerStatus.Applied, VolunteerStatus.Rejected) => true,
            (VolunteerStatus.UnderReview, VolunteerStatus.Approved) => true,
            (VolunteerStatus.UnderReview, VolunteerStatus.Rejected) => true,
            (VolunteerStatus.Approved, VolunteerStatus.Active) => true,
            (VolunteerStatus.Approved, VolunteerStatus.Inactive) => true,
            (VolunteerStatus.Active, VolunteerStatus.Inactive) => true,
            (VolunteerStatus.Inactive, VolunteerStatus.Active) => true,
            _ => false
        };
    }
}
