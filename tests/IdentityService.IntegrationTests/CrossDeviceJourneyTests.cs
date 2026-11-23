using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using IdentityService.Api.Contracts;

namespace IdentityService.IntegrationTests;

/// <summary>
/// The profile picture follows the account, not the session: each device signs in on its own,
/// gets its own token, and nothing is copied between devices.
/// </summary>
public class CrossDeviceJourneyTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _f;
    public CrossDeviceJourneyTests(ApiFactory f) => _f = f;

    private const string Scopes = "openid identity.read identity.write";

    [Fact] public async Task Picture_uploaded_on_device_A_is_returned_on_device_B_after_an_independent_sign_in()
    {
        // Device A: signs in, creates the profile, uploads a picture.
        var tokenA = ApiFactory.Token(Scopes, sub: "journey-user");
        var deviceA = _f.ClientWith(tokenA);
        await deviceA.PutAsJsonAsync("/api/users/me", new UpsertProfileRequest("Journey", "journey@x.com"));
        var first = TestImages.Png(1);
        Assert.Equal(HttpStatusCode.OK, (await deviceA.PutAsync("/api/users/me/picture", TestImages.Upload(first, "image/png"))).StatusCode);

        // Device B: its own sign-in (a different token for the same account) against a separate API instance
        // that only shares the database and picture storage with A's.
        var tokenB = ApiFactory.Token(Scopes, sub: "journey-user");
        Assert.NotEqual(tokenA, tokenB);
        Assert.NotEqual(Jti(tokenA), Jti(tokenB));
        using var instanceB = _f.WithWebHostBuilder(_ => { });
        var deviceB = instanceB.CreateClient();
        deviceB.DefaultRequestHeaders.Authorization = new("Bearer", tokenB);

        var profileB = (await deviceB.GetFromJsonAsync<UserResponse>("/api/users/me"))!;
        Assert.Equal("Journey", profileB.DisplayName);
        Assert.True(profileB.HasPicture);
        Assert.Equal(first, await deviceB.GetByteArrayAsync("/api/users/me/picture"));

        // Device A changes the picture; Device B sees the update on its next request.
        var second = TestImages.Jpeg();
        await deviceA.PutAsync("/api/users/me/picture", TestImages.Upload(second, "image/jpeg"));
        var updated = await deviceB.GetAsync("/api/users/me/picture");
        Assert.Equal("image/jpeg", updated.Content.Headers.ContentType!.MediaType);
        Assert.Equal(second, await updated.Content.ReadAsByteArrayAsync());
    }

    [Fact] public async Task Another_account_signing_in_on_device_B_cannot_read_or_replace_the_picture()
    {
        var owner = _f.ClientWith(ApiFactory.Token(Scopes, sub: "journey-owner"));
        await owner.PutAsJsonAsync("/api/users/me", new UpsertProfileRequest("Owner", "jowner@x.com"));
        var original = TestImages.Png(5);
        await owner.PutAsync("/api/users/me/picture", TestImages.Upload(original, "image/png"));

        var stranger = _f.ClientWith(ApiFactory.Token(Scopes, sub: "journey-stranger"));
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync("/api/users/journey-owner/picture")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync("/api/users/me/picture")).StatusCode); // her own, which does not exist
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PutAsync("/api/users/me/picture", TestImages.Upload(TestImages.Png(6), "image/png"))).StatusCode); // no profile of her own

        Assert.Equal(original, await owner.GetByteArrayAsync("/api/users/me/picture"));
    }

    [Fact] public async Task A_signed_out_device_has_no_access_while_the_other_device_keeps_working()
    {
        var sub = "journey-signout";
        var deviceA = _f.ClientWith(ApiFactory.Token(Scopes, sub: sub));
        var deviceB = _f.ClientWith(ApiFactory.Token(Scopes, sub: sub));
        await deviceA.PutAsJsonAsync("/api/users/me", new UpsertProfileRequest("S", "jsign@x.com"));
        await deviceA.PutAsync("/api/users/me/picture", TestImages.Upload(TestImages.Png(), "image/png"));

        // Signing out revokes Device A's token. Device B keeps its own token.
        Assert.Equal(HttpStatusCode.NoContent, (await deviceA.PostAsync("/api/users/me/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await deviceA.GetAsync("/api/users/me/picture")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await deviceB.GetAsync("/api/users/me/picture")).StatusCode);

        deviceA.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.Unauthorized, (await deviceA.GetAsync("/api/users/me/picture")).StatusCode);

        // An expired token (a device that stayed signed in too long) is refused as well.
        var expired = _f.ClientWith(ApiFactory.Token(Scopes, sub: sub, lifetime: TimeSpan.FromSeconds(-30)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await expired.GetAsync("/api/users/me/picture")).StatusCode);
    }

    private static string Jti(string token) => new JwtSecurityTokenHandler().ReadJwtToken(token).Id;
}
