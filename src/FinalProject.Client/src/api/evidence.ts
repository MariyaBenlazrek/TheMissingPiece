import type { Evidence } from '../types/evidence'
import { apiGet } from './http'

export function listEvidenceByCase(caseId: string, signal?: AbortSignal): Promise<Evidence[]> {
  return apiGet<Evidence[]>(`/api/evidence/case/${encodeURIComponent(caseId)}`, signal)
}
