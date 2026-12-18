# Technical SEO Implementation

## Architecture

| Component | File | Responsibility |
|---|---|---|
| SEO service | `VedhanthFoundation/Services/Seo/SiteSeoService.cs` | Options, canonical/absolute URL safety, Open Graph defaults, JSON-LD builders (Organization, WebSite, Breadcrumb, Service, Event, etc.), static page inventory, null-safe JSON-LD serialization |
| SEO options | `SiteSeoOptions` in `SiteSeoService.cs` | `SiteName`, `SiteUrl`, `DefaultTitle`, `DefaultDescription`, default image, Twitter handle, locality/region, verification tokens, `EnableLlmsTxt`, `IndexNowKey` |
| Analytics options | `VedhanthFoundation/Services/Seo/AnalyticsOptions.cs` | Config-driven GA4/GTM IDs, consent requirement, outbound tracking |
| Indexation policy | `VedhanthFoundation/Services/Seo/SeoIndexPolicy.cs` | Production-only indexing default, explicit `Seo:AllowIndexing` override, private/noindex path rules |
| ViewData helpers | `VedhanthFoundation/Services/Seo/SeoViewDataExtensions.cs` | `AddStructuredData`, `AddBreadcrumbs` |
| Routes | `VedhanthFoundation/Controllers/SeoController.cs` | `/sitemap.xml`, `/robots.txt`, opt-in `/llms.txt`, opt-in IndexNow key file |
| Layout metadata | `VedhanthFoundation/Views/Shared/_Layout.cshtml` | Title, description, canonical, robots, Open Graph, Twitter, verification meta, CSP-nonce JSON-LD, analytics partial |
| Analytics partial/script | `Views/Shared/_Analytics.cshtml`, `wwwroot/js/analytics.js` | Consent-aware GA4/GTM loading, PII-free conversion/engagement events |
| Security/CSP | `VedhanthFoundation/Program.cs` | CSP nonce, analytics origin allowances only when configured, `X-Robots-Tag` rules, compression |
| Config | `appsettings.json` | `Seo` and `Analytics` sections |

## Canonical and URL safety

- One canonical tag is emitted in `_Layout.cshtml` from `Seo.CanonicalUrl(ViewData["Canonical"] as string)`.
- `CanonicalUrl`:
  - strips query strings and fragments;
  - removes trailing slash except root;
  - extracts the path from absolute URLs and protocol-relative (`//host/path`) input so third-party hosts cannot leak into canonicals;
  - preserves path casing (no forced lowercasing that could break case-sensitive slugs).
- `BaseUrl` uses configured `Seo:SiteUrl` first. When unset, it only falls back to the request host for public hostnames; `localhost`, loopback, private-range and `.local/.internal/.test` hosts return an empty base, so localhost canonicals are never emitted.

## Indexation and environment protection

- `SeoIndexPolicy.AllowIndexing(environment, configuration)` returns `Seo:AllowIndexing` when explicitly set; otherwise `true` only for `Production`.
- Non-production environments:
  - `robots.txt` returns `User-agent: * / Disallow: /`;
  - middleware adds `X-Robots-Tag: noindex, nofollow, noarchive`;
  - layout renders `noindex, nofollow` regardless of page-level robots.
- Private/transactional paths always get `X-Robots-Tag` and are disallowed in production robots: `/admin`, `/track`, `/request-help/received`, `/donate/thanks`, `/volunteer/thanks`, `/home/status`, `/home/error`, `/health`.
- Published-only content: sitemap uses `GetServicesAsync`, `GetPublishedAsync`, and published activity queries; unpublished CMS records are excluded.

## XML sitemap and robots

- `/sitemap.xml` lists public static pages (`Seo.StaticPages()`), published services, published campaigns and published activities/events.
- `<lastmod>` uses entity modification/start/completion dates where available.
- `/robots.txt` disallows private paths, allows public content and advertises the sitemap when `SiteUrl` is configured. Production only (non-production disallows all).
- The sitemap is intentionally a single sitemap: current content volume does not require a sitemap index; `SeoController` can be split into child sitemaps if published content grows into thousands of URLs.

## Metadata and Open Graph

- Every public page sets `ViewData["Title"]`, `ViewData["Description"]`; layout derives `<title>`, meta description, canonical, `og:title`, `og:description`, `og:type`, `og:url`, `og:image`, `og:site_name`, `og:locale` and Twitter card tags.
- CMS detail pages use `SeoTitle`/`SeoDescription` when supplied, then fall back to title/summary/tagline.
- Absolute Open Graph image URLs use `Seo.AbsoluteUrl`; the default image now points to an existing asset (`/images/site/community-shelter-volunteers.jpg`).
- Verification meta tags are rendered only when configured: `google-site-verification`, `msvalidate.01`.

## Structured data

See `09_STRUCTURED_DATA_REPORT.md`.

## Analytics and privacy

See `14_ANALYTICS_CONFIGURATION.md`.

## Other technical measures

- HTTPS/HSTS and security headers handled in `Program.cs`.
- Response compression includes HTML, JSON, XML, CSS, JS and SVG.
- Output caching configured on public controllers (existing behavior unchanged).
- Responsive image markup via `ContentImages.Picture` with eager hero loading and lazy below-fold images.
- No `hreflang` emitted because no genuine localized versions exist; translation candidates are documented in `07_MULTILINGUAL_KEYWORDS.csv`.

## Configuration reference

```json
{
  "Seo": {
    "SiteName": "Vedhanth Janseva Foundation",
    "SiteUrl": "https://your-production-domain.example",
    "GoogleSiteVerification": "",
    "BingSiteVerification": "",
    "EnableLlmsTxt": false,
    "IndexNowKey": ""
  },
  "Analytics": {
    "Enabled": false,
    "Ga4MeasurementId": "",
    "GtmContainerId": "",
    "RequireConsent": false,
    "TrackOutboundLinks": true
  }
}
```

Pending production value: **`Seo:SiteUrl` must be set to the final HTTPS canonical domain before launch** (not supplied in the repository). `Seo:AllowIndexing` is normally omitted; set it only to override environment default (for example, `true` on a production-like staging domain that should be crawled, or `false` to force noindex in production during maintenance).
