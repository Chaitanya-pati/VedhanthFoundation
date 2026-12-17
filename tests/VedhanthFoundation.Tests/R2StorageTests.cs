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
        Assert.Equal("website/media/2026/12/a.webp", service.BuildObjectKey("/media/2026/12/a.webp"));
    }

    [Fact]
    public void EmptyFolderStoresAtBucketRoot()
    {
        var service = Service(new R2Options { Folder = "" });
        Assert.Equal("media/2026/12/a.webp", service.BuildObjectKey("media/2026/12/a.webp"));
    }

    [Fact]
    public void PublicUrlBuildsFromEndpointAndBucket()
    {
        var service = Service(new R2Options
        {
            Endpoint = "https://abc123.r2.cloudflarestorage.com",
            Bucket = "site-media",
            Folder = "website"
        });
        Assert.Equal(
            "https://abc123.r2.cloudflarestorage.com/site-media/website/media/2026/12/a.webp",
            service.PublicUrl("website/media/2026/12/a.webp"));
    }

    [Fact]
    public void ContentImagesResolvesConfiguredFolderAndLegacyUploads()
    {
        ContentImages.Configure("https://pub-1234.r2.dev", "website");
        Assert.Equal("https://pub-1234.r2.dev/website/media/2026/12/a.webp",
            ContentImages.MediaUrl("website/media/2026/12/a.webp"));
        Assert.Equal("https://pub-1234.r2.dev/uploads/media/old.webp",
            ContentImages.MediaUrl("/uploads/media/old.webp"));
        Assert.Equal("/images/photos/education.webp", ContentImages.MediaUrl("images/photos/education.webp"));
    }

    [Fact]
    public void ContentImagesKeepsLocalPathsWhenR2Unconfigured()
    {
        ContentImages.Configure(null, "uploads");
        Assert.Equal("/images/photos/education.webp", ContentImages.MediaUrl("images/photos/education.webp"));
    }
}
