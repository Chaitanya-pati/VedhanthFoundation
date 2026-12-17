# Performance Report

## Measurements

No live production URL or browser baseline was available in this repository task, so real Core Web Vitals (LCP, INP, CLS), TTFB, mobile load timings and server response-time measurements are **not measured** here. Only code-level findings are reported. Do not treat this as a performance score.

To measure after deployment:
- Google PageSpeed Insights (mobile + desktop) for `/`, `/donate`, a service detail page and a campaign detail page.
- Chrome DevTools Lighthouse and WebPageTest on a throttled mobile profile.
- Google Search Console Core Web Vitals report after 28 days.
- Server logs/Application Insights for TTFB and slow requests.

## Existing performance features observed

| Area | Implementation | Status |
|---|---|---|
| Response compression | Brotli/Gzip for HTML/JSON/XML/CSS/JS/SVG | Present in `Program.cs` |
| Output caching | Output caching configured on public controllers | Present |
| Image delivery | `ContentImages.Picture` helper with responsive sources, eager hero flag and lazy loading | Present; verify actual HTML on deployed pages |
| Static asset versioning | `asp-append-version` used for CSS/JS | Present |
| Fonts | Local/self-hosted font assets (no external Google Fonts request observed) | Present; verify computed requests |
| CSS | Single site stylesheet plus page assets | Present |
| External scripts | Base site has no third-party analytics/tag manager scripts until configured | Present (privacy/performance benefit) |
| Analytics script | Optional deferred script; only loaded when configured; consent-gated | Added |
| Database/read path | Cached content services and retry logic exist | Existing; measure TTFB |
| Third-party embeds | Map iframe only on contact page | Existing; consider click-to-load if field data shows impact |

## Risks / opportunities (not yet validated)

- Large hero images or unoptimized CMS media could dominate LCP; verify `srcset`/compression on deployed media.
- Contact page map iframe can affect third-party load; keep it off critical path.
- GA4/GTM adds JavaScript when enabled; load only in production and gate on consent if required.
- Database cold-start or connection retries can affect TTFB; monitor server-side latency.

## Verification status

- Build and unit tests: passed (see `17_SEO_TEST_RESULTS.md`).
- Lighthouse/PageSpeed/CWV: **Not verified** — requires deployed production environment.
