// Investigation API contracts
export interface Investigation {
  investigationId: string
  caseId: string
  userId: string
  notes: string
  status: 'NotStarted' | 'InProgress' | 'Complete'
  accusedSuspectId?: string
  accusedMotive?: string
  accusationSubmittedAt?: string
  version: number
}

export interface CreateInvestigationRequest {
  caseId: string
}

export interface UpdateInvestigationRequest {
  notes: string
  status: string
}

export interface SubmitAccusationRequest {
  suspectId: string
  motive: string
}

// Evidence API contracts
export interface Evidence {
  evidenceId: string
  caseId: string
  name: string
  description: string
  locationFound: string
  isImportant: boolean
}

export interface Clue {
  clueId: string
  caseId: string
  name: string
  description: string
  requiredEvidenceId?: string
}

export interface DiscoveredEvidence {
  discoveryId: string
  investigationId: string
  evidenceId: string
  discoveredAt: string
}

export interface CreateEvidenceRequest {
  caseId: string
  name: string
  description: string
  locationFound: string
  isImportant: boolean
}

export interface CreateClueRequest {
  caseId: string
  name: string
  description: string
  requiredEvidenceId?: string
}

export interface RecordEvidenceDiscoveryRequest {
  investigationId: string
  evidenceId: string
}
