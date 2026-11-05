import type { Discovery, RecordDiscoveryRequest } from '../types/discoveries'
import { apiPost } from './http'

// POST /api/discoveries. Returns the created discovery on 201.
export function createDiscovery(request: RecordDiscoveryRequest, signal?: AbortSignal): Promise<Discovery> {
  return apiPost<Discovery>('/api/discoveries', request, signal)
}
