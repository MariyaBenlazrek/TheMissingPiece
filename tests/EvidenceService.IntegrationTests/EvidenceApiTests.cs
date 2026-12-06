using System.Net;
using System.Text.Json;
using EvidenceService.Api.Contracts;
using TheMissingPiece.Contracts;
using EvidenceService.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EvidenceService.IntegrationTests;

public sealed class EvidenceApiTests : IAsyncLifetime
{
    private readonly EvidenceApiFactory _factory = new();
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        await _factory.EnsureDatabaseAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<HttpResponseMessage> SendJsonAsync(HttpMethod method, string url, object body, string scope)
    {
        var request = new HttpRequestMessage(method, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer", EvidenceApiFactory.CreateTestJwt("user-123", scope));
        return await _client.SendAsync(request);
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((int)status, doc.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task CreateEvidence_DuplicateNameInCase_ReturnsConflictProblem()
    {
        var body = new { CaseId = Guid.NewGuid(), Name = "Dup", Description = "d", LocationFound = "l", IsImportant = false };

        var first = await SendJsonAsync(HttpMethod.Post, "/api/evidence", body, "evidence.write");
        var second = await SendJsonAsync(HttpMethod.Post, "/api/evidence", body, "evidence.write");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        await AssertProblemAsync(second, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task CreateClue_DuplicateNameInCase_ReturnsConflictProblem()
    {
        var body = new { CaseId = Guid.NewGuid(), Name = "DupClue", Description = "d" };

        var first = await SendJsonAsync(HttpMethod.Post, "/api/clues", body, "evidence.write");
        var second = await SendJsonAsync(HttpMethod.Post, "/api/clues", body, "evidence.write");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        await AssertProblemAsync(second, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task GetEvidence_Unknown_ReturnsNotFoundProblem()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/evidence/{Guid.NewGuid()}");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer", EvidenceApiFactory.CreateTestJwt("user-123", "evidence.read"));

        await AssertProblemAsync(await _client.SendAsync(request), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetClue_Unknown_ReturnsNotFoundProblem()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/clues/{Guid.NewGuid()}");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer", EvidenceApiFactory.CreateTestJwt("user-123", "evidence.read"));

        await AssertProblemAsync(await _client.SendAsync(request), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task RecordDiscovery_DuplicateReturnsConflictProblem()
    {
        var created = await SendJsonAsync(HttpMethod.Post, "/api/evidence",
            new { CaseId = Guid.NewGuid(), Name = "E1", Description = "d", LocationFound = "l", IsImportant = false },
            "evidence.write");
        var evidence = JsonSerializer.Deserialize<EvidenceResponse>(
            await created.Content.ReadAsStringAsync(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        var body = new { InvestigationId = Guid.NewGuid(), EvidenceId = evidence!.EvidenceId };

        await SendJsonAsync(HttpMethod.Post, "/api/discoveries", body, "evidence.write");
        var second = await SendJsonAsync(HttpMethod.Post, "/api/discoveries", body, "evidence.write");

        await AssertProblemAsync(second, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task RecordDiscovery_RequiresCompletedInterviews()
    {
        var caseId = Guid.NewGuid();
        var investigationId = Guid.NewGuid();
        var interviews = (MutableCompletedInterviews)_factory.Services.GetRequiredService<ICompletedInterviewCount>();
        var first = await CreateEvidenceAsync(caseId, "First piece");
        var second = await CreateEvidenceAsync(caseId, "Second piece");
        var third = await CreateEvidenceAsync(caseId, "Third piece");

        interviews.Completed = 0;
        var blocked = await SendJsonAsync(HttpMethod.Post, "/api/discoveries",
            new { InvestigationId = investigationId, EvidenceId = first.EvidenceId }, "evidence.write");
        await AssertProblemAsync(blocked, HttpStatusCode.Conflict);

        interviews.Completed = 1;
        var opened = await SendJsonAsync(HttpMethod.Post, "/api/discoveries",
            new { InvestigationId = investigationId, EvidenceId = first.EvidenceId }, "evidence.write");
        var secondOpened = await SendJsonAsync(HttpMethod.Post, "/api/discoveries",
            new { InvestigationId = investigationId, EvidenceId = second.EvidenceId }, "evidence.write");
        Assert.Equal(HttpStatusCode.Created, opened.StatusCode);
        Assert.Equal(HttpStatusCode.Created, secondOpened.StatusCode);

        var overCap = await SendJsonAsync(HttpMethod.Post, "/api/discoveries",
            new { InvestigationId = investigationId, EvidenceId = third.EvidenceId }, "evidence.write");
        await AssertProblemAsync(overCap, HttpStatusCode.Conflict);
    }

    private async Task<EvidenceResponse> CreateEvidenceAsync(Guid caseId, string name)
    {
        var created = await SendJsonAsync(HttpMethod.Post, "/api/evidence",
            new { CaseId = caseId, Name = name, Description = "d", LocationFound = "l", IsImportant = false },
            "evidence.write");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var evidence = JsonSerializer.Deserialize<EvidenceResponse>(
            await created.Content.ReadAsStringAsync(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(evidence);
        return evidence;
    }

    [Fact]
    public async Task RecordDiscovery_UnknownEvidence_ReturnsNotFoundProblem()
    {
        var response = await SendJsonAsync(HttpMethod.Post, "/api/discoveries",
            new { InvestigationId = Guid.NewGuid(), EvidenceId = Guid.NewGuid() }, "evidence.write");

        await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateClue_UnknownRequiredEvidence_ReturnsNotFoundProblem()
    {
        var response = await SendJsonAsync(HttpMethod.Post, "/api/clues",
            new { CaseId = Guid.NewGuid(), Name = "Needs evidence", Description = "d", RequiredEvidenceId = Guid.NewGuid() },
            "evidence.write");

        await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateClue_ExistingRequiredEvidence_ReturnsCreated()
    {
        var created = await SendJsonAsync(HttpMethod.Post, "/api/evidence",
            new { CaseId = Guid.NewGuid(), Name = "Req", Description = "d", LocationFound = "l", IsImportant = true },
            "evidence.write");
        var evidence = JsonSerializer.Deserialize<EvidenceResponse>(
            await created.Content.ReadAsStringAsync(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        var response = await SendJsonAsync(HttpMethod.Post, "/api/clues",
            new { CaseId = Guid.NewGuid(), Name = "Has evidence", Description = "d", RequiredEvidenceId = evidence!.EvidenceId },
            "evidence.write");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Health_IsPublicWithoutBearerToken()
    {
        var response = await _client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedGet_RejectsMissingBearerToken()
    {
        var response = await _client.GetAsync("/api/evidence/00000000-0000-0000-0000-000000000000");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedGet_RejectsMalformedBearerToken()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/evidence/00000000-0000-0000-0000-000000000000");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "invalid.token.here");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public static TheoryData<string> BadTokens => new()
    {
        "garbage",
        EvidenceApiFactory.CreateTestJwt("user-123", "evidence.read", lifetime: TimeSpan.FromSeconds(-30)),
        EvidenceApiFactory.CreateTestJwt("user-123", "evidence.read", issuer: "https://evil.test"),
        EvidenceApiFactory.CreateTestJwt("user-123", "evidence.read", audience: "other-api"),
        EvidenceApiFactory.CreateTestJwt("user-123", "evidence.read", key: EvidenceApiFactory.WrongKey),
    };

    [Theory]
    [MemberData(nameof(BadTokens))]
    public async Task ProtectedGet_RejectsInvalidToken(string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/evidence/00000000-0000-0000-0000-000000000001");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedGet_RejectsUnrelatedScope()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/evidence/00000000-0000-0000-0000-000000000001");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer", EvidenceApiFactory.CreateTestJwt("user-123", "profile"));
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateEvidence_RejectsReadOnlyScope()
    {
        var response = await SendJsonAsync(HttpMethod.Post, "/api/evidence", new
        {
            CaseId = Guid.NewGuid(),
            Name = "Locked",
            Description = "d",
            LocationFound = "l",
            IsImportant = false
        }, "evidence.read");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedGet_RejectsWrongScope()
    {
        var caseId = Guid.NewGuid();
        var jwt = EvidenceApiFactory.CreateTestJwt("user-123", "evidence.write");
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/evidence/00000000-0000-0000-0000-000000000000");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwt);
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateEvidence_AndGet_UsesTokenReadWriteScopes()
    {
        var caseId = Guid.NewGuid();
        var createJwt = EvidenceApiFactory.CreateTestJwt("user-123", "evidence.read evidence.write");

        var createRequest = new CreateEvidenceRequest
        {
            CaseId = caseId,
            Name = "Test Evidence",
            Description = "A test piece of evidence",
            LocationFound = "Crime Scene A",
            IsImportant = true
        };

        var createHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/evidence")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(createRequest),
                System.Text.Encoding.UTF8,
                "application/json")
        };
        createHttpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", createJwt);

        var createResponse = await _client.SendAsync(createHttpRequest);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var responseContent = await createResponse.Content.ReadAsStringAsync();
        var createdEvidence = JsonSerializer.Deserialize<EvidenceResponse>(responseContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(createdEvidence);
        Assert.Equal("Test Evidence", createdEvidence.Name);

        var getJwt = EvidenceApiFactory.CreateTestJwt("user-456", "evidence.read");
        var getRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/evidence/{createdEvidence.EvidenceId}");
        getRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", getJwt);

        var getResponse = await _client.SendAsync(getRequest);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var getContent = await getResponse.Content.ReadAsStringAsync();
        var retrievedEvidence = JsonSerializer.Deserialize<EvidenceResponse>(getContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(retrievedEvidence);
        Assert.Equal(caseId, retrievedEvidence.CaseId);
    }

    [Fact]
    public async Task GetEvidence_ReturnsNotFoundForNonexistent()
    {
        var jwt = EvidenceApiFactory.CreateTestJwt("user-123", "evidence.read");
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/evidence/00000000-0000-0000-0000-000000000000");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwt);
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RecordDiscovery_AndGetDiscoveries_ReturnsInvestigationScoped()
    {
        var caseId = Guid.NewGuid();
        var investigationId = Guid.NewGuid();
        var jwt = EvidenceApiFactory.CreateTestJwt("user-123", "evidence.read evidence.write");

        var createRequest = new CreateEvidenceRequest
        {
            CaseId = caseId,
            Name = "Clue Item",
            Description = "Found at scene",
            LocationFound = "Location A",
            IsImportant = false
        };

        var createHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/evidence")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(createRequest),
                System.Text.Encoding.UTF8,
                "application/json")
        };
        createHttpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwt);

        var createResponse = await _client.SendAsync(createHttpRequest);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createContent = await createResponse.Content.ReadAsStringAsync();
        var evidence = JsonSerializer.Deserialize<EvidenceResponse>(createContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(evidence);

        var discoveryRequest = new RecordEvidenceDiscoveryRequest
        {
            InvestigationId = investigationId,
            EvidenceId = evidence.EvidenceId
        };

        var discoveryHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/discoveries")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(discoveryRequest),
                System.Text.Encoding.UTF8,
                "application/json")
        };
        discoveryHttpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwt);

        var discoveryResponse = await _client.SendAsync(discoveryHttpRequest);
        Assert.Equal(HttpStatusCode.Created, discoveryResponse.StatusCode);

        var getJwt = EvidenceApiFactory.CreateTestJwt("user-456", "evidence.read");
        var getRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/discoveries/investigation/{investigationId}");
        getRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", getJwt);

        var getResponse = await _client.SendAsync(getRequest);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var getContent = await getResponse.Content.ReadAsStringAsync();
        var discoveries = JsonSerializer.Deserialize<List<DiscoveredEvidenceResponse>>(getContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(discoveries);
        Assert.Single(discoveries);
        Assert.Equal(investigationId, discoveries[0].InvestigationId);
        Assert.Equal(evidence.EvidenceId, discoveries[0].EvidenceId);
    }

    [Fact]
    public async Task RecordDiscovery_RejectsDuplicateDiscovery()
    {
        var caseId = Guid.NewGuid();
        var investigationId = Guid.NewGuid();
        var jwt = EvidenceApiFactory.CreateTestJwt("user-123", "evidence.read evidence.write");

        var createRequest = new CreateEvidenceRequest
        {
            CaseId = caseId,
            Name = "Duplicate Test Evidence",
            Description = "For duplicate test",
            LocationFound = "Location B",
            IsImportant = false
        };

        var createHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/evidence")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(createRequest),
                System.Text.Encoding.UTF8,
                "application/json")
        };
        createHttpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwt);

        var createResponse = await _client.SendAsync(createHttpRequest);
        var createContent = await createResponse.Content.ReadAsStringAsync();
        var evidence = JsonSerializer.Deserialize<EvidenceResponse>(createContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(evidence);

        var discoveryRequest = new RecordEvidenceDiscoveryRequest
        {
            InvestigationId = investigationId,
            EvidenceId = evidence.EvidenceId
        };

        var discoveryHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/discoveries")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(discoveryRequest),
                System.Text.Encoding.UTF8,
                "application/json")
        };
        discoveryHttpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwt);

        var discoveryResponse = await _client.SendAsync(discoveryHttpRequest);
        Assert.Equal(HttpStatusCode.Created, discoveryResponse.StatusCode);

        var secondDiscoveryHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/discoveries")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(discoveryRequest),
                System.Text.Encoding.UTF8,
                "application/json")
        };
        secondDiscoveryHttpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwt);

        var secondDiscoveryResponse = await _client.SendAsync(secondDiscoveryHttpRequest);
        Assert.Equal(HttpStatusCode.Conflict, secondDiscoveryResponse.StatusCode);
    }

    [Fact]
    public async Task Discovery_ForAnInvestigationTheCallerDoesNotOwn_IsNotFoundAndWritesNothing()
    {
        var access = (MutableInvestigationAccess)_factory.Services.GetRequiredService<IInvestigationAccess>();
        var evidence = await CreateEvidenceAsync(Guid.NewGuid(), "Sealed");
        var investigationId = Guid.NewGuid();
        access.Owns = false;
        try
        {
            var deniedPost = await SendJsonAsync(HttpMethod.Post, "/api/discoveries",
                new { InvestigationId = investigationId, EvidenceId = evidence.EvidenceId }, "evidence.write");
            Assert.Equal(HttpStatusCode.NotFound, deniedPost.StatusCode);

            using var deniedGet = new HttpRequestMessage(HttpMethod.Get, $"/api/discoveries/investigation/{investigationId}");
            deniedGet.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", EvidenceApiFactory.CreateTestJwt("user-123", "evidence.read"));
            Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(deniedGet)).StatusCode);
        }
        finally
        {
            access.Owns = true;
        }

        using var ownedGet = new HttpRequestMessage(HttpMethod.Get, $"/api/discoveries/investigation/{investigationId}");
        ownedGet.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer", EvidenceApiFactory.CreateTestJwt("user-123", "evidence.read"));
        var owned = await _client.SendAsync(ownedGet);
        Assert.Equal(HttpStatusCode.OK, owned.StatusCode);
        var saved = JsonSerializer.Deserialize<List<DiscoveredEvidenceResponse>>(
            await owned.Content.ReadAsStringAsync(),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(saved);
        Assert.Empty(saved);
    }
}
