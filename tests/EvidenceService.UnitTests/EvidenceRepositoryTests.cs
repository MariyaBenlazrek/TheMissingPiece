using EvidenceService.Data.Context;
using EvidenceService.Data.Repositories;
using EvidenceService.Domain.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EvidenceService.UnitTests;

public sealed class EvidenceRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly DbContextOptions<EvidenceDbContext> _options;

    public EvidenceRepositoryTests()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<EvidenceDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = new EvidenceDbContext(_options);
        context.Database.EnsureCreated();
    }

    [Fact]
    public async Task DiscoveryRepository_RejectsDuplicateEvidenceForInvestigation()
    {
        var investigationId = Guid.NewGuid();
        var evidenceId = Guid.NewGuid();

        using var context = new EvidenceDbContext(_options);
        var repository = new DiscoveredEvidenceRepository(context);
        await repository.AddAsync(DiscoveredEvidence.Create(
            investigationId,
            evidenceId,
            DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<EvidenceService.Domain.Exceptions.DuplicateDiscoveryException>(() =>
            repository.AddAsync(DiscoveredEvidence.Create(
                investigationId,
                evidenceId,
                DateTimeOffset.UtcNow)));
    }

    [Fact]
    public async Task DiscoveryRepository_ReturnsOnlyInvestigationDiscoveries()
    {
        var investigationId = Guid.NewGuid();
        using var context = new EvidenceDbContext(_options);
        var repository = new DiscoveredEvidenceRepository(context);
        await repository.AddAsync(DiscoveredEvidence.Create(
            investigationId,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow));
        await repository.AddAsync(DiscoveredEvidence.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow));

        var discoveries = await repository.GetByInvestigationAsync(investigationId);

        Assert.Single(discoveries);
    }

    public void Dispose() => _connection.Dispose();
}
