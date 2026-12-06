import { setting } from './config'
import { beginSignIn, userManager } from './auth'

export interface CaseSummary { id: string; title: string; victim: string; date: string; difficulty: string; status: string }
export interface CaseDetail extends CaseSummary {
  description: string
  suspects: { id: string; name: string; occupation: string; relationshipToVictim: string }[]
  locations: { id: string; name: string; description: string }[]
}
export interface UserProfile {
  id: string; displayName: string; email: string; role: string; prefersDarkMode: boolean
  hasPicture: boolean; pictureUpdatedAt: string | null
}

export class ApiError extends Error {
  status: number
  constructor(status: number, message: string) { super(message); this.status = status }
}

async function request(base: string, path: string, init: RequestInit = {}, signInOnAuth = true): Promise<Response> {
  const user = await userManager.getUser()
  if (!user || user.expired) {
    await userManager.removeUser()
    if (signInOnAuth) await beginSignIn()
    throw new ApiError(401, 'Redirecting to sign in')
  }
  const res = await fetch(`${base}${path}`, {
    ...init,
    headers: { Authorization: `Bearer ${user.access_token}`, ...init.headers },
  })
  if (res.status === 401) {
    await userManager.removeUser()
    const problem = await res.json().catch(() => null)
    throw new ApiError(401, problem?.detail ?? 'Session expired')
  }
  if (!res.ok) {
    const problem = await res.json().catch(() => null)
    const message = res.status === 403 ? 'You are not allowed to do that.'
      : res.status === 404 ? 'Not found.'
      : res.status === 502 ? (problem?.detail || 'The suspect is unavailable.')
      : problem?.detail ?? problem?.title ?? `Request failed (${res.status})`
    throw new ApiError(res.status, message)
  }
  return res
}

async function call<T>(base: string, path: string, init: RequestInit = {}, signInOnAuth = true): Promise<T> {
  const res = await request(base, path, { ...init, headers: { 'Content-Type': 'application/json', ...init.headers } }, signInOnAuth)
  return res.json()
}

// In dev the Vite proxy owns the ports. A production build calls each API directly.
const root = (configured: string | undefined, port: number) =>
  import.meta.env.DEV ? '' : (configured || `http://localhost:${port}`)

const CASE = root(setting('VITE_CASE_API'), 5002)
const IDENTITY = root(setting('VITE_IDENTITY_API'), 5001)
const INVESTIGATION = root(setting('VITE_INVESTIGATION_API'), 5003)
const EVIDENCE = root(setting('VITE_EVIDENCE_API'), 5004)
const INTERVIEW = root(setting('VITE_INTERVIEW_API'), 5005)
const PROGRESS = root(setting('VITE_PROGRESS_API'), 5006)

export interface Investigation {
  investigationId: string
  userId: string
  caseId: string
  status: string
  notes: string
  accusedSuspectId: string | null
  accusedMotive: string | null
  accusationSubmittedAt: string | null
  discoveredEvidence: { discoveryId: string; evidenceId: string; discoveredAt: string }[]
}
export interface EvidenceItem {
  evidenceId: string
  caseId: string
  name: string
  description: string
  locationFound: string
  isImportant: boolean
  requiredEvidenceIds: string[]
}
export interface Clue {
  clueId: string
  caseId: string
  requiredEvidenceId: string | null
  name: string
  description: string
}
export interface InterviewMessage { id: string; speaker: number | string; text: string; createdAt: string }
export interface Interview {
  id: string
  investigationId: string
  suspectId: string
  suspectName: string
  status: number | string
  messages: InterviewMessage[]
}
export interface Scorecard {
  investigationId: string
  evidenceDiscovered: number
  totalEvidence: number
  suspectsInterviewed: number
  totalSuspects: number
  cluesFound: number
  totalClues: number
  discoveryPercent: number
  finalScorePercent: number | null
  accusedCulprit: string | null
  accusedMotive: string | null
  status: number | string
  attempts?: { number: number; suspectName: string; reason: string; correct: boolean }[]
  revealedCulprit: string | null
}

export const listCases = () => call<CaseSummary[]>(CASE, '/api/cases')
export const getCase = (id: string) => call<CaseDetail>(CASE, `/api/cases/${id}`)
export const getMe = () => call<UserProfile>(IDENTITY, '/api/users/me')
export const saveMe = (displayName: string, email: string) =>
  call<UserProfile>(IDENTITY, '/api/users/me', { method: 'PUT', body: JSON.stringify({ displayName, email }) })

/** The picture is private, so it is fetched with the bearer token and shown through a short-lived blob URL (no token in any URL). */
export async function getPictureUrl(): Promise<string> {
  const res = await request(IDENTITY, '/api/users/me/picture')
  return URL.createObjectURL(await res.blob())
}
export async function uploadPicture(file: File) {
  const body = new FormData()
  body.append('file', file)
  return (await request(IDENTITY, '/api/users/me/picture', { method: 'PUT', body })).json() as Promise<UserProfile>
}

export const listInvestigations = (signInOnAuth = true) =>
  call<Investigation[]>(INVESTIGATION, '/api/investigations', {}, signInOnAuth)
export const getInvestigation = (id: string) => call<Investigation>(INVESTIGATION, `/api/investigations/${id}`)
export const createInvestigation = (caseId: string) =>
  call<Investigation>(INVESTIGATION, '/api/investigations', { method: 'POST', body: JSON.stringify({ caseId }) })
export const saveNotes = (investigationId: string, notes: string) =>
  call<Investigation>(INVESTIGATION, `/api/investigations/${investigationId}`, { method: 'PATCH', body: JSON.stringify({ notes }) })
export const accuseInvestigation = (investigationId: string, suspectId: string, motive: string) =>
  call<Investigation>(INVESTIGATION, `/api/investigations/${investigationId}/accusation`, {
    method: 'POST', body: JSON.stringify({ suspectId, motive }),
  })

export const listEvidence = (caseId: string) => call<EvidenceItem[]>(EVIDENCE, `/api/evidence/case/${caseId}`)
export const listClues = (caseId: string) => call<Clue[]>(EVIDENCE, `/api/clues/case/${caseId}`)
export const recordDiscovery = (investigationId: string, evidenceId: string) =>
  call<unknown>(EVIDENCE, '/api/discoveries', { method: 'POST', body: JSON.stringify({ investigationId, evidenceId }) })

export const listInterviews = (investigationId: string) =>
  call<Interview[]>(INTERVIEW, `/api/interviews?investigationId=${investigationId}`)
export const startInterview = (investigationId: string, suspectId: string, suspectName: string) =>
  call<Interview>(INTERVIEW, '/api/interviews', { method: 'POST', body: JSON.stringify({ investigationId, suspectId, suspectName }) })
export const sendInterviewMessage = (
  id: string, text: string, evidenceNames: string[], occupation?: string, relationship?: string,
) =>
  call<Interview>(INTERVIEW, `/api/interviews/${id}/messages`, {
    method: 'POST', body: JSON.stringify({ text, evidenceNames, suspectOccupation: occupation, suspectRelationship: relationship }),
  })
export const completeInterview = (id: string) =>
  call<Interview>(INTERVIEW, `/api/interviews/${id}/complete`, { method: 'POST', body: '{}' })

export const accuseProgress = (investigationId: string, culprit: string, motive: string) =>
  call<Scorecard>(PROGRESS, `/api/progress/${investigationId}/accusation`, {
    method: 'POST', body: JSON.stringify({ culprit, motive }),
  })

export async function getScorecard(investigationId: string): Promise<Scorecard | null> {
  try { return await call<Scorecard>(PROGRESS, `/api/progress/${investigationId}`, {}, false) }
  catch (e) {
    if (e instanceof ApiError && (e.status === 404 || e.status === 401 || e.status === 403)) return null
    throw e
  }
}
