using System.Text.RegularExpressions;

namespace IdentityService.Data.Repositories;

/// <summary>Opaque blob storage for profile pictures. Swap the implementation for object storage without touching callers.</summary>
public interface IProfilePictureStore
{
    /// <returns>A random key; it is not derived from the user, the filename or the content.</returns>
    Task<string> SaveAsync(ReadOnlyMemory<byte> data, CancellationToken ct = default);
    Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default);
    Task DeleteAsync(string key, CancellationToken ct = default);
}

/// <summary>Files under a configured directory shared by every instance and device-agnostic. Fails with IOException.</summary>
public sealed partial class FileProfilePictureStore : IProfilePictureStore
{
    private readonly string _root;

    public FileProfilePictureStore(string root)
    {
        _root = Path.GetFullPath(root);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(ReadOnlyMemory<byte> data, CancellationToken ct = default)
    {
        var key = Guid.NewGuid().ToString("N");
        var tmp = PathFor(key) + ".tmp";
        try
        {
            await File.WriteAllBytesAsync(tmp, data.ToArray(), ct);
            File.Move(tmp, PathFor(key)); // readers never see a half-written picture
        }
        catch { TryDelete(tmp); throw; }
        return key;
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default)
    {
        var path = PathFor(key);
        return Task.FromResult<Stream?>(File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true) : null);
    }

    public Task DeleteAsync(string key, CancellationToken ct = default)
    {
        TryDelete(PathFor(key));
        return Task.CompletedTask;
    }

    // Keys are 32 hex chars, so a tampered database value can never escape the root directory.
    private string PathFor(string key) =>
        KeyPattern().IsMatch(key) ? Path.Combine(_root, key) : throw new ArgumentException("Invalid picture key.", nameof(key));

    private static void TryDelete(string path) { try { File.Delete(path); } catch (IOException) { /* best effort */ } }

    [GeneratedRegex("^[0-9a-f]{32}$")] private static partial Regex KeyPattern();
}
