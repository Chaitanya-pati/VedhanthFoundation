# Initial SEO Audit — Vedhanth Janseva Foundation

Date: 2026-12-17
Scope: repository audit of the ASP.NET Core 8.0 MVC application (no live production crawl was available).

## Public routes found

| Route | Controller / view | Indexable | Notes |
|---|---|---|---|
| `/` | `HomeController.Index` / `Views/Home/Index.cshtml` | Yes | Organization, WebSite and FAQ-style content sections from CMS/demo content |
| `/about` | `PublicContentControllers` (`About`) | Yes | Organization overview |
| `/about/mission` | `AboutController.Mission` | Yes | Mission, vision, values |
| `/about/trustees` | `AboutController.Trustees` | Yes | Trustee profiles |
| `/our-work` | `ServicesController.Index` (`/our-work`) | Yes | Service listing |
| `/our-work/{slug}` | `ServicesController.Details` | Yes (published only) | Service JSON-LD + breadcrumbs |
| `/campaigns` | `CampaignsController.Index` | Yes | Published campaigns listing |
| `/campaigns/{slug}` | `CampaignsController.Details` | Yes (published only) | DonateAction + breadcrumbs |
| `/activities` | `ActivitiesController.Index` | Yes | Published activities listing |
| `/activities/{slug}` | `ActivitiesController.Details` | Yes (published only) | Event JSON-LD + breadcrumbs |
| `/gallery` | `GalleryController.Index` | Yes | Images with alt text |
| `/transparency` | `TransparencyController.Index` | Yes | Certifications and documents |
| `/contact` | `ContactController.Index` | Yes | Address and contact details |
| `/policies/{slug}` | `PolicyController.Index` | Yes | Privacy, terms, donation/refund policies |
| `/donate` | donation form | Yes | Transactional conversion page |
| `/volunteer` | volunteer form | Yes | Recruitment page |
| `/request-help` | help request form | Yes | Public intake form |
| `/request-help/received`, `/donate/thanks`, `/volunteer/thanks` | confirmation pages | No | Private/transactional, excluded in robots and headers |
| `/admin/*` | Admin area | No | Disallowed in robots, noindex header |
| `/track/*`, `/health`, `/home/status`, `/home/error` | utility/error routes | No | noindex header |
| `/sitemap.xml`, `/robots.txt` | `SeoController` | n/a | Crawl control and discovery |
| `/llms.txt` | `SeoController.LlmsTxt` | Optional, disabled by default | Non-ranking summary |
| `/{key}.txt` | `SeoController.IndexNowKey` | Optional, disabled by default | IndexNow key verification |

## Existing implementation reviewed

- Central `ISiteSeoService` / `SiteSeoService` (titles, descriptions, canonical, Open Graph, Twitter cards, JSON-LD builders, static page list, absolute URL helpers).
- `SeoController` serving `/sitemap.xml` and `/robots.txt` from published content.
- `_Layout.cshtml` rendering metadata, canonical, Open Graph, Twitter, robots, JSON-LD and CSP nonce.
- Per-page metadata and structured data in controllers (Home, Services, Campaigns, Activities, Policies, Gallery, Contact, Transparency).
- `Program.cs` security headers, CSP, response compression and noindex header middleware.
- `ContentImages.Picture` helper emitting responsive image markup with eager/lazy loading.

## Technical issues identified

| # | Issue | Severity | Status |
|---|---|---|---|
| 1 | Non-production environments (Development/Staging) were indexable; robots always allowed crawling | High | Fixed — `SeoIndexPolicy` + response-header middleware + robots disallow + layout robots override |
| 2 | `X-Robots-Tag` list missed `/request-help/received` and repeated prefix logic (`/track` matched unrelated paths) | Medium | Fixed — centralized `SeoIndexPolicy.IsNoIndexPath` with path boundaries |
| 3 | Canonical generator lowercased paths (risk for case-sensitive slugs) and allowed `//host/path` or absolute third-party input to leak into canonical | High | Fixed — path extraction, query/fragment stripping, protocol-relative and external hosts reduced to same-site path |
| 4 | Canonical fallback used request host even for `localhost`/private hosts, risking localhost canonicals | High | Fixed — `BaseUrl` rejects loopback/private/internal hosts when `Seo:SiteUrl` is unset |
| 5 | Null-valued JSON-LD entries (e.g. `email: null`) were serialized | Medium | Fixed — recursive null pruning in `SerializeJsonLd` |
| 6 | Self-referential `hreflang` tags emitted although no localized page versions exist | Low | Fixed — removed until genuine translations exist |
| 7 | `Seo:DefaultImage` pointed to a non-existent file (`/images/demo/child-welfare.jpg`) | High | Fixed — points to existing `/images/site/community-shelter-volunteers.jpg` |
| 8 | No Search Console / Bing verification meta support | Medium | Added — config-driven `Seo:GoogleSiteVerification`, `Seo:BingSiteVerification` |
| 9 | No analytics integration | Medium | Added — config-driven GA4/GTM with consent mode and PII-free event tracking |
| 10 | No opt-in `llms.txt` or IndexNow key support | Low | Added — opt-in config flags |
| 11 | Automated tests covered only R2 storage, no SEO tests | High | Fixed — 20 new SEO tests (35 total passing) |
| 12 | No SEO research/implementation documentation | Medium | Fixed — this `docs/SEO/` set |
| 13 | Two different phone numbers appear in the brief (`097417 62860`) and public header (`+91-9724805192`) | High (NAP consistency) | **Open** — owner must confirm the single official number; not changed in visible UI |

## Metadata coverage baseline

- All public static pages set `ViewData["Title"]` and `ViewData["Description"]`; `_Layout.cshtml` emits unique title, description, canonical, Open Graph, Twitter card, robots and JSON-LD.
- Published detail pages resolve title/description from CMS SEO fields with sensible fallbacks; unpublished/archived records are not returned by `GetPublishedAsync` / `GetBySlugAsync`, so they drop out of sitemap and metadata routes.
- Duplicate canonical risk is prevented by a single canonical tag in the root layout; no nested layout emits another.

## Constraints respected

- No visual design, content, navigation, form, workflow or admin-portal changes.
- No database schema or migration changes.
- No fabricated certifications, statistics, reviews or locations.
