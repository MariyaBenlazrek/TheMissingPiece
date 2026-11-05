using System.Net;
using System.Net.Http.Json;
using InterviewService.Api.Contracts;

namespace InterviewService.IntegrationTests;

public class AuthTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _f;
    public AuthTests(ApiFactory f) => _f = f;

    private static StartInterviewRequest NewInterview() => new(Guid.NewGuid(), Guid.NewGuid(), "James");

    [Fact]
    public async Task Public_health_needs_no_token() =>
        Assert.Equal(HttpStatusCode.OK, (await _f.ClientWith(null).GetAsync("/api/health")).StatusCode);

    [Fact]
    public async Task No_token_is_401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.ClientWith(null).GetAsync($"/api/interviews?investigationId={Guid.NewGuid()}")).StatusCode);

    public static TheoryData<string> BadTokens => new()
    {
        "garbage",
        ApiFactory.Token("interviews.read", lifetime: TimeSpan.FromSeconds(-30)),
        ApiFactory.Token("interviews.read", issuer: "https://evil.test"),
        ApiFactory.Token("interviews.read", audience: "other-api"),
        ApiFactory.Token("interviews.read", key: ApiFactory.WrongKey),
    };

    [Theory, MemberData(nameof(BadTokens))]
    public async Task Invalid_token_is_401(string token) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.ClientWith(token).GetAsync($"/api/interviews?investigationId={Guid.NewGuid()}")).StatusCode);

    [Fact]
    public async Task Token_without_required_scope_is_403() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await _f.ClientWith(ApiFactory.Token("profile")).GetAsync($"/api/interviews?investigationId={Guid.NewGuid()}")).StatusCode);

    [Fact]
    public async Task Read_scope_can_list_but_not_write()
    {
        var c = _f.ClientWith(ApiFactory.Token("interviews.read"));
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync($"/api/interviews?investigationId={Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync("/api/interviews", NewInterview())).StatusCode);
    }

    [Fact]
    public async Task Write_scope_can_start_but_not_read()
    {
        var c = _f.ClientWith(ApiFactory.Token("interviews.write"));
        Assert.Equal(HttpStatusCode.Created, (await c.PostAsJsonAsync("/api/interviews", NewInterview())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"/api/interviews?investigationId={Guid.NewGuid()}")).StatusCode);
    }
}
