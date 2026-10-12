using FinalProject.Models;

namespace FinalProject.Repositories
{
    public class InMemoryInvestigationRepository : IInvestigationRepository
    {
        private readonly List<Investigation> investigations = new()
        {
            new Investigation
            {
                InvestigationId = Guid.Parse("00000000-0000-0000-0000-000000000001"),
                UserId = Guid.Parse("00000000-0000-0000-0000-000000000002"),
                CaseId = Guid.Parse("00000000-0000-0000-0000-000000000003"),
                StartedAt = DateTime.UtcNow
            }
        };

        public Task<Investigation?> GetByIdAsync(Guid investigationId)
        {
            return Task.FromResult(investigations.FirstOrDefault(investigation => investigation.InvestigationId == investigationId));
        }

        public Task<IEnumerable<Investigation>> GetByUserIdAsync(Guid userId)
        {
            return Task.FromResult<IEnumerable<Investigation>>(investigations.Where(investigation => investigation.UserId == userId).ToList());
        }

        public Task<Investigation?> GetByUserAndCaseAsync(Guid userId, Guid caseId)
        {
            return Task.FromResult(investigations.FirstOrDefault(investigation => investigation.UserId == userId && investigation.CaseId == caseId));
        }
    }
}
