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
    private readonly string _webhookId = config["Botpress:WebhookId"] ?? "";
    private readonly string? _encryptionKey = config["Botpress:EncryptionKey"];

    public async Task<string> StartAsync(string ownerSubject, string suspectName, CancellationToken ct)
    {
        var key = await UserKeyAsync(ownerSubject, ct);
        using var response = await SendAsync(HttpMethod.Post, "conversations", key, new { }, ct);
        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        return Require(ReadString(doc.RootElement, "conversation", "id") ?? ReadString(doc.RootElement, "id"), "conversation id");
    }

    public async Task<IReadOnlyList<string>> SendAsync(string conversationId, string ownerSubject, string text, IReadOnlyList<string> evidenceNames, CancellationToken ct)
    {
        var key = await UserKeyAsync(ownerSubject, ct);
        var spoken = evidenceNames.Count == 0 ? text : $"{text}\n\nDiscovered evidence: {string.Join(", ", evidenceNames)}";
        using var sent = await SendAsync(HttpMethod.Post, "messages", key, new
        {
            conversationId,
            payload = new { type = "text", text = spoken }
        }, ct);
        using var sentDoc = await JsonDocument.ParseAsync(await sent.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var sentId = ReadString(sentDoc.RootElement, "message", "id");

        using var listed = await SendAsync(HttpMethod.Get, $"conversations/{conversationId}/messages", key, null, ct);
        using var listedDoc = await JsonDocument.ParseAsync(await listed.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        if (!listedDoc.RootElement.TryGetProperty("messages", out var messages)) return [];
        var replies = new List<string>();
        foreach (var message in messages.EnumerateArray())
        {
            if (ReadString(message, "id") == sentId) continue;
            if (ReadString(message, "userId") == ownerSubject) continue;
            if (message.TryGetProperty("payload", out var payload)
                && payload.TryGetProperty("type", out var type) && type.GetString() == "text"
                && payload.TryGetProperty("text", out var body) && !string.IsNullOrWhiteSpace(body.GetString()))
                replies.Add(body.GetString()!);
        }
        return replies;
    }

    private async Task<string> UserKeyAsync(string ownerSubject, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(_encryptionKey))
        {
            var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_encryptionKey)), SecurityAlgorithms.HmacSha256);
            return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
                claims: [new Claim("id", ownerSubject)], signingCredentials: credentials));
        }

        using var response = await SendAsync(HttpMethod.Post, "users", null, new { name = ownerSubject }, ct);
        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        return Require(ReadString(doc.RootElement, "user", "key") ?? ReadString(doc.RootElement, "key"), "user key");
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
