using System.Net;
using System.Net.Http.Json;
using IdentityService.Api.Contracts;
using IdentityService.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityService.IntegrationTests;

public class ProfilePictureTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _f;
    public ProfilePictureTests(ApiFactory f) => _f = f;


    private HttpClient As(string sub, string scope = "identity.read identity.write") => _f.ClientWith(ApiFactory.Token(scope, sub: sub));

    private async Task<HttpClient> WithProfile(string sub)
    {
        var c = As(sub);
        Assert.True((await c.PutAsJsonAsync("/api/users/me", new UpsertProfileRequest(sub, $"{sub}@x.com"))).IsSuccessStatusCode);
        return c;
    }

    [Fact] public async Task Valid_png_is_stored_and_read_back_privately()
    {
        var c = await WithProfile("pic-1");
        var png = TestImages.Png();
        var put = await c.PutAsync("/api/users/me/picture", TestImages.Upload(png, "image/png"));
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        var body = (await put.Content.ReadFromJsonAsync<UserResponse>())!;
        Assert.True(body.HasPicture);
        Assert.NotNull(body.PictureUpdatedAt);

        var get = await c.GetAsync("/api/users/me/picture");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal("image/png", get.Content.Headers.ContentType!.MediaType);
        Assert.Equal(png, await get.Content.ReadAsByteArrayAsync());
        Assert.Contains("no-store", get.Headers.CacheControl!.ToString());
        Assert.Contains("private", get.Headers.CacheControl!.ToString());
        Assert.Equal("nosniff", get.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.True((await c.GetFromJsonAsync<UserResponse>("/api/users/me"))!.HasPicture);
    }

    [Fact] public async Task Response_never_exposes_a_url_a_key_or_a_token()
    {
        var c = await WithProfile("pic-2");
        var text = await (await c.PutAsync("/api/users/me/picture", TestImages.Upload(TestImages.Jpeg(), "image/jpeg"))).Content.ReadAsStringAsync();
        Assert.DoesNotContain("http", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pictureKey", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("token", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact] public async Task Upload_without_a_profile_is_404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await As("no-profile").PutAsync("/api/users/me/picture", TestImages.Upload(TestImages.Png(), "image/png"))).StatusCode);

    [Fact] public async Task Missing_file_part_is_400()
    {
        var c = await WithProfile("pic-3");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsync("/api/users/me/picture", TestImages.Upload(TestImages.Png(), "image/png", field: "other"))).StatusCode);
    }

    public static TheoryData<string, byte[], string> BadUploads
    {
        get
        {
            var big = new byte[IdentityService.Domain.Services.ProfilePictureRules.MaxBytes + 1];
            TestImages.Jpeg().CopyTo(big, 0);
            return new()
            {
                { "gif", System.Text.Encoding.ASCII.GetBytes("GIF89a......"), "image/gif" },
                { "svg", System.Text.Encoding.UTF8.GetBytes("<svg onload='alert(1)'/>"), "image/svg+xml" },
                { "html-as-png", System.Text.Encoding.UTF8.GetBytes("<html><script>alert(1)</script></html>"), "image/png" },
                { "png-declared-as-jpeg", TestImages.Png(), "image/jpeg" },
                { "jpeg-declared-as-text", TestImages.Jpeg(), "text/plain" },
                { "truncated-png", TestImages.Png()[..^5], "image/png" },
                { "empty", [], "image/png" },
                { "over-2MB", big, "image/jpeg" },
            };
        }
    }

    [Theory, MemberData(nameof(BadUploads))]
    public async Task Bad_upload_is_400_and_the_saved_picture_is_unchanged(string _, byte[] bytes, string contentType)
    {
        var sub = $"bad-{Guid.NewGuid():N}";
        var c = await WithProfile(sub);
        var good = TestImages.Png(7);
        await c.PutAsync("/api/users/me/picture", TestImages.Upload(good, "image/png"));
        var before = Directory.GetFiles(_f.PicturesDir).Length;

        var res = await c.PutAsync("/api/users/me/picture", TestImages.Upload(bytes, contentType));

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal(good, await c.GetByteArrayAsync("/api/users/me/picture"));
        Assert.Equal(before, Directory.GetFiles(_f.PicturesDir).Length); // nothing written either
    }

    [Fact] public async Task Replacing_the_picture_returns_the_new_one_and_removes_the_old_file()
    {
        using var f = new ApiFactory();
        var c = f.ClientWith(ApiFactory.Token("identity.read identity.write", sub: "rep"));
        await c.PutAsJsonAsync("/api/users/me", new UpsertProfileRequest("R", "rep@x.com"));
        await c.PutAsync("/api/users/me/picture", TestImages.Upload(TestImages.Png(1), "image/png"));
        await c.PutAsync("/api/users/me/picture", TestImages.Upload(TestImages.Jpeg(), "image/jpeg"));
        var get = await c.GetAsync("/api/users/me/picture");
        Assert.Equal("image/jpeg", get.Content.Headers.ContentType!.MediaType);
        Assert.Equal(TestImages.Jpeg(), await get.Content.ReadAsByteArrayAsync());
        Assert.Single(Directory.GetFiles(f.PicturesDir));
    }

    [Fact] public async Task No_picture_is_404()
    {
        var c = await WithProfile("pic-none");
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/users/me/picture")).StatusCode);
    }

    [Fact] public async Task Missing_token_is_401_and_wrong_scope_is_403()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.ClientWith(null).GetAsync("/api/users/me/picture")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.ClientWith(null).PutAsync("/api/users/me/picture", TestImages.Upload(TestImages.Png(), "image/png"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await As("x", "identity.read").PutAsync("/api/users/me/picture", TestImages.Upload(TestImages.Png(), "image/png"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await As("x", "identity.write").GetAsync("/api/users/me/picture")).StatusCode);
    }

    [Fact] public async Task Another_user_cannot_read_a_picture_by_changing_the_id_but_admin_can()
    {
        var owner = await WithProfile("owner");
        var png = TestImages.Png(3);
        await owner.PutAsync("/api/users/me/picture", TestImages.Upload(png, "image/png"));

        Assert.Equal(HttpStatusCode.Forbidden, (await As("intruder").GetAsync("/api/users/owner/picture")).StatusCode);
        Assert.Equal(png, await owner.GetByteArrayAsync("/api/users/owner/picture"));
        Assert.Equal(png, await As("adm", "identity.read identity.admin").GetByteArrayAsync("/api/users/owner/picture"));
    }

    [Fact] public async Task Another_users_upload_never_replaces_my_picture()
    {
        var owner = await WithProfile("owner2");
        var mine = TestImages.Png(4);
        await owner.PutAsync("/api/users/me/picture", TestImages.Upload(mine, "image/png"));
        var other = await WithProfile("other2");
        await other.PutAsync("/api/users/me/picture", TestImages.Upload(TestImages.Png(9), "image/png"));
        Assert.Equal(mine, await owner.GetByteArrayAsync("/api/users/me/picture"));
    }

    private sealed class DownStore : IProfilePictureStore
    {
        public Task<string> SaveAsync(ReadOnlyMemory<byte> data, CancellationToken ct = default) => throw new IOException("disk failure at /srv/secret/pictures");
        public Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default) => throw new IOException("disk failure at /srv/secret/pictures");
        public Task DeleteAsync(string key, CancellationToken ct = default) => Task.CompletedTask;
    }

    [Fact] public async Task Storage_outage_is_a_generic_503_and_leaves_the_profile_unchanged()
    {
        using var down = _f.WithWebHostBuilder(b => b.ConfigureServices(s => s.AddSingleton<IProfilePictureStore>(new DownStore())));
        var c = down.CreateClient();
        c.DefaultRequestHeaders.Authorization = new("Bearer", ApiFactory.Token("identity.read identity.write", sub: "outage"));
        await c.PutAsJsonAsync("/api/users/me", new UpsertProfileRequest("O", "outage@x.com"));

        var put = await c.PutAsync("/api/users/me/picture", TestImages.Upload(TestImages.Png(), "image/png"));
        var text = await put.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.ServiceUnavailable, put.StatusCode);
        Assert.DoesNotContain("secret", text);
        Assert.DoesNotContain("/srv", text);
        Assert.False((await c.GetFromJsonAsync<UserResponse>("/api/users/me"))!.HasPicture);
    }
}
