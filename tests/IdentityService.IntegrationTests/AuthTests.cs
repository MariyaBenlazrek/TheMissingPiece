using System.Net;
using System.Net.Http.Json;
using IdentityService.Api.Contracts;

namespace IdentityService.IntegrationTests;

public class AuthTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _f;
    public AuthTests(ApiFactory f) => _f = f;

    private static readonly UpsertProfileRequest Profile = new("Luca", "luca@x.com");

    [Fact] public async Task Public_health_needs_no_token() =>
        Assert.Equal(HttpStatusCode.OK, (await _f.ClientWith(null).GetAsync("/api/health")).StatusCode);

    [Fact] public async Task No_token_is_401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.ClientWith(null).GetAsync("/api/users/me")).StatusCode);

    [Fact] public async Task Token_without_jti_is_401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.ClientWith(ApiFactory.Token("identity.read", includeJti: false)).GetAsync("/api/users/me")).StatusCode);

    public static TheoryData<string> BadTokens => new()
    {
        "garbage",
        ApiFactory.Token("identity.read", lifetime: TimeSpan.FromSeconds(-30)),
        ApiFactory.Token("identity.read", issuer: "https://evil.test"),
        ApiFactory.Token("identity.read", audience: "other-api"),
        ApiFactory.Token("identity.read", key: ApiFactory.WrongKey),
    };

    [Theory, MemberData(nameof(BadTokens))]
    public async Task Invalid_token_is_401(string token) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.ClientWith(token).GetAsync("/api/users/me")).StatusCode);

    [Fact] public async Task Token_without_required_scope_is_403() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await _f.ClientWith(ApiFactory.Token("openid")).GetAsync("/api/users/me")).StatusCode);

    [Fact] public async Task Read_scope_cannot_write_and_write_scope_cannot_read()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await _f.ClientWith(ApiFactory.Token("identity.read")).PutAsJsonAsync("/api/users/me", Profile)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _f.ClientWith(ApiFactory.Token("identity.write")).GetAsync("/api/users/me")).StatusCode);
    }

    [Fact] public async Task Write_scope_creates_then_read_scope_reads_own_profile()
    {
        var w = _f.ClientWith(ApiFactory.Token("identity.write", sub: "u-a"));
        Assert.Equal(HttpStatusCode.Created, (await w.PutAsJsonAsync("/api/users/me", Profile)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await w.PutAsJsonAsync("/api/users/me", Profile with { DisplayName = "L2" })).StatusCode);
        var me = await _f.ClientWith(ApiFactory.Token("identity.read", sub: "u-a")).GetFromJsonAsync<UserResponse>("/api/users/me");
        Assert.Equal("L2", me!.DisplayName);
        Assert.Equal("Player", me.Role);
    }

    [Fact] public async Task User_cannot_read_another_users_profile_but_admin_can()
    {
        await _f.ClientWith(ApiFactory.Token("identity.write", sub: "u-b")).PutAsJsonAsync("/api/users/me", new UpsertProfileRequest("B", "b@x.com"));
        Assert.Equal(HttpStatusCode.Forbidden, (await _f.ClientWith(ApiFactory.Token("identity.read", sub: "u-c")).GetAsync("/api/users/u-b")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _f.ClientWith(ApiFactory.Token("identity.read", sub: "u-b")).GetAsync("/api/users/u-b")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _f.ClientWith(ApiFactory.Token("identity.read identity.admin", sub: "adm")).GetAsync("/api/users/u-b")).StatusCode);
    }

    [Fact] public async Task Invalid_profile_is_400_and_duplicate_email_is_400()
    {
        var w = _f.ClientWith(ApiFactory.Token("identity.write", sub: "u-d"));
        Assert.Equal(HttpStatusCode.BadRequest, (await w.PutAsJsonAsync("/api/users/me", new { displayName = "", email = "x" })).StatusCode);
        await w.PutAsJsonAsync("/api/users/me", new UpsertProfileRequest("D", "dup@x.com"));
        var other = _f.ClientWith(ApiFactory.Token("identity.write", sub: "u-e"));
        Assert.Equal(HttpStatusCode.BadRequest, (await other.PutAsJsonAsync("/api/users/me", new UpsertProfileRequest("E", "dup@x.com"))).StatusCode);
    }
}
