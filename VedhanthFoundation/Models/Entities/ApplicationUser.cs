using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Models.Entities;

public class ApplicationUser : IdentityUser<Guid>
{
    [MaxLength(200)] public string FullName { get; set; } = string.Empty;
    [MaxLength(300)] public string? Designation { get; set; }
    [MaxLength(40)] public string? PhoneSecondary { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAtUtc { get; set; }
    [MaxLength(200)] public string? LastLoginIp { get; set; }
    public bool MustChangePassword { get; set; }
}

/// <summary>Granular permission claims attached to roles, checked by policies.</summary>
public static class AdminPermissions
{
    public const string HelpRequestsRead = "help-requests:read";
    public const string HelpRequestsWrite = "help-requests:write";
    public const string VolunteersRead = "volunteers:read";
    public const string VolunteersWrite = "volunteers:write";
    public const string CampaignsRead = "campaigns:read";
    public const string CampaignsWrite = "campaigns:write";
    public const string DonationsRead = "donations:read";
    public const string DonationsWrite = "donations:write";
    public const string ContentRead = "content:read";
    public const string ContentWrite = "content:write";
    public const string ContentPublish = "content:publish";
    public const string ActivitiesRead = "activities:read";
    public const string ActivitiesWrite = "activities:write";
    public const string ActivitiesPublish = "activities:publish";
    public const string ReportsRead = "reports:read";
    public const string ReportsExport = "reports:export";
    public const string AuditRead = "audit:read";
    public const string UsersAdminister = "users:administer";
    public const string ExpensesRead = "expenses:read";
    public const string ExpensesWrite = "expenses:write";
    public const string ExpensesApprove = "expenses:approve";
}

public static class AdminRoles
{
    public const string SuperAdmin = "Super Admin";
    public const string ContentManager = "Content Manager";
    public const string WelfareCoordinator = "Welfare Coordinator";
    public const string VolunteerCoordinator = "Volunteer Coordinator";
    public const string FinanceManager = "Finance Manager";
    public const string Auditor = "Auditor";

    public static readonly IReadOnlyList<string> All = new[]
    {
        SuperAdmin, ContentManager, WelfareCoordinator, VolunteerCoordinator, FinanceManager, Auditor
    };

    public static readonly IReadOnlyDictionary<string, string[]> Permissions = new Dictionary<string, string[]>
    {
        [SuperAdmin] = new[]
        {
            AdminPermissions.HelpRequestsRead, AdminPermissions.HelpRequestsWrite,
            AdminPermissions.VolunteersRead, AdminPermissions.VolunteersWrite,
            AdminPermissions.CampaignsRead, AdminPermissions.CampaignsWrite,
            AdminPermissions.DonationsRead, AdminPermissions.DonationsWrite,
            AdminPermissions.ContentRead, AdminPermissions.ContentWrite, AdminPermissions.ContentPublish,
            AdminPermissions.ActivitiesRead, AdminPermissions.ActivitiesWrite, AdminPermissions.ActivitiesPublish,
            AdminPermissions.ReportsRead, AdminPermissions.ReportsExport,
            AdminPermissions.AuditRead, AdminPermissions.UsersAdminister,
            AdminPermissions.ExpensesRead, AdminPermissions.ExpensesWrite, AdminPermissions.ExpensesApprove
        },
        [ContentManager] = new[]
        {
            AdminPermissions.ContentRead, AdminPermissions.ContentWrite, AdminPermissions.ContentPublish,
            AdminPermissions.ActivitiesRead, AdminPermissions.ActivitiesWrite, AdminPermissions.ActivitiesPublish,
            AdminPermissions.CampaignsRead, AdminPermissions.CampaignsWrite
        },
        [WelfareCoordinator] = new[]
        {
            AdminPermissions.HelpRequestsRead, AdminPermissions.HelpRequestsWrite,
            AdminPermissions.VolunteersRead, AdminPermissions.CampaignsRead,
            AdminPermissions.DonationsRead,
            AdminPermissions.ActivitiesRead, AdminPermissions.ActivitiesWrite
        },
        [VolunteerCoordinator] = new[]
        {
            AdminPermissions.VolunteersRead, AdminPermissions.VolunteersWrite,
            AdminPermissions.HelpRequestsRead, AdminPermissions.CampaignsRead
        },
        [FinanceManager] = new[]
        {
            AdminPermissions.DonationsRead, AdminPermissions.DonationsWrite,
            AdminPermissions.CampaignsRead, AdminPermissions.ReportsRead, AdminPermissions.ReportsExport,
            AdminPermissions.ExpensesRead, AdminPermissions.ExpensesWrite, AdminPermissions.ExpensesApprove
        },
        [Auditor] = new[]
        {
            AdminPermissions.HelpRequestsRead, AdminPermissions.VolunteersRead,
            AdminPermissions.CampaignsRead, AdminPermissions.DonationsRead,
            AdminPermissions.ContentRead, AdminPermissions.ReportsRead, AdminPermissions.AuditRead,
            AdminPermissions.ExpensesRead
        }
    };
}
