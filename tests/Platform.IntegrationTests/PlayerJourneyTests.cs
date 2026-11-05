using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Platform.IntegrationTests;

[Collection("platform")]
public sealed class PlayerJourneyTests(PlatformFixture platform)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Player_investigates_across_every_service()
    {
        var player = TestAuth.Player;
        var identity = platform.Identity;
        var cases = platform.Cases;
        var investigations = platform.Investigations;
        var evidence = platform.Evidence;
        var interviews = platform.Interviews;
        var progress = platform.Progress;

        var profile = await SendAsync(identity, player, HttpMethod.Put, "/api/users/me", new { displayName = "Ada", email = "ada@example.com" });
        Assert.Equal(HttpStatusCode.Created, profile.StatusCode);

        var missingCase = await SendAsync(investigations, player, HttpMethod.Post, "/api/investigations", new { caseId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.BadRequest, missingCase.StatusCode);

        var createdCase = await ReadAsync(await SendAsync(cases, player, HttpMethod.Post, "/api/cases", new
        {
            title = "The Blackwood Murder",
            description = "A receipt, a watch, and a lie.",
            victim = "Lord Blackwood",
            date = "2024-01-01",
            difficulty = 0,
            solution = "James did it for the inheritance",
        }));
        var caseId = createdCase.GetProperty("id").GetGuid();

        var withSuspect = await ReadAsync(await SendAsync(cases, player, HttpMethod.Post, $"/api/cases/{caseId}/suspects", new
        {
            name = "James",
            occupation = "Valet",
            relationshipToVictim = "Employee",
        }));
        var suspectId = withSuspect.GetProperty("suspects")[0].GetProperty("id").GetGuid();

        await ReadAsync(await SendAsync(cases, player, HttpMethod.Post, $"/api/cases/{caseId}/locations", new
        {
            name = "Restaurant",
            description = "The receipt was found here.",
        }));
        await ReadAsync(await SendAsync(cases, player, HttpMethod.Post, $"/api/cases/{caseId}/publish", null));

        var createdInvestigation = await ReadAsync(await SendAsync(investigations, player, HttpMethod.Post, "/api/investigations", new { caseId }));
        var investigationId = createdInvestigation.GetProperty("investigationId").GetGuid();
        Assert.Equal(player, createdInvestigation.GetProperty("userId").GetString());

        var createdEvidence = await ReadAsync(await SendAsync(evidence, player, HttpMethod.Post, "/api/evidence", new
        {
            caseId,
            name = "Restaurant Receipt",
            description = "Shows James at the restaurant.",
            locationFound = "Restaurant",
            isImportant = true,
        }));
        var evidenceId = createdEvidence.GetProperty("evidenceId").GetGuid();

        await ReadAsync(await SendAsync(evidence, player, HttpMethod.Post, "/api/clues", new
        {
            caseId,
            name = "James was at the restaurant",
            description = "The receipt places him there at 10 PM.",
            requiredEvidenceId = evidenceId,
        }));
        await ReadAsync(await SendAsync(evidence, player, HttpMethod.Post, "/api/discoveries", new { investigationId, evidenceId }));

        var loaded = await ReadAsync(await SendAsync(investigations, player, HttpMethod.Get, $"/api/investigations/{investigationId}", null));
        var discovered = loaded.GetProperty("discoveredEvidence");
        Assert.Equal(1, discovered.GetArrayLength());
        Assert.Equal(evidenceId, discovered[0].GetProperty("evidenceId").GetGuid());

        var session = await ReadAsync(await SendAsync(interviews, player, HttpMethod.Post, "/api/interviews", new
        {
            investigationId,
            suspectId,
            suspectName = "James",
        }));
        var interviewId = session.GetProperty("id").GetGuid();

        var talked = await ReadAsync(await SendAsync(interviews, player, HttpMethod.Post, $"/api/interviews/{interviewId}/messages", new
        {
            text = "Where were you at 10 PM?",
        }));
        Assert.Contains(talked.GetProperty("messages").EnumerateArray(), m => m.GetProperty("text").GetString() == "I was at home.");
        await ReadAsync(await SendAsync(interviews, player, HttpMethod.Post, $"/api/interviews/{interviewId}/complete", null));

        await ReadAsync(await SendAsync(progress, player, HttpMethod.Post, "/api/progress", new
        {
            investigationId,
            ownerSubject = player,
            totalEvidence = 1,
            totalSuspects = 1,
            totalClues = 1,
            culprit = "James",
            motive = "Inheritance",
        }));

        var score = await ReadAsync(await SendAsync(progress, player, HttpMethod.Get, $"/api/progress/{investigationId}", null));
        Assert.Equal(1, score.GetProperty("evidenceDiscovered").GetInt32());
        Assert.Equal(1, score.GetProperty("suspectsInterviewed").GetInt32());
        Assert.Equal(1, score.GetProperty("cluesFound").GetInt32());

        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(investigations, TestAuth.OtherPlayer, HttpMethod.Get, $"/api/investigations/{investigationId}", null, TestAuth.PlayerScopes)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(interviews, TestAuth.OtherPlayer, HttpMethod.Get, $"/api/interviews/{interviewId}", null, TestAuth.PlayerScopes)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(progress, TestAuth.OtherPlayer, HttpMethod.Get, $"/api/progress/{investigationId}", null, TestAuth.PlayerScopes)).StatusCode);
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, string subject, HttpMethod method, string url, object? body, string? scope = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", TestAuth.Token(subject, scope));
        if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        return await client.SendAsync(request);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} {response.RequestMessage?.RequestUri}: {body}");
        using var document = JsonDocument.Parse(body);
        return document.RootElement.Clone();
    }
}
