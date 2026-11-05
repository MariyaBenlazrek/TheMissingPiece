import { userManager } from './auth'

export interface CaseSummary { id: string; title: string; victim: string; date: string; difficulty: string; status: string }
export interface CaseDetail extends CaseSummary {
  description: string
  suspects: { id: string; name: string; occupation: string; relationshipToVictim: string }[]
  locations: { id: string; name: string; description: string }[]
}
export interface UserProfile { id: string; displayName: string; email: string; role: string; prefersDarkMode: boolean }

export class ApiError extends Error {
  status: number
  constructor(status: number, message: string) { super(message); this.status = status }
}

async function call<T>(base: string, path: string, init: RequestInit = {}): Promise<T> {
  const user = await userManager.getUser()
  if (!user || user.expired) { await userManager.signinRedirect(); throw new ApiError(401, 'Redirecting to sign in') }
  const res = await fetch(`${base}${path}`, {
    ...init,
    headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${user.access_token}`, ...init.headers },
  })
  if (res.status === 401) { await userManager.signinRedirect(); throw new ApiError(401, 'Session expired') }
  if (!res.ok) {
    const problem = await res.json().catch(() => null)
    const message = res.status === 403 ? 'You are not allowed to do that.'
      : res.status === 404 ? 'Not found.'
      : problem?.detail ?? problem?.title ?? `Request failed (${res.status})`
    throw new ApiError(res.status, message)
  }
  return res.json()
}

// In dev the Vite proxy owns the ports. A production build calls each API directly.
const root = (configured: string | undefined, port: number) =>
  import.meta.env.DEV ? '' : (configured || `http://localhost:${port}`)

const CASE = root(import.meta.env.VITE_CASE_API, 5002)
const IDENTITY = root(import.meta.env.VITE_IDENTITY_API, 5001)
const INVESTIGATION = root(import.meta.env.VITE_INVESTIGATION_API, 5003)
const EVIDENCE = root(import.meta.env.VITE_EVIDENCE_API, 5004)
const INTERVIEW = root(import.meta.env.VITE_INTERVIEW_API, 5005)
const PROGRESS = root(import.meta.env.VITE_PROGRESS_API, 5006)

export interface Investigation {
  investigationId: string
  userId: string
  caseId: string
  status: string
  notes: string
  discoveredEvidence: { discoveryId: string; evidenceId: string; discoveredAt: string }[]
}
export interface EvidenceItem {
  evidenceId: string
  caseId: string
  name: string
  description: string
  locationFound: string
  isImportant: boolean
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
  status: number | string
}

export const listCases = () => call<CaseSummary[]>(CASE, '/api/cases')
export const getCase = (id: string) => call<CaseDetail>(CASE, `/api/cases/${id}`)
export const getMe = () => call<UserProfile>(IDENTITY, '/api/users/me')
export const saveMe = (displayName: string, email: string) =>
  call<UserProfile>(IDENTITY, '/api/users/me', { method: 'PUT', body: JSON.stringify({ displayName, email }) })

export const listInvestigations = () => call<Investigation[]>(INVESTIGATION, '/api/investigations')
export const getInvestigation = (id: string) => call<Investigation>(INVESTIGATION, `/api/investigations/${id}`)
export const createInvestigation = (caseId: string) =>
  call<Investigation>(INVESTIGATION, '/api/investigations', { method: 'POST', body: JSON.stringify({ caseId }) })

export const listEvidence = (caseId: string) => call<EvidenceItem[]>(EVIDENCE, `/api/evidence/case/${caseId}`)

export const listInterviews = (investigationId: string) =>
  call<Interview[]>(INTERVIEW, `/api/interviews?investigationId=${investigationId}`)
export const startInterview = (investigationId: string, suspectId: string, suspectName: string) =>
  call<Interview>(INTERVIEW, '/api/interviews', { method: 'POST', body: JSON.stringify({ investigationId, suspectId, suspectName }) })
export const sendInterviewMessage = (id: string, text: string) =>
  call<Interview>(INTERVIEW, `/api/interviews/${id}/messages`, { method: 'POST', body: JSON.stringify({ text }) })
export const completeInterview = (id: string) =>
  call<Interview>(INTERVIEW, `/api/interviews/${id}/complete`, { method: 'POST', body: '{}' })

export async function getScorecard(investigationId: string): Promise<Scorecard | null> {
  try { return await call<Scorecard>(PROGRESS, `/api/progress/${investigationId}`) }
  catch (e) { if (e instanceof ApiError && e.status === 404) return null; throw e }
}
