using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.ViewModels;

public class ExpenseFormViewModel
{
    public Guid? Id { get; set; }
    public Guid CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string PayeeName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public ExpensePaymentMethod PaymentMethod { get; set; } = ExpensePaymentMethod.BankTransfer;
    public string? PaymentReference { get; set; }
    public DateTime? IncurredOnUtc { get; set; }
    public Guid? CampaignId { get; set; }
    public string? Notes { get; set; }
    public IReadOnlyList<ExpenseCategory> Categories { get; set; } = Array.Empty<ExpenseCategory>();
    public IReadOnlyList<FundraisingCampaign> Campaigns { get; set; } = Array.Empty<FundraisingCampaign>();
    public bool IsEdit => Id is not null;

    public ExpenseInput ToInput() => new(
        CategoryId,
        Title ?? string.Empty,
        PayeeName ?? string.Empty,
        Amount,
        string.IsNullOrWhiteSpace(Currency) ? "INR" : Currency,
        PaymentMethod,
        PaymentReference,
        IncurredOnUtc ?? DateTime.UtcNow,
        CampaignId,
        Notes);

    public static ExpenseFormViewModel FromExpense(
        Expense expense,
        IReadOnlyList<ExpenseCategory> categories,
        IReadOnlyList<FundraisingCampaign> campaigns) => new()
    {
        Id = expense.Id,
        CategoryId = expense.CategoryId,
        Title = expense.Title,
        PayeeName = expense.PayeeName,
        Amount = expense.Amount,
        Currency = expense.Currency,
        PaymentMethod = expense.PaymentMethod,
        PaymentReference = expense.PaymentReference,
        IncurredOnUtc = expense.IncurredOnUtc,
        CampaignId = expense.CampaignId,
        Notes = expense.Notes,
        Categories = categories,
        Campaigns = campaigns
    };
}

public class ExpenseCategoryFormViewModel
{
    public Guid? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ExpenseCategoryInput ToInput() => new(Name ?? string.Empty, Description, DisplayOrder, IsActive);

    public static ExpenseCategoryFormViewModel FromCategory(ExpenseCategory category) => new()
    {
        Id = category.Id,
        Name = category.Name,
        Description = category.Description,
        DisplayOrder = category.DisplayOrder,
        IsActive = category.IsActive
    };
}
