using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.Services.Workflows;

namespace VedhanthFoundation.Services;

public class VolunteerService : IVolunteerService
{
    private readonly ApplicationDbContext _db;
    private readonly IReferenceNumberService _references;
    private readonly IAuditService _audit;
    private readonly INotificationService _notifications;
    private readonly ILogger<VolunteerService> _logger;

    public VolunteerService(ApplicationDbContext db, IReferenceNumberService references, IAuditService audit,
        INotificationService notifications, ILogger<VolunteerService> logger)
    {
        _db = db;
        _references = references;
        _audit = audit;
        _notifications = notifications;
        _logger = logger;
    }

    public async Task<VolunteerResult> ApplyAsync(VolunteerInput input, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(input.FullName) || input.FullName.Trim().Length < 3)
            errors.Add("Please enter your full name.");
        if (string.IsNullOrWhiteSpace(input.Phone) || input.Phone.Trim().Length < 7)
            errors.Add("Please enter a contact phone number.");
        if (!input.ConsentGiven) errors.Add("Consent is required to register as a volunteer.");
        if (errors.Count > 0) return VolunteerResult.Fail(errors.ToArray());

        try
        {
            var volunteer = new Volunteer
            {
                ReferenceNumber = _references.NextVolunteerReference(),
                FullName = input.FullName.Trim(),
                Phone = input.Phone.Trim(),
                Email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim(),
                City = input.City,
                State = input.State,
                Age = input.Age,
                Gender = input.Gender,
                Occupation = input.Occupation,
                PreferredServiceArea = input.PreferredServiceArea,
                Motivation = input.Motivation,
                ParticipationMethod = input.ParticipationMethod,
                AvailabilityNote = string.IsNullOrWhiteSpace(input.AvailabilityNote) ? null : input.AvailabilityNote.Trim(),
                ConsentGiven = true,
                ConsentAtUtc = DateTime.UtcNow,
                Status = VolunteerStatus.Applied,
                AppliedAtUtc = DateTime.UtcNow
            };

            foreach (var skill in input.Skills.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase).Take(10))
            {
                volunteer.Skills.Add(new VolunteerSkill { SkillName = skill.Trim() });
            }

            volunteer.StatusHistory.Add(new VolunteerStatusHistory
            {
                FromStatus = VolunteerStatus.Applied,
                ToStatus = VolunteerStatus.Applied,
                Note = "Application received"
            });

            _db.Volunteers.Add(volunteer);
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.Create, nameof(Volunteer), volunteer.Id.ToString(),
                $"Volunteer application {volunteer.ReferenceNumber}", ct: ct);
            await _notifications.NotifyAdminsAsync("New volunteer application",
                $"{volunteer.ReferenceNumber} — {volunteer.FullName}", NotificationType.Volunteer,
                $"/admin/volunteers/{volunteer.Id}", ct);

            return VolunteerResult.Ok(volunteer.ReferenceNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Volunteer application failed.");
            return VolunteerResult.Fail("We could not save your application right now. Please try again shortly.");
        }
    }

    public async Task<PagedResult<VolunteerListItem>> ListAsync(string? search, VolunteerStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        try
        {
            var query = _db.Volunteers.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(v => v.FullName.Contains(term) || v.Phone.Contains(term) || v.ReferenceNumber.Contains(term));
            }
            if (status.HasValue) query = query.Where(v => v.Status == status);

            var total = await query.CountAsync(ct);
            var items = await query.OrderByDescending(v => v.AppliedAtUtc)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(v => new VolunteerListItem(v.Id, v.ReferenceNumber, v.FullName, v.Phone, v.City,
                    v.PreferredServiceArea, v.Status, v.AppliedAtUtc))
                .ToListAsync(ct);

            return new PagedResult<VolunteerListItem>(items, page, pageSize, total);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Volunteer listing failed.");
            return new PagedResult<VolunteerListItem>(Array.Empty<VolunteerListItem>(), page, pageSize, 0);
        }
    }

    public Task<Volunteer?> GetAsync(Guid id, CancellationToken ct = default) =>
        _db.Volunteers.AsNoTracking()
            .Include(v => v.Skills)
            .Include(v => v.Availability)
            .Include(v => v.Assignments)
            .Include(v => v.StatusHistory)
            .FirstOrDefaultAsync(v => v.Id == id, ct);

    public async Task<(bool Ok, string? Error)> ChangeStatusAsync(Guid id, VolunteerStatus target, string? note, Guid userId, string userName, CancellationToken ct = default)
    {
        var volunteer = await _db.Volunteers.FirstOrDefaultAsync(v => v.Id == id, ct);
        if (volunteer is null) return (false, "Volunteer not found.");
        if (!VolunteerWorkflow.CanTransition(volunteer.Status, target))
            return (false, $"Cannot move a volunteer from {volunteer.Status} to {target}.");

        var from = volunteer.Status;
        volunteer.Status = target;
        if (target == VolunteerStatus.Approved) volunteer.ApprovedAtUtc = DateTime.UtcNow;

        _db.VolunteerStatusHistories.Add(new VolunteerStatusHistory
        {
            VolunteerId = volunteer.Id,
            FromStatus = from,
            ToStatus = target,
            Note = note,
            ChangedByUserId = userId.ToString(),
            ChangedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(AuditAction.StatusChange, nameof(Volunteer), volunteer.Id.ToString(),
            $"{volunteer.ReferenceNumber}: {from} -> {target} by {userName}", ct: ct);
        return (true, null);
    }
}

public class DonationService : IDonationService
{
    private readonly ApplicationDbContext _db;
    private readonly IReferenceNumberService _references;
    private readonly IAuditService _audit;
    private readonly ILogger<DonationService> _logger;

    public DonationService(ApplicationDbContext db, IReferenceNumberService references, IAuditService audit, ILogger<DonationService> logger)
    {
        _db = db;
        _references = references;
        _audit = audit;
        _logger = logger;
    }

    public async Task<DonationResult> RecordAsync(DonationInput input, CancellationToken ct = default)
    {
        if (input.Amount <= 0) return DonationResult.Fail("Please enter a donation amount greater than zero.");
        if (input.Amount > 10_000_000m) return DonationResult.Fail("For donations above INR 1,00,00,000 please contact the office directly.");
        if (string.IsNullOrWhiteSpace(input.DonorName) && !input.IsAnonymous)
            return DonationResult.Fail("Please enter the donor name, or choose to donate anonymously.");

        try
        {
            Donor? donor = null;
            if (!input.IsAnonymous)
            {
                var email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim();
                var phone = string.IsNullOrWhiteSpace(input.Phone) ? null : input.Phone.Trim();
                donor = await _db.Donors.FirstOrDefaultAsync(d =>
                    (email != null && d.Email == email) || (phone != null && d.Phone == phone), ct);

                if (donor is null)
                {
                    donor = new Donor
                    {
                        DisplayName = input.DonorName.Trim(),
                        Email = email,
                        Phone = phone,
                        PanNumber = input.PanNumber,
                        IsAnonymous = false
                    };
                    _db.Donors.Add(donor);
                }
            }

            var receiptNumber = _references.NextDonationReceipt();
            var donation = new Donation
            {
                ReceiptNumber = receiptNumber,
                Donor = donor,
                CampaignId = input.CampaignId,
                Amount = input.Amount,
                Currency = "INR",
                Status = DonationStatus.Pending,
                IsAnonymous = input.IsAnonymous,
                Wants80GReceipt = input.Wants80GReceipt,
                DedicationNote = input.DedicationNote,
                ReceivedAtUtc = null
            };

            _db.Donations.Add(donation);
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.Create, nameof(Donation), donation.Id.ToString(),
                $"Donation intent {receiptNumber} for {input.Amount:0.00} INR recorded as pending", ct: ct);

            return DonationResult.Ok(receiptNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Donation recording failed.");
            return DonationResult.Fail("We could not record the donation right now. Please try again shortly.");
        }
    }

    public async Task<DonationSummary> GetSummaryAsync(CancellationToken ct = default)
    {
        try
        {
            var confirmed = _db.Donations.AsNoTracking().Where(d => d.Status == DonationStatus.Confirmed);
            var total = await confirmed.SumAsync(d => (decimal?)d.Amount, ct) ?? 0m;
            var count = await confirmed.CountAsync(ct);
            var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var monthTotal = await confirmed.Where(d => d.ReceivedAtUtc >= monthStart).SumAsync(d => (decimal?)d.Amount, ct) ?? 0m;
            var monthCount = await confirmed.CountAsync(d => d.ReceivedAtUtc >= monthStart, ct);
            return new DonationSummary(total, count, monthTotal, monthCount);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Donation summary failed.");
            return new DonationSummary(0, 0, 0, 0);
        }
    }

    public async Task<PagedResult<Donation>> ListAsync(int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        try
        {
            var query = _db.Donations.AsNoTracking().Include(d => d.Donor).Include(d => d.Campaign);
            var total = await query.CountAsync(ct);
            var items = await query.OrderByDescending(d => d.CreatedAtUtc)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
            return new PagedResult<Donation>(items, page, pageSize, total);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Donation listing failed.");
            return new PagedResult<Donation>(Array.Empty<Donation>(), page, pageSize, 0);
        }
    }
}
