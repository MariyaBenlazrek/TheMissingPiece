using System.Net;
using System.Net.Http.Headers;

namespace Platform.IntegrationTests;

/// <summary>The hidden solution is reachable only with the service-only scope, not with a player token or the old shared header.</summary>
[Collection("platform")]
public sealed class SolutionAccessTests(PlatformFixture platform)
{
    [Fact]
    public async Task Player_token_with_every_player_scope_is_forbidden()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/cases/{Guid.NewGuid()}/solution");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", TestAuth.Token(TestAuth.Player, TestAuth.AllScopes));
        Assert.Equal(HttpStatusCode.Forbidden, (await platform.Cases.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Old_shared_service_key_header_is_not_a_credential()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/cases/{Guid.NewGuid()}/solution");
        request.Headers.TryAddWithoutValidation("X-Service-Key", "missingpiece-dev-key");
        Assert.Equal(HttpStatusCode.Unauthorized, (await platform.Cases.SendAsync(request)).StatusCode);
    }
}
