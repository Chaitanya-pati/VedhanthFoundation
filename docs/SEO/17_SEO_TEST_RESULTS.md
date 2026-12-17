# Test Results

## Baseline (before this task's changes)

- `dotnet test tests/VedhanthFoundation.Tests/VedhanthFoundation.Tests.csproj --configuration Release`
- Result: **Passed — 15 failed: 0, passed: 15, skipped: 0** (R2 storage tests).

## Final SEO test coverage added

File: `tests/VedhanthFoundation.Tests/SeoServiceTests.cs`

- Canonical origin configuration, query/fragment stripping and trailing-slash normalization.
- Protocol-relative and external canonical input reduced to same-site path.
- Loopback/localhost request host rejected when `Seo:SiteUrl` is missing.
- Absolute URL handling for relative, absolute and linked paths.
- Organization JSON-LD validity and omission of null fields.
- Breadcrumb JSON-LD positions and absolute item URLs.
- Event JSON-LD status mapping and URLs.
- Static page list uniqueness, public route presence, exclusion of private routes.
- Noindex path policy for admin, tracking, confirmation, status, health and public routes.
- Environment indexing defaults (production only) and explicit configuration override.
- WebSite JSON-LD language and publisher reference.

## Final run

Command:

```
dotnet test tests/VedhanthFoundation.Tests/VedhanthFoundation.Tests.csproj --configuration Release
```

Result (re-run after last code edit): **Passed — failed: 0, passed: 35, skipped: 0, total: 35**.

Build: `dotnet build --configuration Release` — **0 warnings, 0 errors**.

## Not verified

- Full integration/end-to-end browser rendering against SQL Server data (test project uses unit tests only; demo content requires running the web app).
- Live sitemap/robots crawling on a deployed domain.
- Google Rich Results Test / Schema Markup Validator on production.
- Lighthouse/Core Web Vitals (see `15_PERFORMANCE_REPORT.md`).
- Visual screenshot regression against a pre-change running build.
