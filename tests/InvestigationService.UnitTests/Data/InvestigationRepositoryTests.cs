using InvestigationService.Data.Context;
using InvestigationService.Data.Repositories;
using InvestigationService.Domain.Entities;
using InvestigationService.Domain.Exceptions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InvestigationService.UnitTests.Data;

public sealed class InvestigationRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<InvestigationDbContext> _options;

    public InvestigationRepositoryTests()
    {
        // One open connection = one in-memory database shared by every context in the test.
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<InvestigationDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var ctx = new InvestigationDbContext(_options);
        ctx.Database.EnsureCreated();   // tables, unique index, Version token
    }

    private InvestigationDbContext NewContext() => new(_options);

    public void Dispose() => _connection.Dispose();

    [Fact]
    public async Task AddAsync_ThrowsDuplicateInvestigationException_WhenUserAndCaseExist()
    {
        using var context = NewContext();
        var repo = new InvestigationRepository(context);

        var userId = Guid.NewGuid().ToString();
        var caseId = Guid.NewGuid();

        await repo.AddAsync(Investigation.Create(userId, caseId));

        await Assert.ThrowsAsync<DuplicateInvestigationException>(
            () => repo.AddAsync(Investigation.Create(userId, caseId)));
    }

    [Fact]
    public async Task AddAsync_Succeeds_ForDifferentUsersAndSameCase()
    {
        using var context = NewContext();
        var repo = new InvestigationRepository(context);

        var caseId = Guid.NewGuid();
        var inv1 = Investigation.Create(Guid.NewGuid().ToString(), caseId);
        var inv2 = Investigation.Create(Guid.NewGuid().ToString(), caseId);

        await repo.AddAsync(inv1);
        await repo.AddAsync(inv2);

        var list = await repo.GetByUserIdAsync(inv1.UserId);
        Assert.Single(list);
    }

    [Fact]
    public async Task UpdateAsync_ThrowsConcurrencyConflictException_OnConcurrencyConflict()
    {
        using var context1 = NewContext();
        using var context2 = NewContext();
        var repo1 = new InvestigationRepository(context1);
        var repo2 = new InvestigationRepository(context2);

        var investigation = Investigation.Create(Guid.NewGuid().ToString(), Guid.NewGuid());
        await repo1.AddAsync(investigation);

        // Second "request" loads the same row and accuses first.
        var other = await repo2.GetByIdAsync(investigation.InvestigationId);
        Assert.NotNull(other);
        other.SubmitAccusation(Guid.NewGuid(), "Motive 1", DateTimeOffset.UtcNow);
        await repo2.UpdateAsync(other);

        // First context still holds the old Version, so its update must fail.
        investigation.SubmitAccusation(Guid.NewGuid(), "Motive 2", DateTimeOffset.UtcNow);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(
            () => repo1.UpdateAsync(investigation));
    }
}