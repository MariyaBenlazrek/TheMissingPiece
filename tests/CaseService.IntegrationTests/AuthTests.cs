using System.Net;
using System.Net.Http.Json;
using CaseService.Api.Contracts;
using CaseService.Domain.Enums;

namespace CaseService.IntegrationTests;

public class AuthTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _f;
    public AuthTests(ApiFactory f) => _f = f;

    private static readonly CreateCaseRequest NewCase = new("Blackwood", "A murder.", "Lord B", new DateOnly(2024, 1, 1), Difficulty.Easy, "The butler");

    [Fact] public async Task Public_health_needs_no_token() =>
        Assert.Equal(HttpStatusCode.OK, (await _f.ClientWith(null).GetAsync("/api/health")).StatusCode);

    [Fact] public async Task No_token_is_401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.ClientWith(null).GetAsync("/api/cases")).StatusCode);

    public static TheoryData<string> BadTokens => new()
    {
        "garbage",
        ApiFactory.Token("cases.read", lifetime: TimeSpan.FromSeconds(-30)),
        ApiFactory.Token("cases.read", issuer: "https://evil.test"),
        ApiFactory.Token("cases.read", audience: "other-api"),
        ApiFactory.Token("cases.read", key: ApiFactory.WrongKey),
    };

    [Theory, MemberData(nameof(BadTokens))]
    public async Task Invalid_token_is_401(string token) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.ClientWith(token).GetAsync("/api/cases")).StatusCode);

    [Fact] public async Task Token_without_required_scope_is_403() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await _f.ClientWith(ApiFactory.Token("profile")).GetAsync("/api/cases")).StatusCode);

    [Fact] public async Task Read_scope_can_list_but_not_write()
    {
        var c = _f.ClientWith(ApiFactory.Token("cases.read"));
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/cases")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync("/api/cases", NewCase)).StatusCode);
    }

    [Fact] public async Task Write_scope_can_create_but_not_read()
    {
        var c = _f.ClientWith(ApiFactory.Token("cases.write"));
        Assert.Equal(HttpStatusCode.Created, (await c.PostAsJsonAsync("/api/cases", NewCase)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/cases")).StatusCode);
    }

    [Fact] public async Task Combined_scopes_work_from_space_delimited_claim() =>
        Assert.Equal(HttpStatusCode.OK, (await _f.ClientWith(ApiFactory.Token("openid cases.read")).GetAsync("/api/cases")).StatusCode);
}
