using IdentityService.Api.Contracts;
using IdentityService.Data.Repositories;
using IdentityService.Domain.Entities;
using IdentityService.Domain.Exceptions;
using IdentityService.Domain.Services;

namespace IdentityService.Api.Services;

public interface IUserAppService
{
    Task<UserResponse?> GetAsync(string id, CancellationToken ct);
    /// <returns>The profile and whether it was newly created.</returns>
    Task<(UserResponse User, bool Created)> UpsertAsync(string subject, UpsertProfileRequest r, CancellationToken ct);
    Task<UserResponse?> SetPreferencesAsync(string subject, UpdatePreferencesRequest r, CancellationToken ct);
    /// <returns>Null when the user has no profile yet. Invalid images throw DomainException and change nothing.</returns>
    Task<UserResponse?> SetPictureAsync(string subject, byte[] data, string? contentType, CancellationToken ct);
    /// <returns>Null when the user has no picture. The caller owns and disposes the stream.</returns>
    Task<(Stream Content, string ContentType)?> OpenPictureAsync(string userId, CancellationToken ct);
}

/// <summary>The picture store failed; the message is safe to show, the cause is only logged.</summary>
public class StorageUnavailableException(Exception inner) : Exception("Picture storage is unavailable. Try again later.", inner);

public class UserAppService(IUserRepository repo, IProfilePictureStore pictures, ILogger<UserAppService> log) : IUserAppService
{
    public async Task<UserResponse?> GetAsync(string id, CancellationToken ct) =>
        await repo.GetAsync(id, ct) is { } u ? ToResponse(u) : null;

    public async Task<(UserResponse, bool)> UpsertAsync(string subject, UpsertProfileRequest r, CancellationToken ct)
    {
        if (await repo.EmailTakenAsync(r.Email, subject, ct)) throw new DomainException("email is already in use.");
        var user = await repo.GetAsync(subject, ct);
        var created = user is null;
        if (created) { user = new UserProfile(subject, r.DisplayName, r.Email); await repo.AddAsync(user, ct); }
        else user!.Update(r.DisplayName, r.Email);
        await repo.SaveAsync(ct);
        return (ToResponse(user!), created);
    }

    public async Task<UserResponse?> SetPreferencesAsync(string subject, UpdatePreferencesRequest r, CancellationToken ct)
    {
        var user = await repo.GetAsync(subject, ct);
        if (user is null) return null;
        user.SetPreferences(r.PrefersDarkMode);
        await repo.SaveAsync(ct);
        return ToResponse(user);
    }

    public async Task<UserResponse?> SetPictureAsync(string subject, byte[] data, string? contentType, CancellationToken ct)
    {
        var user = await repo.GetAsync(subject, ct);
        if (user is null) return null;
        var format = ProfilePictureRules.Validate(data, contentType); // before any write, so a bad upload changes nothing

        string key;
        try { key = await pictures.SaveAsync(data, ct); }
        catch (Exception ex) when (ex is IOException or ArgumentException) { throw Unavailable(ex); }

        if (!IsStorageKey(key))
            throw Unavailable(new InvalidOperationException("Picture storage returned an unusable key."));

        string? previous;
        try
        {
            previous = user.SetPicture(key, format);
            await repo.SaveAsync(ct);
        }
        catch
        {
            await pictures.DeleteAsync(key, CancellationToken.None); // do not orphan the new file
            throw;
        }

        if (previous is not null) await pictures.DeleteAsync(previous, ct);
        return ToResponse(user);
    }

    public async Task<(Stream, string)?> OpenPictureAsync(string userId, CancellationToken ct)
    {
        var user = await repo.GetAsync(userId, ct);
        if (user?.PictureKey is null) return null;
        try
        {
            var stream = await pictures.OpenReadAsync(user.PictureKey, ct);
            return stream is null ? null : (stream, user.PictureContentType!);
        }
        catch (Exception ex) when (ex is IOException or ArgumentException) { throw Unavailable(ex); }
    }

    private static bool IsStorageKey(string key) =>
        key.Length == 32 && key.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');

    private StorageUnavailableException Unavailable(Exception ex)
    {
        log.LogError(ex, "Profile picture storage failed");
        return new StorageUnavailableException(ex);
    }

    private static UserResponse ToResponse(UserProfile u) =>
        new(u.Id, u.DisplayName, u.Email, u.Role.ToString(), u.PrefersDarkMode, u.PictureKey is not null, u.PictureUpdatedAt);
}
