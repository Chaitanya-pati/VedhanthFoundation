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
