using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.ViewModels;

public class DonationFormViewModel
{
    public Guid? Id { get; set; }
    public decimal Amount { get; set; }
    public Guid? CampaignId { get; set; }
    public string DonorName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? PanNumber { get; set; }
    public bool IsAnonymous { get; set; }
    public bool Wants80GReceipt { get; set; }
    public string? Purpose { get; set; }
    public string? DedicationNote { get; set; }
    public DonationStatus Status { get; set; } = DonationStatus.Pending;
    public DateTime? ReceivedAtUtc { get; set; }
    public string? PaymentReference { get; set; }

    public IReadOnlyList<FundraisingCampaign> Campaigns { get; set; } = Array.Empty<FundraisingCampaign>();
    public bool IsEdit => Id is not null;

    public DonationAdminInput ToInput() => new(
        Amount,
        CampaignId,
        DonorName,
        Email,
        Phone,
        PanNumber,
        IsAnonymous,
        Wants80GReceipt,
        Purpose,
        DedicationNote,
        Status,
        ReceivedAtUtc,
        PaymentReference);

    public static DonationFormViewModel FromDonation(Donation donation, IReadOnlyList<FundraisingCampaign> campaigns) => new()
    {
        Id = donation.Id,
        Amount = donation.Amount,
        CampaignId = donation.CampaignId,
        DonorName = donation.Donor?.DisplayName ?? string.Empty,
        Email = donation.Donor?.Email,
        Phone = donation.Donor?.Phone,
        PanNumber = donation.Donor?.PanNumber,
        IsAnonymous = donation.IsAnonymous,
        Wants80GReceipt = donation.Wants80GReceipt,
        Purpose = donation.Purpose,
        DedicationNote = donation.DedicationNote,
        Status = donation.Status,
        ReceivedAtUtc = donation.ReceivedAtUtc,
        Campaigns = campaigns
    };
}
