import type { Investigation } from '../types/investigations'
import { apiGet, apiPatch, apiPost } from './http'

export interface CreateInvestigationRequest {
  caseId: string
}

export function createInvestigation(request: CreateInvestigationRequest, signal?: AbortSignal): Promise<Investigation> {
  return apiPost<Investigation>('/api/investigations', request, signal)
}

// The API accepts only "Completed" for status; other values are ignored server-side.
export interface UpdateInvestigationRequest {
  notes?: string
  status?: 'Completed'
}

export function updateInvestigation(
  investigationId: string,
  request: UpdateInvestigationRequest,
  signal?: AbortSignal,
): Promise<Investigation> {
  return apiPatch<Investigation>(`/api/investigations/${encodeURIComponent(investigationId)}`, request, signal)
}

export function listMyInvestigations(signal?: AbortSignal): Promise<Investigation[]> {
  return apiGet<Investigation[]>('/api/investigations', signal)
}

export function getInvestigation(investigationId: string, signal?: AbortSignal): Promise<Investigation> {
  return apiGet<Investigation>(`/api/investigations/${encodeURIComponent(investigationId)}`, signal)
}

export interface SubmitAccusationRequest {
  suspectId: string
  motive: string
}

// Returns the updated InvestigationResponse on 200.
export function submitAccusation(
  investigationId: string,
  request: SubmitAccusationRequest,
  signal?: AbortSignal,
): Promise<Investigation> {
  return apiPost<Investigation>(
    `/api/investigations/${encodeURIComponent(investigationId)}/accusation`,
    request,
    signal,
  )
}
