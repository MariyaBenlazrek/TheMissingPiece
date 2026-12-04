using IdentityService.Data.Context;
using IdentityService.Domain.Entities;
using IdentityService.Domain.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.IntegrationTests;

/// <summary>
/// Two requests replace the same picture at the same time. The second save must fail with a concurrency
/// conflict (mapped to 409) instead of silently overwriting the first. Also applies every migration, so the
/// hand-written AddPictureVersion migration and the model snapshot are checked against the model.
/// </summary>
public sealed class PictureConcurrencyTests : IDisposable
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"identity-{Guid.NewGuid():N}.db");

    private IdentityDbContext Context() =>
        new(new DbContextOptionsBuilder<IdentityDbContext>().UseSqlite($"Data Source={_db}").Options);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { File.Delete(_db); } catch (IOException) { /* best effort */ }
    }

    [Fact]
    public async Task Second_simultaneous_picture_replace_is_a_concurrency_conflict()
    {
        await using (var setup = Context())
        {
            await setup.Database.MigrateAsync();
            setup.Users.Add(new UserProfile("sub-1", "Ada", "ada@example.com"));
            await setup.SaveChangesAsync();
        }

        await using var first = Context();
        await using var second = Context();
        var a = await first.Users.SingleAsync(u => u.Id == "sub-1");
        var b = await second.Users.SingleAsync(u => u.Id == "sub-1");
        a.SetPicture(new string('a', 32), ImageFormat.Png);
        b.SetPicture(new string('b', 32), ImageFormat.Png);

        await first.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());

        await using var check = Context();
        Assert.Equal(new string('a', 32), (await check.Users.SingleAsync(u => u.Id == "sub-1")).PictureKey);
    }
}
