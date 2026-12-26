using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Portfolio.Application.Abstractions;
using Portfolio.Domain.Entities;
using Portfolio.Models;

namespace Portfolio.Controllers;

/// <summary>The contact form: one email to the owner, nothing stored. Not found until sending is set up.</summary>
public class ContactController(IPublicContentFacade content, IEmailSender email, IConfiguration config) : Controller
{
    public const string RateLimitPolicy = "contact";

    /// <summary>Where messages go: the Email:To setting, or the address on the profile.</summary>
    public static string Recipient(IConfiguration config, Bio bio)
        => (string.IsNullOrWhiteSpace(config["Email:To"]) ? bio.Email : config["Email:To"])?.Trim() ?? "";

    [HttpGet("/contact")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Index(bool sent, CancellationToken ct)
    {
        var bio = await content.GetBioAsync(ct);
        return Enabled(bio) ? Page(bio, new ContactForm(), sent) : NotFound();
    }

    /// <summary>No antiforgery token: it needs a cookie, and the site sets none for visitors. There is no session to
    /// abuse here; a form on another site is refused by the browser's own origin headers.</summary>
    [HttpPost("/contact")]
    [IgnoreAntiforgeryToken]
    [EnableRateLimiting(RateLimitPolicy)]
    [RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> Send(ContactForm form, CancellationToken ct)
    {
        var bio = await content.GetBioAsync(ct);
        if (!Enabled(bio)) return NotFound();
        if (Request.Headers["Sec-Fetch-Site"].FirstOrDefault() is "cross-site") return StatusCode(StatusCodes.Status403Forbidden);

        // A bot gets the same answer as a person, so it learns nothing.
        if (!string.IsNullOrWhiteSpace(form.Website)) return RedirectToAction(nameof(Index), new { sent = true });
        if (!ModelState.IsValid) return Page(bio, form);

        var name = OneLine(form.Name);
        var message = new OwnerEmail(Recipient(config, bio), form.Email.Trim(), $"Message from {name}",
            $"{form.Message.Trim()}\n\n--\n{name} <{form.Email.Trim()}>\nSent from the contact form. Reply to this email to answer.");
        return await email.SendAsync(message, ct)
            ? RedirectToAction(nameof(Index), new { sent = true })
            : Page(bio, form, failed: true);
    }

    private bool Enabled(Bio bio) => email.IsConfigured && Recipient(config, bio).Length > 0;

    private static string OneLine(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private ViewResult Page(Bio bio, ContactForm form, bool sent = false, bool failed = false) => View("Index", new ContactViewModel
    {
        Bio = bio, Form = form, Sent = sent, Failed = failed,
        Meta = new PageMeta($"Contact — {bio.FullName}", $"Send {bio.FullName} a message about a role, a contract or a project.", "/contact"),
    });
}
