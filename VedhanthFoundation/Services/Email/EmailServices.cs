using System.Net;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;

namespace VedhanthFoundation.Services.Email;

public class EmailSettings
{
    public const string SectionPrefix = "Email:";

    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public string SmtpUsername { get; set; } = string.Empty;
    public string SmtpPassword { get; set; } = string.Empty;
    public bool UseSsl { get; set; } = true;
    public string FromName { get; set; } = "Vedhanth Janseva Foundation";
    public string FromAddress { get; set; } = string.Empty;
    /// <summary>Where inquiry notifications are delivered; defaults to the SMTP account address.</summary>
    public string InquiryRecipient { get; set; } = string.Empty;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(SmtpHost) &&
        !string.IsNullOrWhiteSpace(SmtpUsername) &&
        !string.IsNullOrWhiteSpace(SmtpPassword) &&
        !string.IsNullOrWhiteSpace(FromAddress);

    public string EffectiveInquiryRecipient => string.IsNullOrWhiteSpace(InquiryRecipient) ? SmtpUsername : InquiryRecipient;
}

public interface IEmailSettingsService
{
    Task<EmailSettings> GetAsync(CancellationToken ct = default);
    Task SaveAsync(EmailSettings settings, string? newPassword, CancellationToken ct = default);
}

/// <summary>Stores outgoing-email settings in the SiteSettings table so admins can edit them from the App Settings page.</summary>
public class EmailSettingsService : IEmailSettingsService
{
    public static class Keys
    {
        public const string Host = EmailSettings.SectionPrefix + "SmtpHost";
        public const string Port = EmailSettings.SectionPrefix + "SmtpPort";
        public const string Username = EmailSettings.SectionPrefix + "SmtpUsername";
        public const string Password = EmailSettings.SectionPrefix + "SmtpPassword";
        public const string UseSsl = EmailSettings.SectionPrefix + "UseSsl";
        public const string FromName = EmailSettings.SectionPrefix + "FromName";
        public const string FromAddress = EmailSettings.SectionPrefix + "FromAddress";
        public const string InquiryRecipient = EmailSettings.SectionPrefix + "InquiryRecipient";
    }

    private static readonly string[] AllKeys =
    {
        Keys.Host, Keys.Port, Keys.Username, Keys.Password, Keys.UseSsl, Keys.FromName, Keys.FromAddress, Keys.InquiryRecipient
    };

    private readonly ApplicationDbContext _db;

    public EmailSettingsService(ApplicationDbContext db) => _db = db;

    public async Task<EmailSettings> GetAsync(CancellationToken ct = default)
    {
        var rows = await _db.SiteSettings
            .Where(s => !s.IsDeleted && s.Key.StartsWith(EmailSettings.SectionPrefix))
            .ToDictionaryAsync(s => s.Key, s => s.Value, StringComparer.OrdinalIgnoreCase, ct);

        var settings = new EmailSettings
        {
            SmtpHost = GetValue(rows, Keys.Host),
            SmtpUsername = GetValue(rows, Keys.Username),
            FromName = GetValue(rows, Keys.FromName, "Vedhanth Janseva Foundation"),
            FromAddress = GetValue(rows, Keys.FromAddress),
            InquiryRecipient = GetValue(rows, Keys.InquiryRecipient)
        };
        if (int.TryParse(GetValue(rows, Keys.Port), out var port) && port is > 0 and <= 65535) settings.SmtpPort = port;
        if (bool.TryParse(GetValue(rows, Keys.UseSsl), out var ssl)) settings.UseSsl = ssl;
        settings.SmtpPassword = GetValue(rows, Keys.Password);
        return settings;
    }

    public async Task SaveAsync(EmailSettings settings, string? newPassword, CancellationToken ct = default)
    {
        var values = new Dictionary<string, string>
        {
            [Keys.Host] = settings.SmtpHost.Trim(),
            [Keys.Port] = settings.SmtpPort.ToString(),
            [Keys.Username] = settings.SmtpUsername.Trim(),
            [Keys.UseSsl] = settings.UseSsl.ToString(),
            [Keys.FromName] = settings.FromName.Trim(),
            [Keys.FromAddress] = settings.FromAddress.Trim(),
            [Keys.InquiryRecipient] = settings.InquiryRecipient.Trim()
        };

        foreach (var (key, value) in values)
        {
            await UpsertAsync(key, value, isPublic: true, ct);
        }

        // The password is written only when the admin typed a new one, and it is never
        // flagged public so it can never reach the public site-content surface.
        if (!string.IsNullOrWhiteSpace(newPassword))
        {
            await UpsertAsync(Keys.Password, newPassword, isPublic: false, ct);
        }

        await _db.SaveChangesAsync(ct);
    }

    private async Task UpsertAsync(string key, string value, bool isPublic, CancellationToken ct)
    {
        var row = await _db.SiteSettings.FirstOrDefaultAsync(s => s.Key == key && !s.IsDeleted, ct);
        if (row is null)
        {
            row = new SiteSetting { Key = key, Value = value, IsPublic = isPublic, ValueType = key == Keys.Port ? "number" : "string", Description = "Configured on the App Settings page." };
            _db.SiteSettings.Add(row);
        }
        else
        {
            row.Value = value;
            row.UpdatedAtUtc = DateTime.UtcNow;
            if (key == Keys.Password) row.IsPublic = false;
        }
    }

    private static string GetValue(Dictionary<string, string> rows, string key, string fallback = "") =>
        rows.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : fallback;
}

public class EmailMessage
{
    public string To { get; set; } = string.Empty;
    public string? ToName { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string HtmlBody { get; set; } = string.Empty;
    public string? ReplyTo { get; set; }
}

public interface IEmailSender
{
    Task<bool> SendAsync(EmailMessage message, CancellationToken ct = default);
}

/// <summary>Sends mail through the SMTP account configured on the App Settings page. Never throws: callers decide how to surface failure.</summary>
public class SmtpEmailSender : IEmailSender
{
    private readonly IEmailSettingsService _settings;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IEmailSettingsService settings, ILogger<SmtpEmailSender> logger)
    {
        _settings = settings;
        _logger = logger;
    }

    public async Task<bool> SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var options = await _settings.GetAsync(ct);
        if (!options.IsConfigured)
        {
            _logger.LogWarning("Email is not configured on the App Settings page; message to {To} was not sent.", message.To);
            return false;
        }

        try
        {
            using var client = new SmtpClient(options.SmtpHost, options.SmtpPort)
            {
                EnableSsl = options.UseSsl,
                Credentials = new NetworkCredential(options.SmtpUsername, options.SmtpPassword)
            };

            var from = new MailAddress(options.FromAddress, options.FromName);
            var mail = new MailMessage
            {
                From = from,
                Subject = message.Subject,
                Body = message.HtmlBody,
                IsBodyHtml = true,
                BodyEncoding = System.Text.Encoding.UTF8,
                SubjectEncoding = System.Text.Encoding.UTF8
            };
            mail.To.Add(new MailAddress(message.To, message.ToName ?? message.To));
            if (!string.IsNullOrWhiteSpace(message.ReplyTo)) mail.ReplyToList.Add(message.ReplyTo);

            await client.SendMailAsync(mail, ct);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SMTP send failed for {To} via {Host}:{Port}", message.To, options.SmtpHost, options.SmtpPort);
            return false;
        }
    }
}
