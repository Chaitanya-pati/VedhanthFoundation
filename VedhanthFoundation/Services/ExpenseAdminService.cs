using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.Services;

public class ExpenseAdminService : IExpenseAdminService
{
    private const int MaxPageSize = 100;
    private const decimal MaxAmount = 999_999_999.99m;

    private readonly ApplicationDbContext _db;
    private readonly IReferenceNumberService _references;
    private readonly IAuditService _audit;
    private readonly ILogger<ExpenseAdminService> _logger;

    public ExpenseAdminService(
        ApplicationDbContext db,
        IReferenceNumberService references,
        IAuditService audit,
        ILogger<ExpenseAdminService> logger)
    {
        _db = db;
        _references = references;
        _audit = audit;
        _logger = logger;
    }

    public async Task<PagedResult<ExpenseAdminRow>> SearchAsync(ExpenseAdminQuery query, CancellationToken ct = default)
    {
        var pageSize = Math.Clamp(query.PageSize <= 0 ? 20 : query.PageSize, 1, MaxPageSize);
        var page = Math.Max(1, query.Page);
        try
        {
            var source = _db.Expenses.AsNoTracking()
                .Include(x => x.Category)
                .Include(x => x.Campaign)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.Trim();
                source = source.Where(x =>
                    x.VoucherNumber.Contains(term) ||
                    x.Title.Contains(term) ||
                    x.PayeeName.Contains(term) ||
                    (x.PaymentReference != null && x.PaymentReference.Contains(term)) ||
                    (x.Category != null && x.Category.Name.Contains(term)));
            }
            if (query.Status is { } status) source = source.Where(x => x.Status == status);
            if (query.CategoryId is { } categoryId) source = source.Where(x => x.CategoryId == categoryId);
            if (query.CampaignId is { } campaignId) source = source.Where(x => x.CampaignId == campaignId);
            if (query.FromUtc is { } from) source = source.Where(x => x.IncurredOnUtc >= from);
            if (query.ToUtc is { } to) source = source.Where(x => x.IncurredOnUtc <= to);

            var total = await source.CountAsync(ct);
            var items = await source
                .OrderByDescending(x => x.IncurredOnUtc)
                .ThenByDescending(x => x.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new ExpenseAdminRow(
                    x.Id,
                    x.VoucherNumber,
                    x.Title,
                    x.Category != null ? x.Category.Name : "Uncategorised",
                    x.Campaign != null ? x.Campaign.Title : null,
                    x.PayeeName,
                    x.Amount,
                    x.Currency,
                    x.PaymentMethod,
                    x.IncurredOnUtc,
                    x.Status,
                    x.CreatedAtUtc))
                .ToListAsync(ct);

            return new PagedResult<ExpenseAdminRow>(items, page, pageSize, total);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Expense admin search failed.");
            return new PagedResult<ExpenseAdminRow>(Array.Empty<ExpenseAdminRow>(), page, pageSize, 0);
        }
    }

    public async Task<ExpenseSummary> SummaryAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken ct = default)
    {
        try
        {
            var source = _db.Expenses.AsNoTracking().AsQueryable();
            if (fromUtc is { } from) source = source.Where(x => x.IncurredOnUtc >= from);
            if (toUtc is { } to) source = source.Where(x => x.IncurredOnUtc <= to);

            var grouped = await source
                .GroupBy(x => x.Status)
                .Select(g => new { Status = g.Key, Count = g.Count(), Total = g.Sum(x => x.Amount) })
                .ToListAsync(ct);

            decimal Total(ExpenseStatus s) => grouped.Where(g => g.Status == s).Sum(g => g.Total);
            int Count(ExpenseStatus s) => grouped.Where(g => g.Status == s).Sum(g => g.Count);

            var byCategory = await source
                .Where(x => x.Status == ExpenseStatus.Approved || x.Status == ExpenseStatus.Paid)
                .GroupBy(x => x.Category != null ? x.Category.Name : "Uncategorised")
                .Select(g => new ExpenseCategoryTotal(g.Key, g.Count(), g.Sum(x => x.Amount)))
                .OrderByDescending(x => x.Total)
                .ToListAsync(ct);

            return new ExpenseSummary(
                Total(ExpenseStatus.Pending), Count(ExpenseStatus.Pending),
                Total(ExpenseStatus.Approved), Count(ExpenseStatus.Approved),
                Total(ExpenseStatus.Paid), Count(ExpenseStatus.Paid),
                Total(ExpenseStatus.Rejected), Count(ExpenseStatus.Rejected),
                Total(ExpenseStatus.Voided), Count(ExpenseStatus.Voided),
                Total(ExpenseStatus.Approved) + Total(ExpenseStatus.Paid),
                byCategory);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Expense summary failed.");
            return new ExpenseSummary(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, Array.Empty<ExpenseCategoryTotal>());
        }
    }

    public async Task<ExpenseDetail?> GetAsync(Guid id, CancellationToken ct = default)
    {
        try
        {
            var expense = await _db.Expenses.AsNoTracking()
                .Include(x => x.Category)
                .Include(x => x.Campaign)
                .FirstOrDefaultAsync(x => x.Id == id, ct);
            if (expense is null) return null;

            var names = await ResolveUserNamesAsync(
                new[] { expense.RecordedByUserId, expense.ApprovedByUserId, expense.PaidByUserId }, ct);
            names.TryGetValue(expense.RecordedByUserId ?? string.Empty, out var recorded);
            names.TryGetValue(expense.ApprovedByUserId ?? string.Empty, out var approved);
            names.TryGetValue(expense.PaidByUserId ?? string.Empty, out var paid);
            return new ExpenseDetail(expense, recorded, approved, paid);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Expense details load failed for {ExpenseId}.", id);
            return null;
        }
    }

    public async Task<ExpenseAdminOutcome> CreateAsync(ExpenseInput input, string? userId, CancellationToken ct = default)
    {
        var errors = await ValidateAsync(input, currentCategoryId: null, ct);
        if (errors.Count > 0) return ExpenseAdminOutcome.Fail(errors.ToArray());

        try
        {
            var voucher = await NextUniqueVoucherAsync(ct);
            var expense = new Expense
            {
                VoucherNumber = voucher,
                RecordedByUserId = userId,
                Status = ExpenseStatus.Pending
            };
            ApplyInput(expense, input);
            _db.Expenses.Add(expense);
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.Create, "Expense", expense.Id.ToString(),
                $"Expense {expense.VoucherNumber} recorded: {expense.Title} ({expense.Amount:0.00} {expense.Currency})",
                $"amount={expense.Amount:0.00};category={expense.CategoryId};payee={expense.PayeeName}", ct: ct);
            return ExpenseAdminOutcome.Ok(expense.Id);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Expense create concurrency conflict.");
            return ExpenseAdminOutcome.Fail("This expense was changed by someone else. Reload and try again.");
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Expense create failed.");
            return ExpenseAdminOutcome.Fail("The expense could not be saved right now. Please try again.");
        }
    }

    public async Task<ExpenseAdminOutcome> UpdateAsync(Guid id, ExpenseInput input, string? userId, CancellationToken ct = default)
    {
        try
        {
            var expense = await _db.Expenses.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (expense is null) return ExpenseAdminOutcome.Fail("This expense no longer exists.");

            var errors = await ValidateAsync(input, expense.CategoryId, ct);
            if (errors.Count > 0) return ExpenseAdminOutcome.Fail(errors.ToArray());

            if (!ExpenseWorkflow.CanEdit(expense.Status))
            {
                return ExpenseAdminOutcome.Fail(
                    $"Only pending expenses can be edited; this one is already {expense.Status.Label()}.");
            }

            var before = $"amount={expense.Amount:0.00};payee={expense.PayeeName};category={expense.CategoryId}";
            ApplyInput(expense, input);
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.Update, "Expense", expense.Id.ToString(),
                $"Expense {expense.VoucherNumber} updated: {expense.Title}",
                $"before=[{before}];after=[amount={expense.Amount:0.00};payee={expense.PayeeName};category={expense.CategoryId}]",
                ct: ct);
            return ExpenseAdminOutcome.Ok(expense.Id);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Expense update concurrency conflict for {ExpenseId}.", id);
            return ExpenseAdminOutcome.Fail("This expense was changed by someone else. Reload and try again.");
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Expense update failed for {ExpenseId}.", id);
            return ExpenseAdminOutcome.Fail("The expense could not be updated right now. Please try again.");
        }
    }

    public async Task<ExpenseAdminOutcome> ApproveAsync(Guid id, string? userId, CancellationToken ct = default)
    {
        try
        {
            var expense = await _db.Expenses.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (expense is null) return ExpenseAdminOutcome.Fail("This expense no longer exists.");
            if (!ExpenseWorkflow.CanApprove(expense.Status))
            {
                return ExpenseAdminOutcome.Fail(
                    $"Only pending expenses can be approved; this one is already {expense.Status.Label()}.");
            }

            expense.Status = ExpenseStatus.Approved;
            expense.ApprovedByUserId = userId;
            expense.ApprovedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.StatusChange, "Expense", expense.Id.ToString(),
                $"Expense {expense.VoucherNumber} approved ({expense.Amount:0.00} {expense.Currency})", ct: ct);
            return ExpenseAdminOutcome.Ok(expense.Id);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Expense approve concurrency conflict for {ExpenseId}.", id);
            return ExpenseAdminOutcome.Fail("This expense was changed by someone else. Reload and try again.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Expense approve failed for {ExpenseId}.", id);
            return ExpenseAdminOutcome.Fail("The expense could not be approved right now. Please try again.");
        }
    }

    public async Task<ExpenseAdminOutcome> MarkPaidAsync(Guid id, string? userId, string? paymentReference, CancellationToken ct = default)
    {
        try
        {
            var expense = await _db.Expenses.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (expense is null) return ExpenseAdminOutcome.Fail("This expense no longer exists.");
            if (!ExpenseWorkflow.CanMarkPaid(expense.Status))
            {
                return ExpenseAdminOutcome.Fail(
                    $"Only approved expenses can be marked as paid; this one is {expense.Status.Label()}.");
            }

            var reference = string.IsNullOrWhiteSpace(paymentReference) ? null : paymentReference.Trim();
            if (reference is { Length: > 120 })
                return ExpenseAdminOutcome.Fail("Keep the payment reference under 120 characters.");
            if (reference is not null) expense.PaymentReference = reference;
            if (expense.PaymentMethod != ExpensePaymentMethod.Cash && string.IsNullOrWhiteSpace(expense.PaymentReference))
                return ExpenseAdminOutcome.Fail("Add a payment reference before marking a non-cash expense as paid.");

            expense.Status = ExpenseStatus.Paid;
            expense.PaidByUserId = userId;
            expense.PaidAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.StatusChange, "Expense", expense.Id.ToString(),
                $"Expense {expense.VoucherNumber} marked paid ({expense.Amount:0.00} {expense.Currency})",
                expense.PaymentReference is null ? null : $"reference={expense.PaymentReference}", ct: ct);
            return ExpenseAdminOutcome.Ok(expense.Id);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Expense mark paid concurrency conflict for {ExpenseId}.", id);
            return ExpenseAdminOutcome.Fail("This expense was changed by someone else. Reload and try again.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Expense mark paid failed for {ExpenseId}.", id);
            return ExpenseAdminOutcome.Fail("The expense could not be updated right now. Please try again.");
        }
    }

    public async Task<ExpenseAdminOutcome> RejectAsync(Guid id, string reason, string? userId, CancellationToken ct = default)
    {
        var reasonError = ValidateReason(reason, "rejection");
        if (reasonError is not null) return ExpenseAdminOutcome.Fail(reasonError);
        try
        {
            var expense = await _db.Expenses.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (expense is null) return ExpenseAdminOutcome.Fail("This expense no longer exists.");
            if (!ExpenseWorkflow.CanReject(expense.Status))
            {
                return ExpenseAdminOutcome.Fail(
                    $"Only pending or approved expenses can be rejected; this one is {expense.Status.Label()}.");
            }

            expense.Status = ExpenseStatus.Rejected;
            expense.RejectionReason = reason.Trim();
            expense.ApprovedByUserId = userId;
            expense.ApprovedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.StatusChange, "Expense", expense.Id.ToString(),
                $"Expense {expense.VoucherNumber} rejected: {expense.RejectionReason}", ct: ct);
            return ExpenseAdminOutcome.Ok(expense.Id);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Expense reject concurrency conflict for {ExpenseId}.", id);
            return ExpenseAdminOutcome.Fail("This expense was changed by someone else. Reload and try again.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Expense reject failed for {ExpenseId}.", id);
            return ExpenseAdminOutcome.Fail("The expense could not be rejected right now. Please try again.");
        }
    }

    public async Task<ExpenseAdminOutcome> VoidAsync(Guid id, string reason, string? userId, CancellationToken ct = default)
    {
        var reasonError = ValidateReason(reason, "void");
        if (reasonError is not null) return ExpenseAdminOutcome.Fail(reasonError);
        try
        {
            var expense = await _db.Expenses.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (expense is null) return ExpenseAdminOutcome.Fail("This expense no longer exists.");
            if (!ExpenseWorkflow.CanVoid(expense.Status))
            {
                return ExpenseAdminOutcome.Fail(
                    $"Only approved or paid expenses can be voided; this one is {expense.Status.Label()}.");
            }

            expense.Status = ExpenseStatus.Voided;
            expense.VoidReason = reason.Trim();
            expense.VoidedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.StatusChange, "Expense", expense.Id.ToString(),
                $"Expense {expense.VoucherNumber} voided: {expense.VoidReason}", ct: ct);
            return ExpenseAdminOutcome.Ok(expense.Id);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Expense void concurrency conflict for {ExpenseId}.", id);
            return ExpenseAdminOutcome.Fail("This expense was changed by someone else. Reload and try again.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Expense void failed for {ExpenseId}.", id);
            return ExpenseAdminOutcome.Fail("The expense could not be voided right now. Please try again.");
        }
    }

    public async Task<ExpenseAdminOutcome> DeleteAsync(Guid id, string? userId, CancellationToken ct = default)
    {
        try
        {
            var expense = await _db.Expenses.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (expense is null) return ExpenseAdminOutcome.Fail("This expense no longer exists.");
            if (!ExpenseWorkflow.CanDelete(expense.Status))
            {
                return ExpenseAdminOutcome.Fail(
                    "Only pending or rejected expenses can be deleted. Approved and paid expenses must be voided instead.");
            }

            expense.IsDeleted = true;
            expense.DeletedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.Delete, "Expense", expense.Id.ToString(),
                $"Expense {expense.VoucherNumber} deleted ({expense.Title})", ct: ct);
            return ExpenseAdminOutcome.Ok(expense.Id);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Expense delete concurrency conflict for {ExpenseId}.", id);
            return ExpenseAdminOutcome.Fail("This expense was changed by someone else. Reload and try again.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Expense delete failed for {ExpenseId}.", id);
            return ExpenseAdminOutcome.Fail("The expense could not be deleted right now. Please try again.");
        }
    }

    public async Task<IReadOnlyList<ExpenseCategory>> CategoriesAsync(bool includeInactive, CancellationToken ct = default)
    {
        try
        {
            var source = _db.ExpenseCategories.AsNoTracking().AsQueryable();
            if (!includeInactive) source = source.Where(x => x.IsActive);
            return await source
                .OrderBy(x => x.DisplayOrder)
                .ThenBy(x => x.Name)
                .ToListAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Expense categories load failed.");
            return Array.Empty<ExpenseCategory>();
        }
    }

    public async Task<ExpenseAdminOutcome> SaveCategoryAsync(Guid? id, ExpenseCategoryInput input, string? userId, CancellationToken ct = default)
    {
        var name = (input.Name ?? string.Empty).Trim();
        var description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        var errors = new List<string>();
        if (name.Length == 0) errors.Add("Category name is required.");
        if (name.Length > 80) errors.Add("Keep the category name under 80 characters.");
        if (description is { Length: > 300 }) errors.Add("Keep the description under 300 characters.");
        if (input.DisplayOrder is < 0 or > 999) errors.Add("Display order must be between 0 and 999.");
        if (errors.Count > 0) return ExpenseAdminOutcome.Fail(errors.ToArray());

        try
        {
            var duplicate = await _db.ExpenseCategories.AsNoTracking()
                .AnyAsync(x => x.Name == name && (id == null || x.Id != id.Value), ct);
            if (duplicate) return ExpenseAdminOutcome.Fail("A category with that name already exists.");

            ExpenseCategory category;
            if (id is { } existingId)
            {
                var found = await _db.ExpenseCategories.FirstOrDefaultAsync(x => x.Id == existingId, ct);
                if (found is null) return ExpenseAdminOutcome.Fail("That category no longer exists.");
                category = found;
            }
            else
            {
                category = new ExpenseCategory();
                _db.ExpenseCategories.Add(category);
            }

            category.Name = name;
            category.Description = description;
            category.DisplayOrder = input.DisplayOrder;
            category.IsActive = input.IsActive;
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(id is null ? AuditAction.Create : AuditAction.Update, "ExpenseCategory",
                category.Id.ToString(), $"Expense category '{category.Name}' saved", ct: ct);
            return ExpenseAdminOutcome.Ok(category.Id);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Expense category save failed.");
            return ExpenseAdminOutcome.Fail("The category could not be saved right now. Please try again.");
        }
    }

    public async Task<ExpenseAdminOutcome> SetCategoryActiveAsync(Guid id, bool active, string? userId, CancellationToken ct = default)
    {
        try
        {
            var category = await _db.ExpenseCategories.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (category is null) return ExpenseAdminOutcome.Fail("That category no longer exists.");
            category.IsActive = active;
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(AuditAction.Update, "ExpenseCategory", category.Id.ToString(),
                $"Expense category '{category.Name}' {(active ? "activated" : "deactivated")}", ct: ct);
            return ExpenseAdminOutcome.Ok(category.Id);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Expense category status update failed for {CategoryId}.", id);
            return ExpenseAdminOutcome.Fail("The category could not be updated right now. Please try again.");
        }
    }

    public async Task<IReadOnlyList<FundraisingCampaign>> CampaignOptionsAsync(CancellationToken ct = default)
    {
        try
        {
            return await _db.FundraisingCampaigns.AsNoTracking()
                .OrderBy(c => c.Title)
                .Select(c => new FundraisingCampaign { Id = c.Id, Title = c.Title, Status = c.Status })
                .ToListAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Expense campaign options load failed.");
            return Array.Empty<FundraisingCampaign>();
        }
    }

    private async Task<IReadOnlyList<string>> ValidateAsync(ExpenseInput input, Guid? currentCategoryId, CancellationToken ct)
    {
        var errors = new List<string>();
        if (input.CategoryId == Guid.Empty)
        {
            errors.Add("Choose an expense category.");
        }
        else
        {
            var category = await _db.ExpenseCategories.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == input.CategoryId, ct);
            if (category is null)
                errors.Add("The selected category does not exist.");
            else if (!category.IsActive && category.Id != currentCategoryId)
                errors.Add("The selected category is inactive. Choose an active category.");
        }

        var title = (input.Title ?? string.Empty).Trim();
        if (title.Length == 0) errors.Add("Title is required.");
        else if (title.Length > 200) errors.Add("Keep the title under 200 characters.");

        var payee = (input.PayeeName ?? string.Empty).Trim();
        if (payee.Length == 0) errors.Add("Payee name is required.");
        else if (payee.Length > 200) errors.Add("Keep the payee name under 200 characters.");

        if (input.Amount <= 0) errors.Add("Amount must be greater than zero.");
        else if (input.Amount > MaxAmount) errors.Add("Amount is too large.");
        else if (decimal.Round(input.Amount, 2) != input.Amount) errors.Add("Amount can have at most two decimal places.");

        var currency = (input.Currency ?? string.Empty).Trim().ToUpperInvariant();
        if (currency.Length != 3 || !currency.All(char.IsLetter))
            errors.Add("Currency must be a three-letter code such as INR.");

        if (!Enum.IsDefined(typeof(ExpensePaymentMethod), input.PaymentMethod))
            errors.Add("Choose a valid payment method.");

        if (!string.IsNullOrWhiteSpace(input.PaymentReference) && input.PaymentReference.Trim().Length > 120)
            errors.Add("Keep the payment reference under 120 characters.");

        if (input.IncurredOnUtc == default)
            errors.Add("Expense date is required.");
        else if (input.IncurredOnUtc > DateTime.UtcNow.AddDays(1))
            errors.Add("Expense date cannot be in the future.");

        if (!string.IsNullOrWhiteSpace(input.Notes) && input.Notes.Trim().Length > 1000)
            errors.Add("Keep notes under 1000 characters.");

        if (input.CampaignId is { } campaignId)
        {
            var exists = await _db.FundraisingCampaigns.AsNoTracking().AnyAsync(c => c.Id == campaignId, ct);
            if (!exists) errors.Add("The selected campaign does not exist.");
        }

        return errors;
    }

    private static string? ValidateReason(string? reason, string action)
    {
        var trimmed = (reason ?? string.Empty).Trim();
        if (trimmed.Length == 0) return $"A reason is required to {action} an expense.";
        return trimmed.Length > 500 ? $"Keep the {action} reason under 500 characters." : null;
    }

    private static void ApplyInput(Expense expense, ExpenseInput input)
    {
        expense.CategoryId = input.CategoryId;
        expense.Title = input.Title.Trim();
        expense.PayeeName = input.PayeeName.Trim();
        expense.Amount = decimal.Round(input.Amount, 2);
        expense.Currency = input.Currency.Trim().ToUpperInvariant();
        expense.PaymentMethod = input.PaymentMethod;
        expense.PaymentReference = string.IsNullOrWhiteSpace(input.PaymentReference) ? null : input.PaymentReference.Trim();
        expense.IncurredOnUtc = DateTime.SpecifyKind(input.IncurredOnUtc, DateTimeKind.Utc);
        expense.CampaignId = input.CampaignId == Guid.Empty ? null : input.CampaignId;
        expense.Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
    }

    private async Task<string> NextUniqueVoucherAsync(CancellationToken ct)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var voucher = _references.NextExpenseVoucher();
            if (!await _db.Expenses.IgnoreQueryFilters().AnyAsync(x => x.VoucherNumber == voucher, ct))
                return voucher;
        }
        return _references.NextExpenseVoucher();
    }

    private async Task<Dictionary<string, string>> ResolveUserNamesAsync(IEnumerable<string?> ids, CancellationToken ct)
    {
        var wanted = ids.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!).Distinct().ToList();
        var result = new Dictionary<string, string>();
        if (wanted.Count == 0) return result;
        var guids = wanted.Select(x => Guid.TryParse(x, out var g) ? g : (Guid?)null)
            .Where(x => x is not null).Select(x => x!.Value).ToList();
        if (guids.Count == 0) return result;

        try
        {
            var users = await _db.Users.AsNoTracking()
                .Where(u => guids.Contains(u.Id))
                .Select(u => new { u.Id, u.FullName, u.Email, u.UserName })
                .ToListAsync(ct);
            foreach (var user in users)
            {
                var label = !string.IsNullOrWhiteSpace(user.FullName)
                    ? user.FullName
                    : !string.IsNullOrWhiteSpace(user.Email) ? user.Email! : user.UserName ?? "Administrator";
                result[user.Id.ToString()] = label;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Expense user names could not be loaded.");
        }
        return result;
    }
}
