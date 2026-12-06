using System.Net;
using System.Net.Http.Json;
using CaseService.Api.Contracts;
using TheMissingPiece.Contracts;
using CaseService.Domain.Enums;

namespace CaseService.IntegrationTests;

/// <summary>GET /api/cases/{id}/solution needs a validated token with the service-only cases.solution scope.</summary>
public class SolutionAuthTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _f;
    public SolutionAuthTests(ApiFactory f) => _f = f;

    private static string ServiceToken() => ApiFactory.Token("cases.solution", sub: "service-account-progress-service");

    private async Task<Guid> CreateCaseAsync()
    {
        var admin = _f.ClientWith(ApiFactory.Token("cases.read cases.write", sub: "admin"));
        var r = await admin.PostAsJsonAsync("/api/cases", new CreateCaseRequest("T", "D", "V", new DateOnly(2024, 1, 1), Difficulty.Hard, "secret culprit"));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<CaseDetailResponse>())!.Id;
    }

    [Fact] public async Task No_token_is_401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.ClientWith(null).GetAsync($"/api/cases/{Guid.NewGuid()}/solution")).StatusCode);

    [Fact] public async Task Old_service_key_header_is_401()
    {
        var c = _f.ClientWith(null);
        c.DefaultRequestHeaders.Add("X-Service-Key", "missingpiece-dev-key");
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync($"/api/cases/{await CreateCaseAsync()}/solution")).StatusCode);
    }

    [Fact] public async Task Player_scopes_are_403()
    {
        var id = await CreateCaseAsync();
        var c = _f.ClientWith(ApiFactory.Token("openid profile cases.read cases.write"));
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"/api/cases/{id}/solution")).StatusCode);
    }

    [Fact] public async Task Expired_service_token_is_401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.ClientWith(ApiFactory.Token("cases.solution", lifetime: TimeSpan.FromSeconds(-30)))
            .GetAsync($"/api/cases/{Guid.NewGuid()}/solution")).StatusCode);

    [Fact] public async Task Service_token_reads_the_solution()
    {
        var id = await CreateCaseAsync();
        var r = await _f.ClientWith(ServiceToken()).GetAsync($"/api/cases/{id}/solution");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("secret culprit", (await r.Content.ReadFromJsonAsync<CaseSolutionResponse>())!.Solution);
    }

    [Fact] public async Task Service_token_gets_404_for_a_missing_case() =>
        Assert.Equal(HttpStatusCode.NotFound, (await _f.ClientWith(ServiceToken()).GetAsync($"/api/cases/{Guid.NewGuid()}/solution")).StatusCode);

    [Fact] public async Task Solution_scope_alone_cannot_list_or_write_cases()
    {
        var c = _f.ClientWith(ServiceToken());
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/cases")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync("/api/cases",
            new CreateCaseRequest("T", "D", "V", new DateOnly(2024, 1, 1), Difficulty.Hard, "x"))).StatusCode);
    }
}
