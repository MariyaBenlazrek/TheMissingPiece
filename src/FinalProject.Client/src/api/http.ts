// The only module that calls fetch. Screens never call fetch directly.
// Requests are relative (/api/...) and the Vite dev proxy forwards them to the APIs.

const devToken = import.meta.env.VITE_DEV_TOKEN as string | undefined

export class ApiError extends Error {
  readonly status: number
  readonly detail: string | undefined

  constructor(status: number, message: string, detail: string | undefined) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.detail = detail
  }
}

interface ProblemDetails {
  title?: string
  detail?: string
}

function buildHeaders(withJsonBody: boolean): Record<string, string> {
  const headers: Record<string, string> = { Accept: 'application/json' }
  if (withJsonBody) {
    headers['Content-Type'] = 'application/json'
  }
  if (devToken) {
    headers.Authorization = `Bearer ${devToken}`
  }
  return headers
}

export async function apiGet<T>(path: string, signal?: AbortSignal): Promise<T> {
  const response = await fetch(path, { headers: buildHeaders(false), signal })
  if (!response.ok) {
    throw await toApiError(response)
  }

  return (await response.json()) as T
}

async function sendJson<T>(
  method: 'POST' | 'PATCH',
  path: string,
  body: unknown,
  signal?: AbortSignal,
): Promise<T> {
  const response = await fetch(path, {
    method,
    headers: buildHeaders(true),
    body: JSON.stringify(body),
    signal,
  })
  if (!response.ok) {
    throw await toApiError(response)
  }

  // Tolerate an empty success body (for example 204) as well as a JSON body.
  const text = await response.text()
  return (text ? JSON.parse(text) : undefined) as T
}

export function apiPost<T>(path: string, body: unknown, signal?: AbortSignal): Promise<T> {
  return sendJson<T>('POST', path, body, signal)
}

export function apiPatch<T>(path: string, body: unknown, signal?: AbortSignal): Promise<T> {
  return sendJson<T>('PATCH', path, body, signal)
}

async function toApiError(response: Response): Promise<ApiError> {
  let title = response.statusText || 'Request failed'
  let detail: string | undefined

  try {
    const problem = (await response.json()) as ProblemDetails
    title = problem.title ?? title
    detail = problem.detail
  } catch {
    // The response had no JSON body; keep the status text.
  }

  return new ApiError(response.status, title, detail)
}
