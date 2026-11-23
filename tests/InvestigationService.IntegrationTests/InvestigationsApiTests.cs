using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace InvestigationService.IntegrationTests;

public sealed class InvestigationsApiTests : IClassFixture<InvestigationApiFactory>, IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly InvestigationApiFactory _factory;
    private HttpClient _client = null!;

    public InvestigationsApiTests(InvestigationApiFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.EnsureDatabaseAsync();
        _client = _factory.CreateClient();
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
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
        var response = await _client.GetAsync($"/api/investigations/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedGet_RejectsMalformedBearerToken()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/investigations/{Guid.NewGuid()}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-jwt");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public static TheoryData<string> BadTokens => new()
    {
        "garbage",
        InvestigationApiFactory.Token("investigations.read", lifetime: TimeSpan.FromSeconds(-30)),
        InvestigationApiFactory.Token("investigations.read", issuer: "https://evil.test"),
        InvestigationApiFactory.Token("investigations.read", audience: "other-api"),
        InvestigationApiFactory.Token("investigations.read", key: InvestigationApiFactory.WrongKey),
    };

    [Theory]
    [MemberData(nameof(BadTokens))]
    public async Task ProtectedGet_RejectsInvalidToken(string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/investigations/{Guid.NewGuid()}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedGet_RejectsUnrelatedScope()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/investigations/{Guid.NewGuid()}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", InvestigationApiFactory.Token("profile"));

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_RejectsReadOnlyScope()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/investigations")
        {
            Content = JsonContent(new { CaseId = Guid.NewGuid() })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", InvestigationApiFactory.Token("investigations.read"));

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_RejectsWriteOnlyScope()
    {
        var userId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/investigations/{Guid.NewGuid()}");
        request.Headers.Authorization = Bearer(userId, "investigations.write");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateAndGet_UsesTokenSubjectAndReadWriteScopes()
    {
        var userId = Guid.NewGuid();
        var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/investigations")
        {
            Content = JsonContent(new { CaseId = Guid.NewGuid() })
        };
        createRequest.Headers.Authorization = Bearer(userId, "investigations.write");

        var createResponse = await _client.SendAsync(createRequest);
        var created = await ReadAsync<InvestigationResponse>(createResponse);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.Equal(userId, created.UserId);

        using var getRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/investigations/{created.InvestigationId}");
        getRequest.Headers.Authorization = Bearer(userId, "investigations.read");

        var getResponse = await _client.SendAsync(getRequest);

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task Get_ReturnsNotFoundForAnotherUsersInvestigation()
    {
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/investigations")
        {
            Content = JsonContent(new { CaseId = Guid.NewGuid() })
        };
        createRequest.Headers.Authorization = Bearer(ownerId, "investigations.write");
        var created = await ReadAsync<InvestigationResponse>(await _client.SendAsync(createRequest));

        using var getRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/investigations/{created.InvestigationId}");
        getRequest.Headers.Authorization = Bearer(otherUserId, "investigations.read");

        var response = await _client.SendAsync(getRequest);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Access_IsNoContentForTheOwnerAndNotFoundOtherwise()
    {
        var (userId, id) = await CreateInvestigationAsync();

        using var ownerRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/investigations/{id}/access");
        ownerRequest.Headers.Authorization = Bearer(userId, "investigations.read");
        var owner = await _client.SendAsync(ownerRequest);
        Assert.Equal(HttpStatusCode.NoContent, owner.StatusCode);

        using var otherRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/investigations/{id}/access");
        otherRequest.Headers.Authorization = Bearer(Guid.NewGuid(), "investigations.read");
        var other = await _client.SendAsync(otherRequest);
        Assert.Equal(HttpStatusCode.NotFound, other.StatusCode);

        using var missingRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/investigations/{Guid.NewGuid()}/access");
        missingRequest.Headers.Authorization = Bearer(userId, "investigations.read");
        var missing = await _client.SendAsync(missingRequest);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        using var anonymous = new HttpRequestMessage(HttpMethod.Get, $"/api/investigations/{id}/access");
        var unsigned = await _client.SendAsync(anonymous);
        Assert.Equal(HttpStatusCode.Unauthorized, unsigned.StatusCode);
    }

    [Fact]
    public async Task SubmitAccusation_RejectsSecondAccusation()
    {
        var userId = Guid.NewGuid();
        var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/investigations")
        {
            Content = JsonContent(new { CaseId = Guid.NewGuid() })
        };
        createRequest.Headers.Authorization = Bearer(userId, "investigations.write");
        var created = await ReadAsync<InvestigationResponse>(await _client.SendAsync(createRequest));

        async Task<HttpResponseMessage> SubmitAsync(Guid suspectId)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"/api/investigations/{created.InvestigationId}/accusation")
            {
                Content = JsonContent(new { SuspectId = suspectId, Motive = "A valid motive" })
            };
            request.Headers.Authorization = Bearer(userId, "investigations.write");
            return await _client.SendAsync(request);
        }

        var firstResponse = await SubmitAsync(Guid.NewGuid());
        var secondResponse = await SubmitAsync(Guid.NewGuid());

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    private async Task<(Guid UserId, Guid InvestigationId)> CreateInvestigationAsync()
    {
        var userId = Guid.NewGuid();
        var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/investigations")
        {
            Content = JsonContent(new { CaseId = Guid.NewGuid() })
        };
        createRequest.Headers.Authorization = Bearer(userId, "investigations.write");
        var created = await ReadAsync<InvestigationResponse>(await _client.SendAsync(createRequest));
        return (userId, created.InvestigationId);
    }

    private async Task<HttpResponseMessage> PatchAsync(Guid userId, Guid investigationId, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/investigations/{investigationId}")
        {
            Content = JsonContent(body)
        };
        request.Headers.Authorization = Bearer(userId, "investigations.write");
        return await _client.SendAsync(request);
    }

    [Fact]
    public async Task Patch_CompletedTwice_ReturnsConflict()
    {
        var (userId, id) = await CreateInvestigationAsync();

        var first = await PatchAsync(userId, id, new { Status = "Completed" });
        var second = await PatchAsync(userId, id, new { Status = "Completed" });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Patch_UnknownStatus_ReturnsBadRequest()
    {
        var (userId, id) = await CreateInvestigationAsync();

        var response = await PatchAsync(userId, id, new { Status = "Bogus" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_NotesTooLong_ReturnsBadRequest()
    {
        var (userId, id) = await CreateInvestigationAsync();

        var response = await PatchAsync(userId, id, new { Notes = new string('x', 2001) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("InProgress")]
    [InlineData("Abandoned")]
    public async Task Patch_InProgressOrAbandoned_IsAcceptedAndIgnored(string status)
    {
        var (userId, id) = await CreateInvestigationAsync();

        var response = await PatchAsync(userId, id, new { Status = status });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static AuthenticationHeaderValue Bearer(Guid userId, string scope)
    {
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(InvestigationApiFactory.SigningKey)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: InvestigationApiFactory.Issuer,
            audience: InvestigationApiFactory.Audience,
            claims:
            [
                new(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new("scope", scope),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
            ],
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: credentials);

        return new AuthenticationHeaderValue(
            "Bearer",
            new JwtSecurityTokenHandler().WriteToken(token));
    }

    private static StringContent JsonContent<T>(T value) => new(
        JsonSerializer.Serialize(value, JsonOptions),
        Encoding.UTF8,
        "application/json");

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var value = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        return value ?? throw new InvalidOperationException("The API returned an empty response.");
    }

    private sealed class InvestigationResponse
    {
        public Guid InvestigationId { get; set; }
        public Guid UserId { get; set; }
        public Guid CaseId { get; set; }
    }
}
