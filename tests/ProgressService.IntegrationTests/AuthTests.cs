using System.Net;
using System.Net.Http.Json;
using ProgressService.Api.Contracts;

namespace ProgressService.IntegrationTests;

public class AuthTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _f;
    public AuthTests(ApiFactory f) => _f = f;

    private static CreateProgressRequest NewScorecard() =>
        new(Guid.NewGuid(), "player", 2, 2, 2, "hidden-culprit-secret", "hidden-motive-secret");

    [Fact]
    public async Task Public_health_needs_no_token() =>
        Assert.Equal(HttpStatusCode.OK, (await _f.ClientWith(null).GetAsync("/api/health")).StatusCode);

    [Fact]
    public async Task No_token_is_401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.ClientWith(null).GetAsync("/api/progress")).StatusCode);

    public static TheoryData<string> BadTokens => new()
    {
        "garbage",
        ApiFactory.Token("progress.read", lifetime: TimeSpan.FromSeconds(-30)),
        ApiFactory.Token("progress.read", issuer: "https://evil.test"),
        ApiFactory.Token("progress.read", audience: "other-api"),
        ApiFactory.Token("progress.read", key: ApiFactory.WrongKey),
    };

    [Theory, MemberData(nameof(BadTokens))]
    public async Task Invalid_token_is_401(string token) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.ClientWith(token).GetAsync("/api/progress")).StatusCode);

    [Fact]
    public async Task Token_without_required_scope_is_403() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await _f.ClientWith(ApiFactory.Token("profile")).GetAsync("/api/progress")).StatusCode);

    [Fact]
    public async Task Read_scope_can_list_but_not_write()
    {
        var c = _f.ClientWith(ApiFactory.Token("progress.read"));
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/progress")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync("/api/progress", NewScorecard())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PutAsJsonAsync($"/api/progress/{Guid.NewGuid()}/counts", new UpdateCountsRequest(1, 0, 0))).StatusCode);
    }

    [Fact]
    public async Task Write_scope_cannot_read_or_create()
    {
        var c = _f.ClientWith(ApiFactory.Token("progress.write"));
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/progress")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync("/api/progress", NewScorecard())).StatusCode);
    }

    [Fact]
    public async Task Admin_scope_can_create_but_not_read()
    {
        var c = _f.ClientWith(ApiFactory.Token("progress.admin"));
        Assert.Equal(HttpStatusCode.Created, (await c.PostAsJsonAsync("/api/progress", NewScorecard())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/progress")).StatusCode);
    }
}
