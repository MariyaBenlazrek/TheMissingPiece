// Client DTO matching EvidenceService.Api EvidenceResponse.
export interface Evidence {
  evidenceId: string
  caseId: string
  name: string
  description: string
  locationFound: string
  isImportant: boolean
}
