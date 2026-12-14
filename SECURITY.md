# Security policy

## Supported versions

This repository ships one application, `VedhanthFoundation`, targeting **.NET 8** (`net8.0`) and ASP.NET Core 8.

> **Known risk — .NET 8 is out of support.** Microsoft supports .NET 8 as an LTS release for three years from November 2023, which ended on **10 November 2026**. From that date the runtime, ASP.NET Core and the shared framework receive no further security fixes through Microsoft Update or NuGet servicing. The project therefore depends on the hosting platform's patching and on the compensating controls below until it is moved to a supported release.
>
> The upgrade is deliberately **not** performed as part of the SEO, security, accessibility and performance phase: it changes the target framework, the base image and the hosting runtime, and it must be validated end to end. Track it as its own change set, against **.NET 10 (LTS)**, including:
>
> - `TargetFramework` in `VedhanthFoundation/VedhanthFoundation.csproj` and the CI image;
> - EF Core and Identity package versions pinned in the same file;
> - a production dry run of migrations, sign-in, payments and the public site;
> - an updated base image for the container or App Service runtime.

Until then, treat the framework as frozen: no new dependencies that require a newer runtime, and no reliance on unpatched framework behaviour for security boundaries.

## Reporting a vulnerability

Do not open a public issue for a suspected vulnerability. Write to the foundation office using the contact details on `/contact`, or email the address configured in `Admin:SecurityContact`, with:

- the page or endpoint involved;
- the steps to reproduce, and whether any data was exposed;
- the date and time (UTC) of the test.

Please allow five working days for an initial reply. Do not test against production data, and do not access records that are not yours; the help-request and volunteer modules contain personal data.

## Implemented controls

- **Transport**: HTTPS redirection and HSTS (`includeSubDomains`, `preload`, one year) outside Development.
- **Headers**: Content-Security-Policy (`script-src 'self'`, `object-src 'none'`, `frame-ancestors 'self'`, `form-action 'self'`), `X-Content-Type-Options: nosniff`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy: strict-origin-when-cross-origin`, a restrictive `Permissions-Policy`, and `Cross-Origin-Opener-Policy: same-origin`.
- **Cookies**: the admin authentication cookie is `HttpOnly`, `SameSite=Lax` and `Secure` when running in Production.
- **Request forgery**: every public form and admin mutation validates an antiforgery token.
- **Abuse**: public submissions are rate limited per connection (`SubmissionRateLimiter`); add an edge rate limit for `/request-help`, `/volunteer` and `/donate` at the host.
- **Errors**: production exception handling renders a generic status page; stack traces and connection strings are never shown. Development keeps the developer exception page.
- **Indexing**: admin, tracking, confirmation and status pages send `X-Robots-Tag: noindex, nofollow` and are disallowed in `robots.txt`.
- **Data**: beneficiary, volunteer and donor records are read only through the service layer; the database connection string comes from configuration, never from source.

## Deployment checklist

1. Serve the application behind TLS 1.2+ and keep `AllowedHosts` restricted to the real domain.
2. Set `ConnectionStrings:DefaultConnection` and the admin bootstrap credentials through the host's secret store — never in `appsettings.json`.
3. Apply EF Core migrations as a deployment step, not at request time.
4. Put the database and backups in encrypted storage, and restrict network access to the application host.
5. Review the CSP when adding a third-party script; prefer vendoring assets locally, as the current Bootstrap, GSAP and Chart.js copies are.
