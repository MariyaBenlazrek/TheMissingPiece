// Mirrors EvidenceService.Api.Contracts.RecordEvidenceDiscoveryRequest.
export interface RecordDiscoveryRequest {
  investigationId: string
  evidenceId: string
}

// Mirrors EvidenceService.Api.Contracts.DiscoveredEvidenceResponse.
export interface Discovery {
  discoveryId: string
  investigationId: string
  evidenceId: string
  discoveredAt: string
}
