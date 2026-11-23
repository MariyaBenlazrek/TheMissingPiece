using IdentityService.Data.Repositories;

namespace IdentityService.IntegrationTests;

public sealed class ProfilePictureStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"pics-{Guid.NewGuid():N}");
    private readonly FileProfilePictureStore _store;
    public ProfilePictureStoreTests() => _store = new FileProfilePictureStore(_dir);
    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private static async Task<byte[]> ReadAllAsync(Stream s) { await using var _ = s; using var m = new MemoryStream(); await s.CopyToAsync(m); return m.ToArray(); }

    [Fact] public async Task Saved_bytes_come_back_under_a_random_key()
    {
        var a = await _store.SaveAsync(new byte[] { 1, 2, 3 });
        var b = await _store.SaveAsync(new byte[] { 1, 2, 3 });
        Assert.NotEqual(a, b);
        Assert.Matches("^[0-9a-f]{32}$", a);
        Assert.Equal(new byte[] { 1, 2, 3 }, await ReadAllAsync((await _store.OpenReadAsync(a))!));
    }

    [Fact]
    public async Task A_second_store_instance_over_the_same_directory_sees_the_file()
    {
        var key = await _store.SaveAsync(new byte[] { 9 });
        await using var s = await new FileProfilePictureStore(_dir).OpenReadAsync(key);
        Assert.NotNull(s); // shared, persistent storage
    }

    [Fact] public async Task Missing_key_returns_null_and_delete_is_idempotent()
    {
        Assert.Null(await _store.OpenReadAsync(new string('a', 32)));
        await _store.DeleteAsync(new string('a', 32));
        var key = await _store.SaveAsync(new byte[] { 1 });
        await _store.DeleteAsync(key);
        Assert.Null(await _store.OpenReadAsync(key));
    }

    [Theory, InlineData("../secret"), InlineData("..\\secret"), InlineData("/etc/passwd"), InlineData(""), InlineData("ABC")]
    public async Task Keys_that_could_escape_the_directory_are_rejected(string key) =>
        await Assert.ThrowsAsync<ArgumentException>(() => _store.OpenReadAsync(key));

    [Fact] public async Task No_temp_files_are_left_behind()
    {
        await _store.SaveAsync(new byte[] { 1 });
        Assert.DoesNotContain(Directory.GetFiles(_dir), f => f.EndsWith(".tmp"));
    }
}
