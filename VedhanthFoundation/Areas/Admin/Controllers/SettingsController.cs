using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VedhanthFoundation.Areas.Admin.Models;
using VedhanthFoundation.Models.Entities;
using VedhanthFoundation.Services;
using VedhanthFoundation.Services.Contracts;
using VedhanthFoundation.Services.Email;
using VedhanthFoundation.Models.Enums;

namespace VedhanthFoundation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = AdminPermissions.UsersAdminister)]
public class SettingsController : Controller
{
    private readonly IEmailSettingsService _emailSettings;
    private readonly IEmailSender _emailSender;
    private readonly IAuditService _audit;

    public SettingsController(IEmailSettingsService emailSettings, IEmailSender emailSender, IAuditService audit)
    {
        _emailSettings = emailSettings;
        _emailSender = emailSender;
        _audit = audit;
    }

    [HttpGet("/admin/settings")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["Title"] = "App settings";
        var settings = await _emailSettings.GetAsync(ct);
        return View(new SettingsViewModel { Email = settings });
    }

    [HttpPost("/admin/settings/email")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveEmail(SettingsViewModel model, CancellationToken ct)
    {
        ViewData["Title"] = "App settings";

        if (!ModelState.IsValid)
        {
            // Re-render with the stored password state intact; the posted model never carries it.
            model.Email.SmtpPassword = (await _emailSettings.GetAsync(ct)).SmtpPassword;
            return View("Index", model);
        }

        await _emailSettings.SaveAsync(model.Email, model.NewPassword, ct);
        await _audit.LogAsync(AuditAction.Update, "SiteSetting", null,
            "Outgoing email (SMTP) settings updated", ct: default);
        TempData["AdminSuccess"] = "Email settings saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/admin/settings/email/test")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendTest([FromForm] string? testRecipient, CancellationToken ct)
    {
        var settings = await _emailSettings.GetAsync(ct);
        var recipient = string.IsNullOrWhiteSpace(testRecipient) ? settings.EffectiveInquiryRecipient : testRecipient.Trim();

        if (!settings.IsConfigured || !VedhanthFoundation.Services.InquiryService.IsValidEmailStatic(recipient))
        {
            TempData["AdminError"] = "Add the SMTP host, account, password and from address first, then send a test email.";
            return RedirectToAction(nameof(Index));
        }

        var sent = await _emailSender.SendAsync(new EmailMessage
        {
            To = recipient,
            Subject = "Test email from Vedhanth Janseva Foundation",
            HtmlBody = "<p>This is a test email sent from the App Settings page. If you can read this, outgoing email is working.</p>"
        }, ct);

        TempData[sent ? "AdminSuccess" : "AdminError"] = sent
            ? $"Test email sent to {recipient}. Check the inbox and spam folder."
            : "The test email could not be sent. Check the host, port, account, password and SSL settings.";
        return RedirectToAction(nameof(Index));
    }
}
