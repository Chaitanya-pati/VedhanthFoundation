using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.Services.Reporting;

namespace VedhanthFoundation.Services;

public class ReferenceNumberService : IReferenceNumberService
{
    private static string Suffix(int length = 5)
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        Span<char> buffer = stackalloc char[length];
        for (var i = 0; i < length; i++)
        {
            buffer[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
        }
        return new string(buffer);
    }

    public string NextHelpRequestReference() => $"VJF-HR-{DateTime.UtcNow:yyMMdd}-{Suffix()}";
    public string NextVolunteerReference() => $"VJF-VL-{DateTime.UtcNow:yyMMdd}-{Suffix()}";
    public string NextDonationReceipt() => $"VJF-DN-{DateTime.UtcNow:yyyyMMdd}-{Suffix(6)}";
    public string NextDonationReceiptCertificate() => $"VJF-RC-{DateTime.UtcNow:yyyyMMdd}-{Suffix(6)}";
    public string NextExpenseVoucher() => $"VJF-EXP-{DateTime.UtcNow:yyyyMMdd}-{Suffix(6)}";
    public string NextAdmissionNumber() => $"VJF-AD-{DateTime.UtcNow:yyMMdd}-{Suffix()}";
}

public class TrackingTokenService : ITrackingTokenService
{
    public string CreateToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    public string Hash(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes);
    }

    public bool Matches(string token, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(storedHash)) return false;
        var computed = Encoding.UTF8.GetBytes(Hash(token));
        var stored = Encoding.UTF8.GetBytes(storedHash);
        return computed.Length == stored.Length && CryptographicOperations.FixedTimeEquals(computed, stored);
    }
}

public class SlugService : ISlugService
{
    private static readonly Regex NonAlphanumeric = new("[^a-z0-9]+", RegexOptions.Compiled);

    public string Slugify(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var lower = value.Trim().ToLowerInvariant();
        var slug = NonAlphanumeric.Replace(lower, "-").Trim('-');
        return slug.Length > 160 ? slug[..160].Trim('-') : slug;
    }
}

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<AuditService> _logger;

    public AuditService(ApplicationDbContext db, IHttpContextAccessor http, ILogger<AuditService> logger)
    {
        _db = db;
        _http = http;
        _logger = logger;
    }

    public Task LogAsync(AuditAction action, string entityType, string? entityId, string summary, string? changesJson = null, CancellationToken ct = default)
        => LogAsync(action, entityType, entityId, summary, AuditOutcome.Success, changesJson, ct);

    public async Task LogAsync(AuditAction action, string entityType, string? entityId, string summary, AuditOutcome outcome, string? changesJson = null, CancellationToken ct = default)
    {
        var context = _http.HttpContext;
        var log = new AuditLog
        {
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Summary = AuditRedactor.Summarise(summary, 500),
            ChangesJson = string.IsNullOrWhiteSpace(changesJson) ? null : AuditRedactor.Redact(changesJson),
            Outcome = outcome,
            CorrelationId = context?.TraceIdentifier is { Length: > 0 } trace ? trace[..Math.Min(64, trace.Length)] : null,
            UserId = context?.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
            UserDisplayName = context?.User?.Identity?.Name,
            IpAddress = context?.Connection?.RemoteIpAddress?.ToString(),
            UserAgent = context?.Request?.Headers.UserAgent.ToString()
        };

        try
        {
            _db.AuditLogs.Add(log);
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            // Auditing must never break the user's action; the failure is logged for follow-up.
            _logger.LogWarning(ex, "Audit entry could not be persisted for {EntityType}", entityType);
        }
    }
}

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(ApplicationDbContext db, ILogger<NotificationService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task NotifyAdminsAsync(string title, string message, NotificationType type, string? linkUrl = null, CancellationToken ct = default)
    {
        try
        {
            var recipients = await _db.Users
                .Where(u => u.IsActive)
                .Select(u => u.Id)
                .ToListAsync(ct);

            foreach (var userId in recipients)
            {
                _db.Notifications.Add(new Notification
                {
                    RecipientUserId = userId,
                    Title = title,
                    Message = message,
                    Type = type,
                    LinkUrl = linkUrl
                });
            }

            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Notification dispatch failed for {Title}", title);
        }
    }
}
