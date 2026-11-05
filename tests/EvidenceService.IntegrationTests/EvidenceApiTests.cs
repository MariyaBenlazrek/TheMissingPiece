using System.Net;
using System.Text.Json;
using EvidenceService.Api.Contracts;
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

    [Fact]
    public async Task Health_IsPublicWithoutBearerToken()
    {
        var response = await _client.GetAsync("/health");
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
}
