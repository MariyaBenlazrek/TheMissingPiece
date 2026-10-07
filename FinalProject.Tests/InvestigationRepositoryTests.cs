using FinalProject.Repositories;
using Xunit;

namespace FinalProject.Tests
{
    public class InvestigationRepositoryTests
    {
        private static readonly Guid SeededInvestigationId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        private static readonly Guid UnknownInvestigationId = Guid.Parse("00000000-0000-0000-0000-000000000099");

        [Fact]
        public async Task GetByIdAsyncFindsOnlyTheSeededInvestigation()
        {
            var repository = new InMemoryInvestigationRepository();

            var seededInvestigation = await repository.GetByIdAsync(SeededInvestigationId);
            var unknownInvestigation = await repository.GetByIdAsync(UnknownInvestigationId);

            Assert.NotNull(seededInvestigation);
            Assert.Equal(SeededInvestigationId, seededInvestigation.InvestigationId);
            Assert.Null(unknownInvestigation);
        }
    }
}
