using IdentityService.Api.Contracts;
using IdentityService.Data.Repositories;
using IdentityService.Domain.Entities;
using IdentityService.Domain.Exceptions;

namespace IdentityService.Api.Services;

public interface IUserAppService
{
    Task<UserResponse?> GetAsync(string id, CancellationToken ct);
    /// <returns>The profile and whether it was newly created.</returns>
    Task<(UserResponse User, bool Created)> UpsertAsync(string subject, UpsertProfileRequest r, CancellationToken ct);
    Task<UserResponse?> SetPreferencesAsync(string subject, UpdatePreferencesRequest r, CancellationToken ct);
}

public class UserAppService(IUserRepository repo) : IUserAppService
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

    private static UserResponse ToResponse(UserProfile u) => new(u.Id, u.DisplayName, u.Email, u.Role.ToString(), u.PrefersDarkMode);
}
