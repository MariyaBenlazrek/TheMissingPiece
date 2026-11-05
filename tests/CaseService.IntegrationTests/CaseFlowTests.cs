using System.Net;
using System.Net.Http.Json;
using CaseService.Api.Contracts;
using CaseService.Domain.Enums;

namespace CaseService.IntegrationTests;

public class CaseFlowTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _admin, _player;
    public CaseFlowTests(ApiFactory f)
    {
        _admin = f.ClientWith(ApiFactory.Token("cases.read cases.write", sub: "admin"));
        _player = f.ClientWith(ApiFactory.Token("cases.read", sub: "player"));
    }

    private async Task<CaseDetailResponse> CreateAsync()
    {
        var r = await _admin.PostAsJsonAsync("/api/cases", new CreateCaseRequest("T", "D", "V", new DateOnly(2024, 1, 1), Difficulty.Hard, "secret culprit"));
        return (await r.Content.ReadFromJsonAsync<CaseDetailResponse>())!;
    }

    [Fact] public async Task Publishing_without_suspects_is_400() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await _admin.PostAsync($"/api/cases/{(await CreateAsync()).Id}/publish", null)).StatusCode);

    [Fact] public async Task Invalid_create_is_400() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await _admin.PostAsJsonAsync("/api/cases", new { title = "", description = "x", victim = "v", solution = "s" })).StatusCode);

    [Fact] public async Task Players_see_only_published_cases_and_never_the_solution()
    {
        var c = await CreateAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await _player.GetAsync($"/api/cases/{c.Id}")).StatusCode); // draft hidden
        await _admin.PostAsJsonAsync($"/api/cases/{c.Id}/suspects", new AddSuspectRequest("Jim", "Cook", "Brother"));
        await _admin.PostAsJsonAsync($"/api/cases/{c.Id}/locations", new AddLocationRequest("Kitchen", null));
        Assert.Equal(HttpStatusCode.OK, (await _admin.PostAsync($"/api/cases/{c.Id}/publish", null)).StatusCode);

        var res = await _player.GetAsync($"/api/cases/{c.Id}");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret culprit", body);
        Assert.Contains("Jim", body);
    }

    [Fact] public async Task Missing_case_is_404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await _admin.GetAsync($"/api/cases/{Guid.NewGuid()}")).StatusCode);
}
