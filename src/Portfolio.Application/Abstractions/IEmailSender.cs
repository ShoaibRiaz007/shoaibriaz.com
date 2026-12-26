namespace Portfolio.Application.Abstractions;

/// <summary>A plain-text message for the site's owner. Replying to it answers <paramref name="ReplyTo"/>.</summary>
public sealed record OwnerEmail(string To, string ReplyTo, string Subject, string Text);

public interface IEmailSender
{
    /// <summary>False until sending is set up; the contact form is hidden until then.</summary>
    bool IsConfigured { get; }

    /// <summary>True once the mail service has accepted the message. Never throws for a delivery problem.</summary>
    Task<bool> SendAsync(OwnerEmail email, CancellationToken ct = default);
}
