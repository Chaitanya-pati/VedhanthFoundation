using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Services.Workflows;

/// <summary>
/// Operational lifecycle of a welfare drive: Draft → Scheduled → In Progress → Completed → Archived.
/// Forward-only, one step at a time; publication is a separate switch.
/// </summary>
public static class DriveWorkflow
{
    private static readonly Dictionary<DriveStatus, DriveStatus[]> Forward = new()
    {
        [DriveStatus.Draft] = new[] { DriveStatus.Scheduled },
        [DriveStatus.Scheduled] = new[] { DriveStatus.InProgress },
        [DriveStatus.InProgress] = new[] { DriveStatus.Completed },
        [DriveStatus.Completed] = new[] { DriveStatus.Archived },
        [DriveStatus.Archived] = Array.Empty<DriveStatus>()
    };

    public static bool CanTransition(DriveStatus from, DriveStatus to) =>
        to != from && Forward.TryGetValue(from, out var allowed) && allowed.Contains(to);

    public static IReadOnlyList<DriveStatus> NextStates(DriveStatus from) =>
        Forward.TryGetValue(from, out var allowed) ? allowed : Array.Empty<DriveStatus>();

    public static IReadOnlyList<DriveStatus> AllStates { get; } = Enum.GetValues<DriveStatus>();

    /// <summary>States the drive must reach before the record can be published.</summary>
    public static bool CanPublish(DriveStatus state) =>
        state is DriveStatus.Scheduled or DriveStatus.InProgress or DriveStatus.Completed or DriveStatus.Archived;
}
