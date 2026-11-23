using System.Net;
using System.Net.Http.Json;
using IdentityService.Api.Contracts;
using IdentityService.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityService.IntegrationTests;

/// <summary>Caller-facing picture contract, including storage dependency failures.</summary>
public class ProfilePictureContractTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _f;
    public ProfilePictureContractTests(ApiFactory f) => _f = f;

    [Fact]
    public async Task Upload_response_has_the_picture_fields_and_no_key_url_or_token()
    {
        var client = await WithProfile("contract-shape");
        var png = TestImages.Png();

        var put = await client.PutAsync("/api/users/me/picture", TestImages.Upload(png, "image/png"));
        var text = await put.Content.ReadAsStringAsync();
        var body = System.Text.Json.JsonSerializer.Deserialize<UserResponse>(text, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.True(body!.HasPicture);
        Assert.NotNull(body.PictureUpdatedAt);
        Assert.DoesNotContain("pictureKey", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("http", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("token", text, StringComparison.OrdinalIgnoreCase);

        var get = await client.GetAsync("/api/users/me/picture");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal(png, await get.Content.ReadAsByteArrayAsync());
        Assert.Contains("private", get.Headers.CacheControl!.ToString());
        Assert.Contains("no-store", get.Headers.CacheControl!.ToString());
        Assert.Equal("nosniff", get.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task Storage_outage_is_503_and_leaves_the_profile_without_a_picture()
    {
        using var down = _f.WithWebHostBuilder(b => b.ConfigureServices(s => s.AddSingleton<IProfilePictureStore>(new DownStore())));
        var client = down.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", ApiFactory.Token("identity.read identity.write", sub: "contract-down"));
        await client.PutAsJsonAsync("/api/users/me", new UpsertProfileRequest("C", "contract-down@x.com"));

        var put = await client.PutAsync("/api/users/me/picture", TestImages.Upload(TestImages.Png(), "image/png"));
        var text = await put.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, put.StatusCode);
        Assert.Contains("Picture storage is unavailable", text);
        Assert.DoesNotContain("secret", text);
        Assert.False((await client.GetFromJsonAsync<UserResponse>("/api/users/me"))!.HasPicture);
    }

    [Fact]
    public async Task Invalid_storage_key_does_not_change_the_profile_or_appear_in_the_response()
    {
        const string badKey = "../not-a-key";
        using var host = _f.WithWebHostBuilder(b => b.ConfigureServices(s => s.AddSingleton<IProfilePictureStore>(new BadKeyStore(badKey))));
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", ApiFactory.Token("identity.read identity.write", sub: "contract-key"));
        await client.PutAsJsonAsync("/api/users/me", new UpsertProfileRequest("K", "contract-key@x.com"));

        var put = await client.PutAsync("/api/users/me/picture", TestImages.Upload(TestImages.Png(), "image/png"));
        var text = await put.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, put.StatusCode);
        Assert.DoesNotContain(badKey, text);
        Assert.DoesNotContain("not-a-key", text);
        Assert.False((await client.GetFromJsonAsync<UserResponse>("/api/users/me"))!.HasPicture);
    }

    private async Task<HttpClient> WithProfile(string sub)
    {
        var client = _f.ClientWith(ApiFactory.Token("identity.read identity.write", sub: sub));
        Assert.True((await client.PutAsJsonAsync("/api/users/me", new UpsertProfileRequest(sub, $"{sub}@x.com"))).IsSuccessStatusCode);
        return client;
    }

    private sealed class DownStore : IProfilePictureStore
    {
        public Task<string> SaveAsync(ReadOnlyMemory<byte> data, CancellationToken ct = default) => throw new IOException("disk failure at /srv/secret/pictures");
        public Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default) => throw new IOException("disk failure at /srv/secret/pictures");
        public Task DeleteAsync(string key, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class BadKeyStore(string key) : IProfilePictureStore
    {
        public Task<string> SaveAsync(ReadOnlyMemory<byte> data, CancellationToken ct = default) => Task.FromResult(key);
        public Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default) => Task.FromResult<Stream?>(null);
        public Task DeleteAsync(string key, CancellationToken ct = default) => Task.CompletedTask;
    }
}
