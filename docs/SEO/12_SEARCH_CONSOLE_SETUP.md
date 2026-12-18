# Google Search Console Setup Guide

Code support is implemented; account actions must be performed by the owner.

## Steps

1. Deploy the site to the final HTTPS production domain and set `Seo:SiteUrl` to that exact origin (no trailing slash).
2. In Google Search Console (https://search.google.com/search-console), add a **Domain property** for the production domain.
3. Preferred verification: DNS TXT record from the domain registrar.
4. Optional HTML-tag verification: copy the content token into configuration as `Seo:GoogleSiteVerification` and restart/redeploy. The layout emits:
   `<meta name="google-site-verification" content="..." />` only when set.
5. Confirm the property is verified, then submit:
   - `https://<production-domain>/sitemap.xml`
6. Verify `https://<production-domain>/robots.txt` shows production rules (`Allow: /`, private disallows, `Sitemap:` line). Staging/local must show `Disallow: /`.
7. Use URL Inspection to test the homepage, `/donate`, `/volunteer`, `/our-work` and one published campaign/service/activity page.
8. Review Indexing → Pages after 48–72 hours; request indexing only for new/changed canonical URLs.
9. Monitor Core Web Vitals, Mobile Usability and structured-data enhancement reports.
10. Check GSC performance monthly for queries in `03_KEYWORD_MASTER.csv`.

## Environment rule

Production is indexable by default. Non-production environments return `X-Robots-Tag: noindex, nofollow, noarchive`, layout `noindex, nofollow` and `robots.txt Disallow: /`. Do not add `Seo:AllowIndexing=true` on staging unless using a separate production-like domain intentionally.

## Link verification assets

- HTML meta tag: config `Seo:GoogleSiteVerification`
- Sitemap: `/sitemap.xml` (dynamic, published content only)
- Analytics property: see `14_ANALYTICS_CONFIGURATION.md`
