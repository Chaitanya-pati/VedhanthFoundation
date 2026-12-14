using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.Services.Workflows;

namespace VedhanthFoundation.Services;

public class HelpRequestService : IHelpRequestService
{
    private readonly ApplicationDbContext _db;
    private readonly IReferenceNumberService _references;
    private readonly ITrackingTokenService _tokens;
    private readonly IAuditService _audit;
    private readonly INotificationService _notifications;
    private readonly ILogger<HelpRequestService> _logger;

    public HelpRequestService(
        ApplicationDbContext db,
        IReferenceNumberService references,
        ITrackingTokenService tokens,
        IAuditService audit,
        INotificationService notifications,
        ILogger<HelpRequestService> logger)
    {
        _db = db;
        _references = references;
        _tokens = tokens;
        _audit = audit;
        _notifications = notifications;
        _logger = logger;
    }

    public async Task<HelpRequestResult> SubmitAsync(HelpRequestInput input, string? ip, CancellationToken ct = default)
    {
        var errors = Validate(input);
        if (errors.Count > 0) return HelpRequestResult.Fail(errors.ToArray());

        try
        {
            var duplicateWindow = DateTime.UtcNow.AddHours(-24);
            var isDuplicate = await _db.HelpRequests.AnyAsync(r =>
                r.ApplicantPhone == input.ApplicantPhone &&
                r.Category == input.Category &&
                r.SubmittedAtUtc >= duplicateWindow, ct);

            var token = _tokens.CreateToken();
            var request = new HelpRequest
            {
                ReferenceNumber = _references.NextHelpRequestReference(),
                TrackingTokenHash = _tokens.Hash(token),
                ApplicantName = input.ApplicantName.Trim(),
                ApplicantPhone = input.ApplicantPhone.Trim(),
                ApplicantEmail = string.IsNullOrWhiteSpace(input.ApplicantEmail) ? null : input.ApplicantEmail.Trim(),
                ApplicantAge = input.ApplicantAge,
                Gender = input.Gender,
                GuardianName = input.GuardianName,
                GuardianPhone = input.GuardianPhone,
                GuardianRelation = input.GuardianRelation,
                AddressLine1 = input.AddressLine1,
                City = input.City,
                State = input.State,
                PostalCode = input.PostalCode,
                Category = input.Category,
                Urgency = input.Urgency,
                RequestSummary = input.RequestSummary.Trim(),
                HouseholdDetails = input.HouseholdDetails,
                AssistanceRequired = input.AssistanceRequired,
                PreferredContact = input.PreferredContact,
                Status = HelpRequestStatus.Submitted,
                ConsentGiven = input.ConsentGiven,
                ConsentAtUtc = DateTime.UtcNow,
                SubmittedAtUtc = DateTime.UtcNow,
                PublicMessage = "Your request has been received and will be reviewed by our team.",
                IsDuplicateSuspect = isDuplicate,
                SourceChannel = string.IsNullOrWhiteSpace(ip) ? "web" : "web"
            };

            request.StatusHistory.Add(new HelpRequestStatusHistory
            {
                FromStatus = HelpRequestStatus.Submitted,
                ToStatus = HelpRequestStatus.Submitted,
                PublicNote = "Request received",
                ChangedAtUtc = DateTime.UtcNow
            });

            _db.HelpRequests.Add(request);
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.Create, nameof(HelpRequest), request.Id.ToString(),
                $"Help request {request.ReferenceNumber} submitted", ct: ct);
            await _notifications.NotifyAdminsAsync("New help request",
                $"{request.ReferenceNumber} — {request.Category}", NotificationType.HelpRequest,
                $"/admin/help-requests/{request.Id}", ct);

            return HelpRequestResult.Ok(request.ReferenceNumber, token);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Help request submission failed.");
            return HelpRequestResult.Fail("We could not record your request right now. Please try again shortly or call the office.");
        }
    }

    private static List<string> Validate(HelpRequestInput input)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(input.ApplicantName) || input.ApplicantName.Trim().Length < 3)
            errors.Add("Please enter the applicant's full name.");
        if (string.IsNullOrWhiteSpace(input.ApplicantPhone) || input.ApplicantPhone.Trim().Length < 7)
            errors.Add("Please enter a contact phone number.");
        if (!input.ConsentGiven)
            errors.Add("Consent is required before a request can be submitted.");
        if (string.IsNullOrWhiteSpace(input.RequestSummary) || input.RequestSummary.Trim().Length < 20)
            errors.Add("Please describe the situation in at least 20 characters.");
        if (input.ApplicantAge is < 0 or > 120)
            errors.Add("Please enter a valid age.");
        return errors;
    }

    public async Task<HelpRequestTrackingView?> TrackAsync(string reference, string token, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reference) || string.IsNullOrWhiteSpace(token)) return null;
        try
        {
            var request = await _db.HelpRequests.AsNoTracking()
                .Include(r => r.StatusHistory)
                .FirstOrDefaultAsync(r => r.ReferenceNumber == reference.Trim(), ct);

            if (request is null || !_tokens.Matches(token, request.TrackingTokenHash)) return null;

            var steps = request.StatusHistory
                .OrderBy(h => h.ChangedAtUtc)
                .Select(h => new TrackingStep(h.ToStatus, h.ChangedAtUtc, h.PublicNote))
                .ToList();

            return new HelpRequestTrackingView(request.ReferenceNumber, request.Status, request.Category,
                request.SubmittedAtUtc, steps, request.PublicMessage);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Tracking lookup failed.");
            return null;
        }
    }

    public async Task<PagedResult<HelpRequestListItem>> ListAsync(HelpRequestFilter filter, CancellationToken ct = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        try
        {
            var query = _db.HelpRequests.AsNoTracking().Include(r => r.AssignedCoordinator).AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var term = filter.Search.Trim();
                query = query.Where(r => r.ReferenceNumber.Contains(term) ||
                                         r.ApplicantName.Contains(term) ||
                                         r.ApplicantPhone.Contains(term));
            }
            if (filter.Status.HasValue) query = query.Where(r => r.Status == filter.Status);
            if (filter.Category.HasValue) query = query.Where(r => r.Category == filter.Category);
            if (filter.Urgency.HasValue) query = query.Where(r => r.Urgency == filter.Urgency);

            var total = await query.CountAsync(ct);
            var items = await query
                .OrderByDescending(r => r.Urgency).ThenByDescending(r => r.SubmittedAtUtc)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(r => new HelpRequestListItem(r.Id, r.ReferenceNumber, r.ApplicantName, r.ApplicantPhone,
                    r.Category, r.Status, r.Urgency, r.SubmittedAtUtc,
                    r.AssignedCoordinator != null ? r.AssignedCoordinator.FullName : null))
                .ToListAsync(ct);

            return new PagedResult<HelpRequestListItem>(items, page, pageSize, total);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Help request listing failed.");
            return new PagedResult<HelpRequestListItem>(Array.Empty<HelpRequestListItem>(), page, pageSize, 0);
        }
    }

    public async Task<HelpRequestDetailView?> GetDetailAsync(Guid id, CancellationToken ct = default)
    {
        var request = await _db.HelpRequests.AsNoTracking()
            .Include(r => r.AssignedCoordinator)
            .Include(r => r.Admission)
            .FirstOrDefaultAsync(r => r.Id == id, ct);
        if (request is null) return null;

        var history = await _db.HelpRequestStatusHistories.AsNoTracking()
            .Where(h => h.HelpRequestId == id).OrderBy(h => h.ChangedAtUtc).ToListAsync(ct);
        var notes = await _db.InternalCaseNotes.AsNoTracking()
            .Where(n => n.HelpRequestId == id).OrderByDescending(n => n.CreatedAtUtc).ToListAsync(ct);
        var documents = await _db.HelpRequestDocuments.AsNoTracking()
            .Where(d => d.HelpRequestId == id && !d.IsDeleted).OrderByDescending(d => d.CreatedAtUtc).ToListAsync(ct);

        return new HelpRequestDetailView(request, history, notes, documents, request.Admission);
    }

    public async Task<(bool Ok, string? Error)> ChangeStatusAsync(Guid id, HelpRequestStatus target, string? publicNote, string? internalNote, Guid userId, string userName, CancellationToken ct = default)
    {
        var request = await _db.HelpRequests.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (request is null) return (false, "Request not found.");
        if (!HelpRequestWorkflow.CanTransition(request.Status, target))
            return (false, $"A request in '{HelpRequestWorkflow.ToPublicLabel(request.Status)}' cannot move to '{HelpRequestWorkflow.ToPublicLabel(target)}'.");

        var from = request.Status;
        request.Status = target;
        if (target is HelpRequestStatus.Completed or HelpRequestStatus.Rejected or HelpRequestStatus.Cancelled)
            request.ClosedAtUtc = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(publicNote)) request.PublicMessage = publicNote;

        _db.HelpRequestStatusHistories.Add(new HelpRequestStatusHistory
        {
            HelpRequestId = request.Id,
            FromStatus = from,
            ToStatus = target,
            PublicNote = publicNote,
            InternalNote = internalNote,
            ChangedByUserId = userId.ToString(),
            ChangedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(AuditAction.StatusChange, nameof(HelpRequest), request.Id.ToString(),
            $"{request.ReferenceNumber}: {from} -> {target} by {userName}", ct: ct);
        return (true, null);
    }

    public async Task<bool> AddNoteAsync(Guid id, string note, Guid userId, string userName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(note)) return false;
        var exists = await _db.HelpRequests.AnyAsync(r => r.Id == id, ct);
        if (!exists) return false;

        _db.InternalCaseNotes.Add(new InternalCaseNote
        {
            HelpRequestId = id,
            Note = note.Trim(),
            AuthorUserId = userId.ToString(),
            AuthorName = userName
        });
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(AuditAction.Update, nameof(HelpRequest), id.ToString(), "Internal note added by " + userName, ct: ct);
        return true;
    }

    public async Task<bool> AssignAsync(Guid id, Guid? coordinatorId, CancellationToken ct = default)
    {
        var request = await _db.HelpRequests.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (request is null) return false;
        request.AssignedCoordinatorId = coordinatorId;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<HelpRequestDocument>> GetDocumentsAsync(Guid id, CancellationToken ct = default) =>
        await _db.HelpRequestDocuments.AsNoTracking()
            .Where(d => d.HelpRequestId == id && !d.IsDeleted)
            .OrderByDescending(d => d.CreatedAtUtc).ToListAsync(ct);
}
