using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Models.Enums;
using VedhanthFoundation.Services.Seo;

namespace VedhanthFoundation.Tests;

public class SeoServiceTests
{
    private static SiteSeoService CreateService(string? siteUrl = "https://www.vedhanthfoundation.org", string? requestHost = null)
    {
        var http = new TestHttpContextAccessor();
        if (requestHost is not null)
        {
            var context = new DefaultHttpContext();
            context.Request.Scheme = "https";
            context.Request.Host = new HostString(requestHost);
            context.Request.Path = "/about";
            http.HttpContext = context;
        }

        var options = Microsoft.Extensions.Options.Options.Create(new SiteSeoOptions
        {
            SiteUrl = siteUrl,
            SiteName = "Vedhanth Janseva Foundation",
            Locality = "Belagavi",
            Region = "Karnataka",
            DefaultDescription = "Community welfare non-profit in Belagavi."
        });
        return new SiteSeoService(options, http);
    }

    private sealed class TestHttpContextAccessor : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; }
    }

    [Fact]
    public void CanonicalUsesConfiguredOriginAndStripsQueryAndFragment()
    {
        var seo = CreateService("https://www.vedhanthfoundation.org/");

        Assert.Equal("https://www.vedhanthfoundation.org/campaigns/education", seo.CanonicalUrl("/campaigns/education/?utm_source=x#top"));
    }

    [Fact]
    public void CanonicalRejectsProtocolRelativeAndExternalInput()
    {
        var seo = CreateService();

        Assert.Equal("https://www.vedhanthfoundation.org/our-work", seo.CanonicalUrl("//evil.example/our-work"));
        Assert.Equal("https://www.vedhanthfoundation.org/contact", seo.CanonicalUrl("https://evil.example/contact?x=1"));
    }

    [Fact]
    public void BaseUrlIgnoresLoopbackRequestHostWhenSiteUrlMissing()
    {
        var local = CreateService(null, "localhost");
        var publicHost = CreateService(null, "vedhanthfoundation.org");

        Assert.Equal(string.Empty, local.BaseUrl);
        Assert.Equal("/about", local.CanonicalUrl("/about"));
        Assert.Equal("https://vedhanthfoundation.org", publicHost.BaseUrl);
    }

    [Fact]
    public void AbsoluteUrlHandlesRelativeAndAbsoluteValues()
    {
        var seo = CreateService();

        Assert.Equal("https://www.vedhanthfoundation.org/donate", seo.AbsoluteUrl("donate"));
        Assert.Equal("https://www.vedhanthfoundation.org/donate", seo.AbsoluteUrl("/donate"));
        Assert.Equal("https://example.com/x", seo.AbsoluteUrl("https://example.com/x"));
    }

    [Fact]
    public void OrganizationJsonLdIsValidAndOmitsMissingFields()
    {
        var seo = CreateService();
        var json = seo.OrganizationJsonLd(new OrganizationProfile
        {
            LegalName = "Vedhanth Janseva Foundation",
            City = "Belagavi",
            State = "Karnataka",
            PostalCode = "591143",
            PrimaryPhone = "09741762860",
            PublicEmail = null
        });

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.Equal("NGO", root.GetProperty("@type").GetString());
        Assert.Equal("https://www.vedhanthfoundation.org/#organization", root.GetProperty("@id").GetString());
        Assert.Equal("Belagavi", root.GetProperty("address").GetProperty("addressLocality").GetString());
        Assert.False(root.TryGetProperty("email", out _));
        Assert.Equal("09741762860", root.GetProperty("telephone").GetString());
    }

    [Fact]
    public void BreadcrumbJsonLdNumbersItemsFromHome()
    {
        var seo = CreateService();
        var json = seo.BreadcrumbJsonLd(new[]
        {
            new SeoBreadcrumb("Our work", "/our-work"),
            new SeoBreadcrumb("Education", "/our-work/education")
        });

        using var doc = JsonDocument.Parse(json);
        var items = doc.RootElement.GetProperty("itemListElement");
        Assert.Equal(3, items.GetArrayLength());
        Assert.Equal("Home", items[0].GetProperty("name").GetString());
        Assert.Equal(2, items[1].GetProperty("position").GetInt32());
        Assert.Equal(3, items[2].GetProperty("position").GetInt32());
        Assert.Equal("https://www.vedhanthfoundation.org/our-work/education", items[2].GetProperty("item").GetString());
    }

    [Fact]
    public void EventJsonLdReflectsDriveState()
    {
        var seo = CreateService();
        var json = seo.EventJsonLd(new WelfareDrive
        {
            Title = "Winter support drive",
            Slug = "winter-support",
            DriveState = DriveStatus.Completed,
            StartedAtUtc = new DateTime(2026, 1, 10),
            CompletedAtUtc = new DateTime(2026, 1, 20)
        });

        using var doc = JsonDocument.Parse(json);
        Assert.Equal("Event", doc.RootElement.GetProperty("@type").GetString());
        Assert.Equal("https://schema.org/EventCompleted", doc.RootElement.GetProperty("eventStatus").GetString());
        Assert.Equal("https://www.vedhanthfoundation.org/activities/winter-support", doc.RootElement.GetProperty("url").GetString());
    }

    [Fact]
    public void StaticPagesContainNoDuplicatesOrPrivateRoutes()
    {
        var pages = CreateService().StaticPages();

        Assert.Equal(pages.Count, pages.Select(page => page.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Contains(pages, page => page.Path == "/");
        Assert.Contains(pages, page => page.Path == "/gallery");
        Assert.DoesNotContain(pages, page => page.Path.StartsWith("/admin", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(pages, page => page.Path.Contains("thanks", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(pages, page => page.Path.Contains("/track", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("/admin", true)]
    [InlineData("/admin/campaigns", true)]
    [InlineData("/track/donate", true)]
    [InlineData("/request-help/received", true)]
    [InlineData("/donate/thanks/", true)]
    [InlineData("/home/status", true)]
    [InlineData("/health", true)]
    [InlineData("/", false)]
    [InlineData("/donate", false)]
    [InlineData("/campaigns/education", false)]
    public void NoIndexPathsCoverPrivateAndTransactionalRoutes(string path, bool expected)
    {
        Assert.Equal(expected, SeoIndexPolicy.IsNoIndexPath(path));
    }

    [Fact]
    public void IndexingDefaultsToProductionOnlyAndAllowsExplicitOverride()
    {
        var empty = new ConfigurationBuilder().Build();
        var allow = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Seo:AllowIndexing"] = "true" })
            .Build();
        var deny = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Seo:AllowIndexing"] = "false" })
            .Build();

        Assert.True(SeoIndexPolicy.AllowIndexing("Production", empty));
        Assert.False(SeoIndexPolicy.AllowIndexing("Staging", empty));
        Assert.False(SeoIndexPolicy.AllowIndexing("Development", empty));
        Assert.True(SeoIndexPolicy.AllowIndexing("Staging", allow));
        Assert.False(SeoIndexPolicy.AllowIndexing("Production", deny));
    }

    [Fact]
    public void WebSiteJsonLdSerializesWithLanguageAndPublisher()
    {
        var seo = CreateService();

        using var doc = JsonDocument.Parse(seo.WebSiteJsonLd());
        Assert.Equal("WebSite", doc.RootElement.GetProperty("@type").GetString());
        Assert.Equal("en-IN", doc.RootElement.GetProperty("inLanguage").GetString());
        Assert.Equal("https://www.vedhanthfoundation.org/#organization",
            doc.RootElement.GetProperty("publisher").GetProperty("@id").GetString());
    }
}
