using System.Text;
using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Services.Email;

namespace VedhanthFoundation.Services;

public class InquiryInput
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Topic { get; set; } = "General";
    public string Message { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
}

public class InquiryResult
{
    public bool Success { get; init; }
    public bool Emailed { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public static InquiryResult Ok(bool emailed) => new() { Success = true, Emailed = emailed };
    public static InquiryResult Fail(params string[] errors) => new() { Success = false, Errors = errors };
}

public interface IInquiryService
{
    Task<InquiryResult> SubmitAsync(InquiryInput input, CancellationToken ct = default);
}

/// <summary>
/// Handles website inquiries. Each submission is kept for the office's record but is never
/// published in the admin area: the office receives it by email at the address configured on
/// the App Settings page, and the inquirer receives a thank-you email from the same account.
/// </summary>
public class InquiryService : IInquiryService
{
    private const int MaxPerHourPerIp = 5;

    private static readonly string[] AllowedTopics =
    {
        "General", "Donation", "Volunteering", "Help request", "Partnership", "Media"
    };

    private readonly ApplicationDbContext _db;
    private readonly IEmailSender _emailSender;
    private readonly IEmailSettingsService _emailSettings;
    private readonly ILogger<InquiryService> _logger;

    public InquiryService(
        ApplicationDbContext db,
        IEmailSender emailSender,
        IEmailSettingsService emailSettings,
        ILogger<InquiryService> logger)
    {
        _db = db;
        _emailSender = emailSender;
        _emailSettings = emailSettings;
        _logger = logger;
    }

    public async Task<InquiryResult> SubmitAsync(InquiryInput input, CancellationToken ct = default)
    {
        var name = (input.Name ?? "").Trim();
        var email = (input.Email ?? "").Trim();
        var phone = (input.Phone ?? "").Trim();
        var topic = AllowedTopics.Contains(input.Topic) ? input.Topic : "General";
        var message = (input.Message ?? "").Trim();

        if (name.Length < 2 || name.Length > 120) return InquiryResult.Fail("Please enter your name.");
        if (!IsValidEmail(email) || email.Length > 200)
            return InquiryResult.Fail("Please enter a valid email address so we can reply to you.");
        if (message.Length < 10) return InquiryResult.Fail("Please describe your inquiry in at least 10 characters.");
        if (message.Length > 4000) return InquiryResult.Fail("Please keep your inquiry under 4,000 characters.");
        if (phone.Length > 20) return InquiryResult.Fail("Please enter a shorter phone number, or leave it empty.");

        var hourAgo = DateTime.UtcNow.AddHours(-1);
        var ip = input.IpAddress;
        var recent = await _db.Inquiries
            .CountAsync(i => i.IpAddress == ip && i.CreatedAtUtc >= hourAgo, ct);
        if (recent >= MaxPerHourPerIp)
        {
            return InquiryResult.Fail("Too many inquiries from this connection. Please wait a while or call the office.");
        }

        var settings = await _emailSettings.GetAsync(ct);

        var inquiry = new Inquiry
        {
            Name = name,
            Email = email,
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone,
            Topic = topic,
            Message = message,
            IpAddress = ip,
            DeliveryState = InquiryDelivery.Pending
        };
        _db.Inquiries.Add(inquiry);
        await _db.SaveChangesAsync(ct);

        if (!settings.IsConfigured)
        {
            // The submission is kept, and the office is told what to fix; no visitor-facing error.
            _logger.LogWarning(
                "Inquiry {InquiryId} stored but not emailed: outgoing email is not configured on the App Settings page.",
                inquiry.Id);
            inquiry.DeliveryState = InquiryDelivery.Failed;
            inquiry.DeliveryError = "Email not configured.";
            await _db.SaveChangesAsync(ct);
            return InquiryResult.Ok(emailed: false);
        }

        var delivered = await DeliverAsync(inquiry, settings, ct);
        inquiry.DeliveryState = delivered ? InquiryDelivery.Delivered : InquiryDelivery.Failed;
        inquiry.DeliveryError = delivered ? null : "SMTP send failed; see server logs.";
        if (delivered) inquiry.DeliveredAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return InquiryResult.Ok(emailed: delivered);
    }

    public static bool IsValidEmailStatic(string value)
    {
        try
        {
            var address = new System.Net.Mail.MailAddress(value);
            return address.Address == value;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsValidEmail(string value) => IsValidEmailStatic(value);

    private async Task<bool> DeliverAsync(Inquiry inquiry, EmailSettings settings, CancellationToken ct)
    {
        var rows = new StringBuilder();
        void Row(string label, string value)
        {
            rows.Append($"<tr><td style=\"padding:6px 14px 6px 0;color:#5a6b64;font-size:13px;\">{label}</td>" +
                        $"<td style=\"padding:6px 0;color:#17352b;font-size:14px;\">{value}</td></tr>");
        }

        var phone = string.IsNullOrWhiteSpace(inquiry.Phone) ? "—" : System.Net.WebUtility.HtmlEncode(inquiry.Phone);
        Row("Name", System.Net.WebUtility.HtmlEncode(inquiry.Name));
        Row("Email", System.Net.WebUtility.HtmlEncode(inquiry.Email));
        Row("Phone", phone);
        Row("Topic", System.Net.WebUtility.HtmlEncode(inquiry.Topic));

        var officeBody = new StringBuilder()
            .Append("<div style=\"font-family:Arial,Helvetica,sans-serif;max-width:640px;\">")
            .Append("<h2 style=\"margin:0 0 4px;color:#17352b;\">New website inquiry</h2>")
            .Append("<p style=\"margin:0 0 16px;color:#5a6b64;font-size:13px;\">" +
                    "Submitted from the contact page of the foundation website.</p>")
            .Append("<table style=\"border-collapse:collapse;margin-bottom:16px;\">" + rows + "</table>")
            .Append("<div style=\"border:1px solid #e2e8e5;border-radius:8px;padding:14px 16px;white-space:pre-wrap;color:#17352b;font-size:14px;line-height:1.6;\">")
            .Append(System.Net.WebUtility.HtmlEncode(inquiry.Message))
            .Append("</div>")
            .Append("<p style=\"margin:16px 0 0;color:#8a968f;font-size:12px;\">Reply directly to this email to answer " +
                    System.Net.WebUtility.HtmlEncode(inquiry.Name) + ".</p>")
            .Append("</div>")
            .ToString();

        var officeSent = await _emailSender.SendAsync(new EmailMessage
        {
            To = settings.EffectiveInquiryRecipient,
            Subject = $"Website inquiry — {inquiry.Topic} — {inquiry.Name}",
            HtmlBody = officeBody,
            ReplyTo = inquiry.Email
        }, ct);

        // The thank-you goes out from the same professional account; a failure here does not
        // change the visitor's success message, it is only logged for the office to notice.
        var thanksSent = await _emailSender.SendAsync(new EmailMessage
        {
            To = inquiry.Email,
            ToName = inquiry.Name,
            Subject = "Thank you for contacting Vedhanth Janseva Foundation",
            HtmlBody = ThankYouBody(inquiry),
        }, ct);

        if (!thanksSent)
        {
            _logger.LogWarning("Thank-you email for inquiry {InquiryId} to {Email} could not be sent.",
                inquiry.Id, inquiry.Email);
        }

        return officeSent;
    }

    private static string ThankYouBody(Inquiry inquiry)
    {
        var first = inquiry.Name.Split(' ', 2)[0];
        return new StringBuilder()
            .Append("<div style=\"font-family:Arial,Helvetica,sans-serif;max-width:640px;color:#17352b;\">")
            .Append("<h2 style=\"margin:0 0 12px;\">Thank you, " + System.Net.WebUtility.HtmlEncode(first) + ".</h2>")
            .Append("<p style=\"margin:0 0 12px;font-size:14px;line-height:1.6;\">We have received your inquiry and the " +
                    "office will reply to this email address as soon as possible, usually within two working days.</p>")
            .Append("<p style=\"margin:0 0 12px;font-size:14px;line-height:1.6;\">If your matter is urgent, please call " +
                    "the office during working hours.</p>")
            .Append("<p style=\"margin:0;color:#5a6b64;font-size:13px;\">With thanks,<br/>Vedhanth Janseva Foundation</p>")
            .Append("</div>")
            .ToString();
    }
}
