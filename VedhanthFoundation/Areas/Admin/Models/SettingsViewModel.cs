using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Email;

namespace VedhanthFoundation.Areas.Admin.Models;

public class SettingsViewModel
{
    public EmailSettings Email { get; set; } = new();

    /// <summary>Typed only when the admin wants to replace the stored SMTP password; never echoed back.</summary>
    public string? NewPassword { get; set; }

    public string? TestRecipient { get; set; }
}
