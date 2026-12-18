using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Serilog;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Services;
using VedhanthFoundation.Services.Content;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.Services.Reporting;
using VedhanthFoundation.Services.Seo;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        // No server configured: register the provider so the app still starts and
        // pages degrade gracefully instead of failing to boot.
        options.UseSqlServer("Server=localhost;Database=VedhanthFoundation;Trusted_Connection=False;TrustServerCertificate=True;Connect Timeout=3");
    }
    else
    {
        options.UseSqlServer(connectionString, sql =>
        {
            sql.EnableRetryOnFailure(3, TimeSpan.FromSeconds(5), null);
            sql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
        });
    }
});

builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
    {
        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/admin/account/login";
    options.LogoutPath = "/admin/account/logout";
    options.AccessDeniedPath = "/admin/account/access-denied";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(45);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.Name = "vjf.admin";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsProduction()
        ? CookieSecurePolicy.Always
        : CookieSecurePolicy.SameAsRequest;
});

builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, AdminClaimsPrincipalFactory>();
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(5));

builder.Services.AddAuthorization(options =>
{
    foreach (var permission in AllPermissions())
    {
        options.AddPolicy(permission, policy => policy
            .RequireAuthenticatedUser()
            .RequireClaim("permission", permission));
    }

    options.AddPolicy("AdminArea", policy => policy.RequireAuthenticatedUser());
});

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHealthChecks();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[]
    {
        "application/json",
        "application/ld+json",
        "application/xml",
        "text/xml",
        "image/svg+xml",
        "application/xhtml+xml"
    });
});
builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
builder.Services.Configure<SiteSeoOptions>(builder.Configuration.GetSection(SiteSeoOptions.SectionName));
builder.Services.Configure<AnalyticsOptions>(builder.Configuration.GetSection(AnalyticsOptions.SectionName));
builder.Services.AddScoped<ISiteSeoService, SiteSeoService>();
builder.Services.AddHsts(options =>
{
    options.Preload = true;
    options.IncludeSubDomains = true;
    options.MaxAge = TimeSpan.FromDays(365);
});
builder.Services.AddOutputCache(options =>
{
    options.AddPolicy("PublicContent", policy => policy
        .Expire(TimeSpan.FromSeconds(45))
        .SetVaryByQuery("page", "category", "period", "from", "to")
        .Tag("public-content"));
});

builder.Services.AddScoped<DemoContentSource>();
builder.Services.AddScoped<IContentService, ContentService>();
builder.Services.AddScoped<ICampaignService, CampaignService>();
builder.Services.AddScoped<IActivityService, ActivityService>();
builder.Services.AddScoped<IHelpRequestService, HelpRequestService>();
builder.Services.AddScoped<IVolunteerService, VolunteerService>();
builder.Services.AddScoped<IVolunteerAdminService, VolunteerAdminService>();
builder.Services.AddScoped<IDriveAdminService, DriveAdminService>();
builder.Services.AddScoped<ICampaignAdminService, CampaignAdminService>();
builder.Services.AddScoped<ICmsAdminService, CmsAdminService>();
builder.Services.AddScoped<VedhanthFoundation.Services.Email.IEmailSettingsService, VedhanthFoundation.Services.Email.EmailSettingsService>();
builder.Services.AddScoped<VedhanthFoundation.Services.Email.IEmailSender, VedhanthFoundation.Services.Email.SmtpEmailSender>();
builder.Services.AddScoped<VedhanthFoundation.Services.IInquiryService, VedhanthFoundation.Services.InquiryService>();
var r2Section = builder.Configuration.GetSection(R2Options.SectionName);
builder.Services.Configure<R2Options>(r2Section);
var r2Startup = r2Section.Get<R2Options>() ?? new R2Options();
// Only a public host (r2.dev or a custom domain) can be linked directly from an <img>.
// The S3 API host (*.r2.cloudflarestorage.com) requires signed requests, so those images
// are served same-origin through /media/<key> (MediaController -> signed R2 GET).
var r2DirectBaseUrl = r2Startup.HasPublicHost ? r2Startup.ResolvePublicBaseUrl() : null;
VedhanthFoundation.Helpers.ContentImages.Configure(r2DirectBaseUrl, r2Startup.NormalizedFolder, r2Startup.IsConfigured);
builder.Services.AddSingleton<IR2StorageService, R2StorageService>();
builder.Services.AddScoped<IMediaUploadService, MediaUploadService>();
builder.Services.AddScoped<IDonationService, DonationService>();
builder.Services.AddScoped<IDonationAdminService, DonationAdminService>();
builder.Services.AddScoped<IExpenseAdminService, ExpenseAdminService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IAuditLogReader, AuditLogReader>();
builder.Services.AddScoped<IAdminReportService, AdminReportService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddSingleton<IReferenceNumberService, ReferenceNumberService>();
builder.Services.AddSingleton<ITrackingTokenService, TrackingTokenService>();
builder.Services.AddSingleton<ISlugService, SlugService>();
builder.Services.AddSingleton<SubmissionRateLimiter>();
builder.Services.AddScoped<AdminSeeder>();

// Media object keys resolve to the R2 public base URL, so the browser must be allowed
// to load images from that origin (plus the endpoint origin as a fallback).
var r2ImageOrigins = new List<string>();
foreach (var url in new[] { r2Startup.ResolvePublicBaseUrl(), r2Startup.PublicBaseUrl, r2Startup.Endpoint })
{
    if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) continue;
    var origin = $"{uri.Scheme}://{uri.Authority}";
    if (!r2ImageOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase)) r2ImageOrigins.Add(origin);
}
var r2ImgSrc = r2ImageOrigins.Count > 0 ? " " + string.Join(" ", r2ImageOrigins) : string.Empty;

var app = builder.Build();

if (string.IsNullOrWhiteSpace(connectionString))
{
    app.Logger.LogWarning("ConnectionStrings:DefaultConnection is not set. Database-backed pages and admin sign-in will be unavailable until it is configured.");
}

const string CspPolicyTemplate =
    "default-src 'self'; " +
    "base-uri 'self'; object-src 'none'; frame-ancestors 'self'; form-action 'self'; " +
    "img-src 'self' data:{R2}{AnalyticsImg}; font-src 'self'; style-src 'self' 'unsafe-inline'; " +
    "script-src 'self'{AnalyticsScript}; connect-src 'self'{AnalyticsConnect}; frame-src https://www.google.com https://maps.google.com; media-src 'self'; manifest-src 'self'";

var analyticsOptions = builder.Configuration.GetSection(AnalyticsOptions.SectionName).Get<AnalyticsOptions>() ?? new AnalyticsOptions();
var hasGa4 = analyticsOptions.Enabled && !string.IsNullOrWhiteSpace(analyticsOptions.Ga4MeasurementId);
var hasGtm = analyticsOptions.Enabled && !string.IsNullOrWhiteSpace(analyticsOptions.GtmContainerId);
var analyticsScript = hasGa4 || hasGtm ? " https://www.googletagmanager.com" : string.Empty;
var analyticsConnect = hasGa4 || hasGtm ? " https://www.google-analytics.com https://*.analytics.google.com https://*.google-analytics.com https://www.googletagmanager.com" : string.Empty;
var analyticsImg = hasGa4 || hasGtm ? " https://www.google-analytics.com https://*.google-analytics.com https://www.googletagmanager.com" : string.Empty;

var CspPolicy = CspPolicyTemplate
    .Replace("{R2}", r2ImgSrc)
    .Replace("{AnalyticsScript}", analyticsScript)
    .Replace("{AnalyticsConnect}", analyticsConnect)
    .Replace("{AnalyticsImg}", analyticsImg);
var allowIndexing = SeoIndexPolicy.AllowIndexing(app.Environment.EnvironmentName, app.Configuration);

app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/home/status?code=500");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "SAMEORIGIN";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=(), payment=(), usb=()";
    headers["Cross-Origin-Opener-Policy"] = "same-origin";
    headers["X-Permitted-Cross-Domain-Policies"] = "none";
    var cspNonce = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
    context.Items["CspNonce"] = cspNonce;
    headers["Content-Security-Policy"] = CspPolicy.Replace("script-src 'self';", $"script-src 'self' 'nonce-{cspNonce}';");

    var path = context.Request.Path.Value ?? string.Empty;
    if (!allowIndexing || SeoIndexPolicy.IsNoIndexPath(path))
    {
        headers["X-Robots-Tag"] = "noindex, nofollow, noarchive";
    }

    if (path.StartsWith("/admin", StringComparison.OrdinalIgnoreCase))
    {
        headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
        headers["Pragma"] = "no-cache";
    }

    await next();
});

app.UseStatusCodePagesWithReExecute("/home/status", "?code={0}");
app.UseResponseCompression();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        var headers = ctx.Context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        var path = ctx.Context.Request.Path.Value ?? string.Empty;
        if (path.StartsWith("/lib/", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/fonts/", StringComparison.OrdinalIgnoreCase))
        {
            headers.CacheControl = "public, max-age=31536000, immutable";
        }
        else if (path.StartsWith("/css/", StringComparison.OrdinalIgnoreCase) ||
                 path.StartsWith("/js/", StringComparison.OrdinalIgnoreCase))
        {
            headers.CacheControl = "public, max-age=604800";
        }
        else if (path.StartsWith("/images/", StringComparison.OrdinalIgnoreCase))
        {
            headers.CacheControl = "public, max-age=2592000";
        }
    }
});
app.UseRouting();
app.UseOutputCache();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllerRoute("area", "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

// Roles and the first administrator are provisioned without hardcoding credentials.
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<AdminSeeder>();
    try
    {
        await seeder.RunAsync();
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Administrator provisioning skipped: the database is not reachable yet.");
    }
}

await app.RunAsync();

static IEnumerable<string> AllPermissions()
{
    var type = typeof(AdminPermissions);
    foreach (var field in type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
    {
        if (field.FieldType == typeof(string) && field.GetValue(null) is string value)
        {
            yield return value;
        }
    }
}
