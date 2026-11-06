using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using InterviewService.Api.Auth;
using Microsoft.IdentityModel.Tokens;

namespace InterviewService.Api.Botpress;

/// <summary>Botpress Cloud Chat API. The webhook id and encryption key stay in configuration.</summary>
public class HttpBotpressClient(HttpClient http, IConfiguration config) : IBotpressClient
{
    private const int ReplyAttempts = 20;
    private static readonly TimeSpan ReplyDelay = TimeSpan.FromMilliseconds(400);

    private readonly string _webhookId = config["Botpress:WebhookId"] ?? "";
    private readonly string _encryptionKey = config["Botpress:EncryptionKey"] ?? "";

    public async Task<string> StartAsync(string ownerSubject, string suspectName, CancellationToken ct)
    {
        var key = UserKey(ownerSubject);
        using var response = await SendAsync(HttpMethod.Post, "conversations", key, new { }, ct);
        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        return Require(ReadString(doc.RootElement, "conversation", "id") ?? ReadString(doc.RootElement, "id"), "conversation id");
    }

    public async Task<IReadOnlyList<string>> SendAsync(string conversationId, string ownerSubject, string text, IReadOnlyList<string> evidenceNames, CancellationToken ct)
    {
        var key = UserKey(ownerSubject);
        var existing = await MessageIdsAsync(conversationId, key, ct);
        var spoken = evidenceNames.Count == 0 ? text : $"{text}\n\nDiscovered evidence: {string.Join(", ", evidenceNames)}";
        using var sent = await SendAsync(HttpMethod.Post, "messages", key, new
        {
            conversationId,
            payload = new { type = "text", text = spoken }
        }, ct);
        using var sentDoc = await JsonDocument.ParseAsync(await sent.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var sentId = ReadString(sentDoc.RootElement, "message", "id");

        for (var attempt = 0; attempt < ReplyAttempts; attempt++)
        {
            if (attempt > 0) await Task.Delay(ReplyDelay, ct);
            var replies = await NewRepliesAsync(conversationId, key, existing, sentId, ownerSubject, ct);
            if (replies.Count > 0) return replies;
        }
        return [];
    }

    private string UserKey(string ownerSubject)
    {
        if (_encryptionKey.Length < 16)
            throw new BotpressException("Botpress encryption key must be at least 16 characters.");
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_encryptionKey)), SecurityAlgorithms.HmacSha256);
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            claims: [new Claim("id", ownerSubject)], signingCredentials: credentials));
    }

    private async Task<HashSet<string>> MessageIdsAsync(string conversationId, string userKey, CancellationToken ct)
    {
        using var listed = await SendAsync(HttpMethod.Get, $"conversations/{conversationId}/messages", userKey, null, ct);
        using var doc = await JsonDocument.ParseAsync(await listed.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var ids = new HashSet<string>();
        if (!doc.RootElement.TryGetProperty("messages", out var messages)) return ids;
        foreach (var message in messages.EnumerateArray())
        {
            var id = ReadString(message, "id");
            if (id is not null) ids.Add(id);
        }
        return ids;
    }

    private async Task<IReadOnlyList<string>> NewRepliesAsync(string conversationId, string userKey, IReadOnlySet<string> existingIds, string? sentId, string ownerSubject, CancellationToken ct)
    {
        using var listed = await SendAsync(HttpMethod.Get, $"conversations/{conversationId}/messages", userKey, null, ct);
        using var doc = await JsonDocument.ParseAsync(await listed.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        if (!doc.RootElement.TryGetProperty("messages", out var messages)) return [];
        var replies = new List<(string Text, string? CreatedAt)>();
        foreach (var message in messages.EnumerateArray())
        {
            var id = ReadString(message, "id");
            if (id is null || id == sentId || existingIds.Contains(id)) continue;
            if (ReadString(message, "userId") == ownerSubject) continue;
            if (message.TryGetProperty("payload", out var payload)
                && payload.TryGetProperty("type", out var type) && type.GetString() == "text"
                && payload.TryGetProperty("text", out var body) && !string.IsNullOrWhiteSpace(body.GetString()))
                replies.Add((body.GetString()!, ReadString(message, "createdAt")));
        }
        return replies
            .OrderBy(r => r.CreatedAt, StringComparer.Ordinal)
            .Select(r => r.Text)
            .ToList();
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? userKey, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, $"https://chat.botpress.cloud/{_webhookId}/{path}");
        if (userKey is not null) request.Headers.TryAddWithoutValidation("x-user-key", userKey);
        if (body is not null) request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new BotpressException(ex.Message);
        }
        if (!response.IsSuccessStatusCode)
        {
            response.Dispose();
            throw new BotpressException("Botpress rejected the interview request.");
        }
        return response;
    }

    private static string? ReadString(JsonElement element, params string[] path)
    {
        foreach (var name in path)
        {
            if (!element.TryGetProperty(name, out element)) return null;
        }
        return element.ValueKind == JsonValueKind.String ? element.GetString() : null;
    }

    private static string Require(string? value, string field) =>
        string.IsNullOrWhiteSpace(value) ? throw new BotpressException($"Botpress did not return a {field}.") : value;
}
