// Mirrors InvestigationService.Api.Contracts.InvestigationResponse.
export interface DiscoveredEvidenceSummary {
  discoveryId: string
  evidenceId: string
  discoveredAt: string
}


export interface Investigation {
  investigationId: string
  userId: string
  caseId: string
  status: string
  startedAt: string
  completedAt: string | null
  notes: string
  accusedSuspectId: string | null
  accusedMotive: string | null
  accusationSubmittedAt: string | null
  discoveredEvidence: DiscoveredEvidenceSummary[]
}
