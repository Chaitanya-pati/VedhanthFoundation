using VedhanthFoundation.Helpers;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.ViewModels;

public class DonationInvoiceViewModel
{
    public OrganizationProfile? Organization { get; init; }
    public Donation Donation { get; init; } = null!;
    public DonationReceipt? Receipt { get; init; }
    public PaymentTransaction? Payment { get; init; }

    public string OrganizationName =>
        Organization is null
            ? "Vedhanth Janseva Foundation"
            : string.IsNullOrWhiteSpace(Organization.LegalName)
                ? Organization.DisplayName ?? "Vedhanth Janseva Foundation"
                : Organization.LegalName;

    public string OrganizationAddress
    {
        get
        {
            if (Organization is null) return string.Empty;
            var parts = new[]
            {
                Organization.AddressLine1, Organization.AddressLine2, Organization.City,
                Organization.State, Organization.PostalCode
            }.Where(p => !string.IsNullOrWhiteSpace(p));
            return string.Join(", ", parts);
        }
    }

    public string DonorName => Donation.IsAnonymous || Donation.Donor is null
        ? "Anonymous Donor"
        : Donation.Donor.DisplayName;

    public string? DonorEmail => Donation.IsAnonymous || Donation.Donor is null ? null : Donation.Donor.Email;
    public string? DonorPhone => Donation.IsAnonymous || Donation.Donor is null ? null : Donation.Donor.Phone;
    public string? DonorPan => Donation.IsAnonymous || Donation.Donor is null ? null : Donation.Donor.PanNumber;

    public string AmountInWords => VedhanthFoundation.Helpers.AmountInWords.IndianRupees(Donation.Amount);

    public string InvoiceNumber => Receipt?.ReceiptNumber
        ?? (Donation.Status is DonationStatus.Confirmed ? Donation.ReceiptNumber : "Not issued");

    public DateTime InvoiceDateUtc => Receipt?.IssuedAtUtc ?? Donation.ReceivedAtUtc ?? Donation.CreatedAtUtc;

    public bool IsVoided => Receipt?.IsVoided == true || Donation.Status is DonationStatus.Reversed or DonationStatus.Refunded;

    public bool IsReceiptIssued => Receipt is not null && !Receipt.IsVoided && Donation.Status == DonationStatus.Confirmed;

    public string StatusLabel => IsVoided
        ? "Void"
        : Donation.Status == DonationStatus.Confirmed ? "Paid" : Donation.Status.ToString();

    public string PaymentDetail => Payment is null
        ? "Manual entry"
        : string.IsNullOrWhiteSpace(Payment.ProviderReference)
            ? Payment.Provider
            : $"{Payment.Provider} · {Payment.ProviderReference}";

    public DateTime? PaidAtUtc => Payment?.ProcessedAtUtc ?? Donation.ReceivedAtUtc;
}
