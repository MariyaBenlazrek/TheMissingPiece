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

const CASE = import.meta.env.VITE_CASE_API
const IDENTITY = import.meta.env.VITE_IDENTITY_API

export const listCases = () => call<CaseSummary[]>(CASE, '/api/cases')
export const getCase = (id: string) => call<CaseDetail>(CASE, `/api/cases/${id}`)
export const getMe = () => call<UserProfile>(IDENTITY, '/api/users/me')
export const saveMe = (displayName: string, email: string) =>
  call<UserProfile>(IDENTITY, '/api/users/me', { method: 'PUT', body: JSON.stringify({ displayName, email }) })
