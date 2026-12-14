using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VedhanthFoundation.Data;
using VedhanthFoundation.Models.Entities;

namespace VedhanthFoundation.Services;

/// <summary>
/// Creates the six administrative roles and provisions the first administrator from
/// configuration or environment variables. No credentials are ever written to SQL scripts.
/// </summary>
public class AdminSeeder
{
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdminSeeder> _logger;

    public AdminSeeder(
        RoleManager<IdentityRole<Guid>> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger<AdminSeeder> logger)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task RunAsync(CancellationToken ct = default)
    {
        foreach (var role in AdminRoles.All)
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                await _roleManager.CreateAsync(new IdentityRole<Guid> { Name = role });
                _logger.LogInformation("Administrative role created: {Role}", role);
            }
        }

        var email = _configuration["Admin:BootstrapEmail"] ?? Environment.GetEnvironmentVariable("ADMIN_BOOTSTRAP_EMAIL");
        var password = _configuration["Admin:BootstrapPassword"] ?? Environment.GetEnvironmentVariable("ADMIN_BOOTSTRAP_PASSWORD");

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            _logger.LogInformation("No bootstrap administrator configured (Admin:BootstrapEmail / Admin:BootstrapPassword).");
            return;
        }

        var existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null) return;

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = _configuration["Admin:BootstrapName"] ?? "Administrator",
            IsActive = true
        };

        var result = await _userManager.CreateAsync(admin, password);
        if (!result.Succeeded)
        {
            _logger.LogWarning("Bootstrap administrator could not be created: {Errors}",
                string.Join("; ", result.Errors.Select(e => e.Description)));
            return;
        }

        await _userManager.AddToRoleAsync(admin, AdminRoles.SuperAdmin);
        _logger.LogInformation("Bootstrap administrator provisioned for {Email}", email);
    }
}
