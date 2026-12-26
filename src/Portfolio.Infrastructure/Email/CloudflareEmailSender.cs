using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Portfolio.Application.Abstractions;

namespace Portfolio.Infrastructure.Email;

/// <param name="AccountId">Cloudflare account that has the domain.</param>
/// <param name="ApiToken">API token with only the "Email Sending Write" permission.</param>
/// <param name="From">Sender address on the domain set up for Email Sending, e.g. "contact@shoaibriaz.com".</param>
public sealed record EmailOptions(string? AccountId, string? ApiToken, string? From)
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(AccountId) && !string.IsNullOrWhiteSpace(ApiToken) && !string.IsNullOrWhiteSpace(From);
}

/// <summary>Sends through Cloudflare Email Service's HTTPS API. On the free plan it delivers only to addresses verified
/// in the Cloudflare account, which is all the contact form needs: it writes to the owner.</summary>
public sealed class CloudflareEmailSender(HttpClient http, EmailOptions options, ILogger<CloudflareEmailSender> logger) : IEmailSender
{
    public bool IsConfigured => options.IsConfigured;

    public async Task<bool> SendAsync(OwnerEmail email, CancellationToken ct = default)
    {
        if (!IsConfigured) return false;
        var from = options.From!.Trim();
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://api.cloudflare.com/client/v4/accounts/{Uri.EscapeDataString(options.AccountId!.Trim())}/email/sending/send")
        {
            Content = JsonContent.Create(new Dictionary<string, object>
            {
                ["from"] = new { address = from, name = from[(from.IndexOf('@') + 1)..] },
                ["to"] = email.To, ["reply_to"] = email.ReplyTo, ["subject"] = email.Subject, ["text"] = email.Text,
            }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiToken!.Trim());
        try
        {
            using var response = await http.SendAsync(request, ct);
            using var answer = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            if (response.IsSuccessStatusCode && Accepted(answer.RootElement)) return true;
            // Codes only: the messages can repeat an address.
            logger.LogError("Cloudflare did not accept the contact email: HTTP {Status}, codes {Codes}.", (int)response.StatusCode, Codes(answer.RootElement));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogError(ex, "The contact email could not be sent through Cloudflare.");
        }
        return false;
    }

    /// <summary>"success" also covers a message whose only recipient bounced or is blocked, so those lists count too.</summary>
    private static bool Accepted(JsonElement root)
        => root.ValueKind == JsonValueKind.Object
           && root.TryGetProperty("success", out var ok) && ok.ValueKind == JsonValueKind.True
           && !(root.TryGetProperty("result", out var result) && result.ValueKind == JsonValueKind.Object
                && (HasItems(result, "permanent_bounces") || HasItems(result, "suppressed_recipients")));

    private static bool HasItems(JsonElement e, string name)
        => e.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array && list.GetArrayLength() > 0;

    private static string Codes(JsonElement root)
        => root.ValueKind == JsonValueKind.Object && root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array
            ? string.Join(", ", errors.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object && e.TryGetProperty("code", out _)).Select(e => e.GetProperty("code").ToString()))
            : "";
}
