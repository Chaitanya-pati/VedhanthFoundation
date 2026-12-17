# External Action Checklist

Items below require the foundation's accounts, credentials or production environment.

## Production configuration

- [ ] Set `Seo:SiteUrl` to the final HTTPS production domain (no trailing slash). Currently empty in `appsettings.json`.
- [ ] Confirm the single official phone number (brief: `097417 62860`; header: `+91-9724805192`) and align website/CMS/citations.
- [ ] Confirm official email, office hours, and registration details (12A, 80G, CSR-1) with numbers only if verified.
- [ ] Verify `https://<domain>/robots.txt`, `/sitemap.xml`, `/donate/thanks` headers and canonical tags.
- [ ] Confirm staging/development deployments show `Disallow: /` and `X-Robots-Tag: noindex`.
- [ ] Optional: set `Seo:GoogleSiteVerification`, `Seo:BingSiteVerification`.
- [ ] Optional: enable `Analytics` with GA4/GTM IDs and consent mode as appropriate.
- [ ] Optional: set `Seo:EnableLlmsTxt=true` if a summary file is desired; set `Seo:IndexNowKey` if using IndexNow.

## Search engines

- [ ] Google Search Console: verify domain, submit sitemap, check URL Inspection, monitor Pages/CWV.
- [ ] Bing Webmaster Tools: add site, submit sitemap, run site scan.
- [ ] Google Business Profile: claim/create listing, verify, add services/photos/donation link.
- [ ] Bing Places: create/import matching listing.

## Citations and authority

- [ ] Verify/claim GuideStar India profile (if eligible).
- [ ] Verify/register NGO Darpan profile (if eligible).
- [ ] Evaluate GiveIndia/CAF India/CSRBox eligibility; do not claim partnership until live.
- [ ] Add official social profiles with matching NAP and website link.
- [ ] Pursue genuine local media/partner links (schools, colleges, hospitals, service clubs).

## Content and measurement

- [ ] Publish real activity reports/photos with consent to grow `/activities` and `/gallery`.
- [ ] Expand factual service page content for priority services.
- [ ] Review GSC keyword queries monthly against `03_KEYWORD_MASTER.csv` (volumes unverified until validated).
- [ ] If genuine Kannada/Marathi pages are approved, translate natively and then add hreflang + localized pages.
- [ ] Run PageSpeed Insights/Lighthouse on production and act on measured bottlenecks.
- [ ] Perform phone/desktop visual regression check before release.
