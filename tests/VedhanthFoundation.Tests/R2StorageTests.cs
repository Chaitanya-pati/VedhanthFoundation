using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VedhanthFoundation.Helpers;
using VedhanthFoundation.Services;

namespace VedhanthFoundation.Tests;

public class R2StorageTests
{
    private static R2StorageService Service(R2Options options) =>
        new(Microsoft.Extensions.Options.Options.Create(options), NullLogger<R2StorageService>.Instance);

    [Fact]
    public void EndpointDerivedFromAccountId()
    {
        var options = new R2Options { AccountId = "abc123", Bucket = "site-media" };
        Assert.Equal("https://abc123.r2.cloudflarestorage.com", options.ServiceEndpoint);
        Assert.Equal("https://abc123.r2.cloudflarestorage.com/site-media", options.ResolvePublicBaseUrl());
    }

    [Fact]
    public void S3EndpointGetsBucketAppended()
    {
        var options = new R2Options
        {
            Endpoint = "https://abc123.r2.cloudflarestorage.com/",
            Bucket = "/site-media/",
            Folder = "website"
        };
        Assert.Equal("https://abc123.r2.cloudflarestorage.com/site-media", options.ResolvePublicBaseUrl());
    }

    [Fact]
    public void PublicHostEndpointUsedAsIs()
    {
        var options = new R2Options
        {
            Endpoint = "https://pub-1234.r2.dev",
            Bucket = "site-media",
            Folder = "website"
        };
        Assert.Equal("https://pub-1234.r2.dev", options.ResolvePublicBaseUrl());
    }

    [Fact]
    public void PublicBaseUrlOverrideWins()
    {
        var options = new R2Options
        {
            AccountId = "abc123",
            Endpoint = "https://abc123.r2.cloudflarestorage.com",
            Bucket = "site-media",
            PublicBaseUrl = "https://media.example.org/"
        };
        Assert.Equal("https://media.example.org", options.ResolvePublicBaseUrl());
    }

    [Fact]
    public void NoPublicBaseWithoutBucket()
    {
        var options = new R2Options { AccountId = "abc123", Bucket = "" };
        Assert.Null(options.ResolvePublicBaseUrl());
    }

    [Fact]
    public void ObjectKeyUsesFolder()
    {
        var service = Service(new R2Options { Folder = "/website/" });
        Assert.Equal("website/a.webp", service.BuildObjectKey("/a.webp"));
        Assert.Equal("website/a.webp", service.BuildObjectKey("wwwroot/website/a.webp"));
    }

    [Fact]
    public void EmptyFolderStoresAtBucketRoot()
    {
        var service = Service(new R2Options { Folder = "" });
        Assert.Equal("a.webp", service.BuildObjectKey("a.webp"));
    }

    [Fact]
    public void PublicUrlBuildsFromEndpointBucketAndFolder()
    {
        var service = Service(new R2Options
        {
            Endpoint = "https://abc123.r2.cloudflarestorage.com",
            Bucket = "site-media",
            Folder = "website"
        });
        Assert.Equal(
            "https://abc123.r2.cloudflarestorage.com/site-media/website/a.webp",
            service.PublicUrl("website/a.webp"));
    }

    [Fact]
    public void EndpointWithBucketDoesNotDuplicateBucket()
    {
        var options = new R2Options
        {
            Endpoint = "https://abc123.r2.cloudflarestorage.com/site-media/",
            Bucket = "site-media",
            Folder = "website"
        };
        Assert.Equal("https://abc123.r2.cloudflarestorage.com/site-media", options.ResolvePublicBaseUrl());
        Assert.Equal("https://abc123.r2.cloudflarestorage.com", options.EndpointBase);
        var service = Service(options);
        Assert.Equal(
            "https://abc123.r2.cloudflarestorage.com/site-media/website/a.webp",
            service.PublicUrl("website/a.webp"));
    }

    [Fact]
    public void ContentImagesResolvesConfiguredFolderAndDropsLegacyPrefixes()
    {
        ContentImages.Configure("https://abc123.r2.cloudflarestorage.com/site-media", "website");
        Assert.Equal("https://abc123.r2.cloudflarestorage.com/site-media/website/a.webp",
            ContentImages.MediaUrl("website/a.webp"));
        Assert.Equal("https://abc123.r2.cloudflarestorage.com/site-media/website/a.webp",
            ContentImages.MediaUrl("/wwwroot/website/a.webp"));
        Assert.Equal("/images/photos/education.webp", ContentImages.MediaUrl("images/photos/education.webp"));
    }

    [Fact]
    public void ContentImagesKeepsLocalPathsWhenR2Unconfigured()
    {
        ContentImages.Configure(null, "uploads");
        Assert.Equal("/images/photos/education.webp", ContentImages.MediaUrl("images/photos/education.webp"));
    }

    [Fact]
    public void CloudflareS3HostIsNotPublicButR2DevIs()
    {
        var s3Only = new R2Options
        {
            AccountId = "abc123",
            Endpoint = "https://abc123.r2.cloudflarestorage.com",
            Bucket = "site-media"
        };
        Assert.False(s3Only.HasPublicHost);

        var withPublicBase = new R2Options
        {
            AccountId = "abc123",
            Endpoint = "https://abc123.r2.cloudflarestorage.com",
            Bucket = "site-media",
            PublicBaseUrl = "https://pub-1234.r2.dev"
        };
        Assert.True(withPublicBase.HasPublicHost);

        var publicEndpoint = new R2Options { Endpoint = "https://pub-1234.r2.dev", Bucket = "site-media" };
        Assert.True(publicEndpoint.HasPublicHost);
    }

    [Fact]
    public void ContentImagesServesKeysFromOtherFoldersThroughProxy()
    {
        ContentImages.Configure(null, "website", proxyR2: true);
        Assert.Equal("/media/photos/old.webp", ContentImages.MediaUrl("photos/old.webp"));
        Assert.Equal("/media/oldroot.webp", ContentImages.MediaUrl("oldroot.webp"));
        Assert.Equal("/images/site/education-classroom.jpg", ContentImages.MediaUrl("images/site/education-classroom.jpg"));
    }

    [Fact]
    public void ContentImagesKeepsStoredAbsoluteUrls()
    {
        ContentImages.Configure(null, "website", proxyR2: true);
        Assert.Equal("https://media.example.org/a.webp", ContentImages.MediaUrl("https://media.example.org/a.webp"));
    }

    [Fact]
    public void ContentImagesUsesSameOriginProxyWhenNoPublicHost()
    {
        ContentImages.Configure(null, "website", proxyR2: true);
        Assert.Equal("/media/website/a.webp", ContentImages.MediaUrl("website/a.webp"));
        Assert.Equal("/media/website/a.webp", ContentImages.MediaUrl("/wwwroot/website/a.webp"));
        Assert.Equal("/images/photos/education.webp", ContentImages.MediaUrl("images/photos/education.webp"));
    }
}

public class ExpenseAndInvoiceTests
{
    [Fact]
    public void ExpenseWorkflowOnlyAllowsLegalTransitions()
    {
        Assert.True(VedhanthFoundation.Models.Entities.ExpenseWorkflow.CanApprove(VedhanthFoundation.Models.Enums.ExpenseStatus.Pending));
        Assert.True(VedhanthFoundation.Models.Entities.ExpenseWorkflow.CanMarkPaid(VedhanthFoundation.Models.Enums.ExpenseStatus.Approved));
        Assert.True(VedhanthFoundation.Models.Entities.ExpenseWorkflow.CanVoid(VedhanthFoundation.Models.Enums.ExpenseStatus.Paid));
        Assert.True(VedhanthFoundation.Models.Entities.ExpenseWorkflow.CanDelete(VedhanthFoundation.Models.Enums.ExpenseStatus.Rejected));

        Assert.False(VedhanthFoundation.Models.Entities.ExpenseWorkflow.CanEdit(VedhanthFoundation.Models.Enums.ExpenseStatus.Rejected));
        Assert.False(VedhanthFoundation.Models.Entities.ExpenseWorkflow.CanApprove(VedhanthFoundation.Models.Enums.ExpenseStatus.Approved));
        Assert.False(VedhanthFoundation.Models.Entities.ExpenseWorkflow.CanMarkPaid(VedhanthFoundation.Models.Enums.ExpenseStatus.Pending));
        Assert.False(VedhanthFoundation.Models.Entities.ExpenseWorkflow.CanVoid(VedhanthFoundation.Models.Enums.ExpenseStatus.Voided));
        Assert.True(VedhanthFoundation.Models.Entities.ExpenseWorkflow.CanDelete(VedhanthFoundation.Models.Enums.ExpenseStatus.Pending));
    }

    [Fact]
    public void ExpenseSpendCountsOnlyApprovedAndPaid()
    {
        foreach (VedhanthFoundation.Models.Enums.ExpenseStatus status in Enum.GetValues<VedhanthFoundation.Models.Enums.ExpenseStatus>())
        {
            var expected = status is VedhanthFoundation.Models.Enums.ExpenseStatus.Approved or VedhanthFoundation.Models.Enums.ExpenseStatus.Paid;
            Assert.Equal(expected, VedhanthFoundation.Models.Entities.ExpenseWorkflow.CountsTowardsSpend(status));
        }
    }

    [Fact]
    public void AmountInWordsFormatsIndianNumberingAndPaise()
    {
        Assert.Equal("One Lakh Twenty Five Thousand Rupees and Fifty Paise Only", AmountInWords.IndianRupees(125000.50m));
        Assert.Equal("One Crore Rupees Only", AmountInWords.IndianRupees(10000000m));
        Assert.Equal("One Thousand Five Hundred Rupees Only", AmountInWords.IndianRupees(1500m));
        Assert.Equal("Zero Rupees Only", AmountInWords.IndianRupees(0m));
    }

    [Fact]
    public void DonationInvoiceUsesIssuedCertificateAndMarksVoidReceipts()
    {
        var donation = new VedhanthFoundation.Models.Entities.Donation
        {
            ReceiptNumber = "VJF-DN-20261218-ABCDEF",
            Amount = 2500m,
            Currency = "INR",
            Status = VedhanthFoundation.Models.Enums.DonationStatus.Confirmed,
            Wants80GReceipt = true,
            IsAnonymous = true,
            Receipt = new VedhanthFoundation.Models.Entities.DonationReceipt
            {
                ReceiptNumber = "VJF-RC-20261218-123456",
                IssuedAtUtc = new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc),
                Is80G = true
            }
        };
        var model = new VedhanthFoundation.ViewModels.DonationInvoiceViewModel { Donation = donation, Receipt = donation.Receipt };

        Assert.Equal("VJF-RC-20261218-123456", model.InvoiceNumber);
        Assert.Equal("Anonymous Donor", model.DonorName);
        Assert.Equal("Two Thousand Five Hundred Rupees Only", model.AmountInWords);
        Assert.True(model.IsReceiptIssued);
        Assert.False(model.IsVoided);

        donation.Receipt.IsVoided = true;
        Assert.True(model.IsVoided);
        Assert.False(model.IsReceiptIssued);
    }
}
