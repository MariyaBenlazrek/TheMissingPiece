using IdentityService.Data.Context;
using IdentityService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Data.Repositories;

public interface IUserRepository
{
    Task<UserProfile?> GetAsync(string id, CancellationToken ct = default);
    Task<bool> EmailTakenAsync(string email, string exceptId, CancellationToken ct = default);
    Task AddAsync(UserProfile u, CancellationToken ct = default);
    Task SaveAsync(CancellationToken ct = default);
}

public class UserRepository(IdentityDbContext db) : IUserRepository
{
    // Tracked: the app service mutates then saves.
    public Task<UserProfile?> GetAsync(string id, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<bool> EmailTakenAsync(string email, string exceptId, CancellationToken ct = default) =>
        db.Users.AsNoTracking().AnyAsync(u => u.Email == email.Trim() && u.Id != exceptId, ct);

    public async Task AddAsync(UserProfile u, CancellationToken ct = default) => await db.Users.AddAsync(u, ct);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
