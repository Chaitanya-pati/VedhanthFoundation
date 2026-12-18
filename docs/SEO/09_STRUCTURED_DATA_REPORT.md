# Structured Data Report

All JSON-LD is generated server-side in `SiteSeoService` and emitted in `_Layout.cshtml` with a CSP nonce. Empty/null properties are stripped recursively before serialization so invalid or empty fields are not output. Existing site content is not altered; only verified data supplied by the CMS/organization profile is emitted.

## Implemented types

| Schema type | Where emitted | Purpose | Data source |
|---|---|---|---|
| `NGO` / `Organization` | Homepage (`OrganizationJsonLd`) | Entity identity, address, phone, logo, founder, sameAs, areaServed | `OrganizationProfile` CMS/demo data + `Seo` options |
| `WebSite` | Homepage (`WebSiteJsonLd`) | Site name, URL, language `en-IN`, publisher reference | `SiteSeoService` |
| `WebPage` | Homepage | Page identity and relationship to WebSite/Organization | Home controller |
| `Service` | `/our-work/{slug}` | Programme/service description, provider, area served | Published `WelfareService` |
| `Event` | `/activities/{slug}` | Welfare activity/camp with start/end dates and event status derived from drive state | Published welfare activity |
| `DonateAction` / campaign schema | `/campaigns/{slug}` | Fundraising campaign action | Published `Campaign` |
| `BreadcrumbList` | Services, Campaigns, Activities and other inner pages via `AddBreadcrumbs` | Navigation hierarchy with absolute item URLs | Route/breadcrumb data |
| `ItemList` / collection structures | Listing/JSON-LD where implemented in controllers | Listing context | Published content |

## Validation approach

- Unit tests parse generated JSON with `JsonDocument` and assert `@type`, `@id`, addresses, positions, URLs and event status.
- Tests confirm null fields (e.g. missing email) are omitted.
- Tests confirm absolute canonical URLs use the configured origin.
- Not validated: live Rich Results Test / Schema Markup Validator against a deployed domain (requires production URL and owner action; see `18_EXTERNAL_ACTION_CHECKLIST.md`).

## Constraints and cautions

- Registration/certification values (12A, 80G, CSR-1) shown in CMS must be verified before publishing; demo content marks certifications `IsVerified=false`. Do not add registration numbers, ratings, review counts or awards unless verified.
- No `AggregateRating`, `Review`, `Offer` or pricing schema is generated without genuine public data.
- Event dates/status come from real activity records; missing dates are omitted rather than guessed.
- Phone number consistency between the brief and the public header is an open data issue; structured data uses the CMS organization profile, so fixing CMS data once updates JSON-LD.
