using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VedhanthFoundation.Areas.Admin.Models;
using VedhanthFoundation.Models.Entities;

namespace VedhanthFoundation.Areas.Admin.Controllers;

[Area("Admin")]
[AllowAnonymous]
public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly ILogger<AccountController> _logger;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;

    public AccountController(
        SignInManager<ApplicationUser> signIn,
        ILogger<AccountController> logger,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        _signIn = signIn;
        _logger = logger;
        _configuration = configuration;
        _environment = environment;
    }

    [HttpGet("/admin/account/login")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Dashboard");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("/admin/account/login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            var result = await _signIn.PasswordSignInAsync(model.Email.Trim(), model.Password, model.RememberMe, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                var target = Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl! : "/admin";
                return LocalRedirect(target);
            }

            if (result.IsLockedOut)
                ModelState.AddModelError(string.Empty, "This account is temporarily locked after repeated failed sign-ins.");
            else
                ModelState.AddModelError(string.Empty, "Those details did not match an active account.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Admin sign-in failed.");
            var connectionConfigured = !string.IsNullOrWhiteSpace(_configuration.GetConnectionString("DefaultConnection"));

            if (!connectionConfigured)
            {
                ModelState.AddModelError(string.Empty,
                    "Sign-in is unavailable because no database connection is configured. Set ConnectionStrings:DefaultConnection in appsettings.json (or appsettings.Development.json) and restart the app.");
            }
            else if (_environment.IsDevelopment())
            {
                ModelState.AddModelError(string.Empty,
                    $"Sign-in is unavailable right now. Database error: {ex.GetBaseException().Message}");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Sign-in is unavailable right now. Check the database connection and try again.");
            }
        }

        return View(model);
    }

    [HttpPost("/admin/account/logout")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return Redirect("/admin/account/login");
    }

    [HttpGet("/admin/account/access-denied")]
    public IActionResult AccessDenied() => View();
}
