using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.ViewModels;

namespace VedhanthFoundation.Areas.Admin.Controllers;

[Area("Admin")]
public class ExpensesController : Controller
{
    private readonly IExpenseAdminService _expenses;

    public ExpensesController(IExpenseAdminService expenses)
    {
        _expenses = expenses;
    }

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet("/admin/expenses")]
    [Authorize(Policy = AdminPermissions.ExpensesRead)]
    public async Task<IActionResult> Index(
        string? q,
        ExpenseStatus? status,
        Guid? category,
        Guid? campaign,
        DateTime? from,
        DateTime? to,
        int page = 1,
        CancellationToken ct = default)
    {
        var fromUtc = from?.Date;
        var toUtc = to?.Date.AddDays(1).AddTicks(-1);
        var query = new ExpenseAdminQuery(q, status, category, campaign, fromUtc, toUtc, page < 1 ? 1 : page, 20);
        var result = await _expenses.SearchAsync(query, ct);
        ViewBag.Query = query;
        ViewBag.Summary = await _expenses.SummaryAsync(fromUtc, toUtc, ct);
        ViewBag.Categories = await _expenses.CategoriesAsync(includeInactive: true, ct);
        ViewBag.Campaigns = await _expenses.CampaignOptionsAsync(ct);
        ViewBag.Statuses = Enum.GetValues<ExpenseStatus>();
        ViewBag.From = from?.ToString("yyyy-MM-dd");
        ViewBag.To = to?.ToString("yyyy-MM-dd");
        return View(result);
    }

    [HttpGet("/admin/expenses/new")]
    [Authorize(Policy = AdminPermissions.ExpensesWrite)]
    public async Task<IActionResult> Create(CancellationToken ct = default)
    {
        var categories = await _expenses.CategoriesAsync(includeInactive: false, ct);
        var model = new ExpenseFormViewModel
        {
            IncurredOnUtc = DateTime.UtcNow,
            Categories = categories,
            Campaigns = await _expenses.CampaignOptionsAsync(ct)
        };
        if (categories.Count > 0) model.CategoryId = categories[0].Id;
        return View("Form", model);
    }

    [HttpPost("/admin/expenses/new")]
    [Authorize(Policy = AdminPermissions.ExpensesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ExpenseFormViewModel model, CancellationToken ct = default)
    {
        var result = await _expenses.CreateAsync(model.ToInput(), UserId, ct);
        if (!result.Success)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
            model.Categories = await _expenses.CategoriesAsync(includeInactive: false, ct);
            model.Campaigns = await _expenses.CampaignOptionsAsync(ct);
            return View("Form", model);
        }
        TempData["AdminSuccess"] = "Expense recorded and queued for approval.";
        return RedirectToAction(nameof(Details), new { id = result.Id });
    }

    [HttpGet("/admin/expenses/{id:guid}")]
    [Authorize(Policy = AdminPermissions.ExpensesRead)]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct = default)
    {
        var detail = await _expenses.GetAsync(id, ct);
        if (detail is null)
        {
            TempData["AdminError"] = "That expense could not be found.";
            return RedirectToAction(nameof(Index));
        }
        return View(detail);
    }

    [HttpGet("/admin/expenses/{id:guid}/edit")]
    [Authorize(Policy = AdminPermissions.ExpensesWrite)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct = default)
    {
        var detail = await _expenses.GetAsync(id, ct);
        if (detail is null)
        {
            TempData["AdminError"] = "That expense could not be found.";
            return RedirectToAction(nameof(Index));
        }
        if (detail.Expense.Status != ExpenseStatus.Pending)
        {
            TempData["AdminError"] = "Only pending expenses can be edited.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var categories = await _expenses.CategoriesAsync(includeInactive: true, ct);
        var campaigns = await _expenses.CampaignOptionsAsync(ct);
        return View("Form", ExpenseFormViewModel.FromExpense(detail.Expense, categories, campaigns));
    }

    [HttpPost("/admin/expenses/{id:guid}/edit")]
    [Authorize(Policy = AdminPermissions.ExpensesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, ExpenseFormViewModel model, CancellationToken ct = default)
    {
        model.Id = id;
        var result = await _expenses.UpdateAsync(id, model.ToInput(), UserId, ct);
        if (!result.Success)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
            model.Categories = await _expenses.CategoriesAsync(includeInactive: true, ct);
            model.Campaigns = await _expenses.CampaignOptionsAsync(ct);
            return View("Form", model);
        }
        TempData["AdminSuccess"] = "Expense updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/expenses/{id:guid}/approve")]
    [Authorize(Policy = AdminPermissions.ExpensesApprove)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct = default)
    {
        var result = await _expenses.ApproveAsync(id, UserId, ct);
        SetFlash(result, result.Success ? "Expense approved." : result.Errors.FirstOrDefault());
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/expenses/{id:guid}/paid")]
    [Authorize(Policy = AdminPermissions.ExpensesApprove)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkPaid(Guid id, string? paymentReference, CancellationToken ct = default)
    {
        var result = await _expenses.MarkPaidAsync(id, UserId, paymentReference, ct);
        SetFlash(result, result.Success ? "Expense marked as paid." : result.Errors.FirstOrDefault());
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/expenses/{id:guid}/reject")]
    [Authorize(Policy = AdminPermissions.ExpensesApprove)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(Guid id, string? reason, CancellationToken ct = default)
    {
        var result = await _expenses.RejectAsync(id, reason ?? string.Empty, UserId, ct);
        SetFlash(result, result.Success ? "Expense rejected." : result.Errors.FirstOrDefault());
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/expenses/{id:guid}/void")]
    [Authorize(Policy = AdminPermissions.ExpensesApprove)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Void(Guid id, string? reason, CancellationToken ct = default)
    {
        var result = await _expenses.VoidAsync(id, reason ?? string.Empty, UserId, ct);
        SetFlash(result, result.Success ? "Expense voided." : result.Errors.FirstOrDefault());
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/admin/expenses/{id:guid}/delete")]
    [Authorize(Policy = AdminPermissions.ExpensesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
    {
        var result = await _expenses.DeleteAsync(id, UserId, ct);
        if (!result.Success)
        {
            SetFlash(result, result.Errors.FirstOrDefault());
            return RedirectToAction(nameof(Details), new { id });
        }
        TempData["AdminSuccess"] = "Expense deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/admin/expenses/categories")]
    [Authorize(Policy = AdminPermissions.ExpensesRead)]
    public async Task<IActionResult> Categories(CancellationToken ct = default)
    {
        var categories = await _expenses.CategoriesAsync(includeInactive: true, ct);
        return View(categories);
    }

    [HttpPost("/admin/expenses/categories")]
    [Authorize(Policy = AdminPermissions.ExpensesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCategory(ExpenseCategoryFormViewModel model, CancellationToken ct = default)
    {
        var result = await _expenses.SaveCategoryAsync(null, model.ToInput(), UserId, ct);
        if (!result.Success)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
            ViewData["NewCategory"] = model;
            return View("Categories", await _expenses.CategoriesAsync(includeInactive: true, ct));
        }
        TempData["AdminSuccess"] = "Expense category added.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost("/admin/expenses/categories/{id:guid}")]
    [Authorize(Policy = AdminPermissions.ExpensesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCategory(Guid id, ExpenseCategoryFormViewModel model, CancellationToken ct = default)
    {
        model.Id = id;
        var result = await _expenses.SaveCategoryAsync(id, model.ToInput(), UserId, ct);
        if (!result.Success)
        {
            TempData["AdminError"] = result.Errors.FirstOrDefault() ?? "The category could not be saved.";
        }
        else
        {
            TempData["AdminSuccess"] = "Expense category updated.";
        }
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost("/admin/expenses/categories/{id:guid}/toggle")]
    [Authorize(Policy = AdminPermissions.ExpensesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCategory(Guid id, bool active, CancellationToken ct = default)
    {
        var result = await _expenses.SetCategoryActiveAsync(id, active, UserId, ct);
        if (!result.Success) TempData["AdminError"] = result.Errors.FirstOrDefault() ?? "The category could not be updated.";
        else TempData["AdminSuccess"] = active ? "Category activated." : "Category deactivated.";
        return RedirectToAction(nameof(Categories));
    }

    private void SetFlash(ExpenseAdminOutcome result, string? message)
    {
        if (result.Success) TempData["AdminSuccess"] = message;
        else TempData["AdminError"] = message;
    }
}
