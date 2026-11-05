import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { ApiError } from '../api/http'
import { createInvestigation } from '../api/investigations'

// Format check only. The API owns whether the case exists or is allowed.
const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

type SubmitState =
  | { status: 'idle' }
  | { status: 'submitting' }
  | { status: 'error'; message: string }

function validateCaseId(value: string): string | null {
  const trimmed = value.trim()
  if (trimmed === '') {
    return 'Case ID is required.'
  }
  if (!GUID_PATTERN.test(trimmed)) {
    return 'Case ID must be a GUID, for example 3fa85f64-5717-4562-b3fc-2c963f66afa6.'
  }
  return null
}

function describeError(error: unknown): string {
  if (error instanceof ApiError) {
    if (error.status === 401 || error.status === 403) {
      return 'Missing or invalid token. Check that VITE_DEV_TOKEN in .env is set to a valid token with the investigations.write scope.'
    }
    const label = error.message && error.message !== 'Request failed' ? error.message : `HTTP ${error.status}`
    return error.detail ? `${label}: ${error.detail}` : label
  }
  return error instanceof Error ? error.message : 'Something went wrong.'
}

export function CreateInvestigationScreen() {
  const navigate = useNavigate()
  const [caseId, setCaseId] = useState('')
  const [fieldError, setFieldError] = useState<string | null>(null)
  const [submit, setSubmit] = useState<SubmitState>({ status: 'idle' })

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    const validation = validateCaseId(caseId)
    setFieldError(validation)
    if (validation) {
      return
    }

    setSubmit({ status: 'submitting' })
    try {
      const investigation = await createInvestigation({ caseId: caseId.trim() })
      navigate(`/investigations/${investigation.investigationId}`)
    } catch (error: unknown) {
      setSubmit({ status: 'error', message: describeError(error) })
    }
  }

  const isSubmitting = submit.status === 'submitting'

  return (
    <section aria-labelledby="create-investigation-heading">
      <p>
        <Link to="/">← My investigations</Link>
      </p>
      <h2 id="create-investigation-heading">New investigation</h2>

      <form className="form" onSubmit={handleSubmit} noValidate>
        <label htmlFor="case-id">Case ID</label>
        <input
          id="case-id"
          name="caseId"
          type="text"
          value={caseId}
          onChange={(event) => {
            setCaseId(event.target.value)
            if (fieldError) {
              setFieldError(null)
            }
          }}
          aria-invalid={fieldError !== null}
          aria-describedby={fieldError ? 'case-id-error' : undefined}
          disabled={isSubmitting}
          autoComplete="off"
        />
        {fieldError && (
          <p id="case-id-error" className="field-error" role="alert">
            {fieldError}
          </p>
        )}

        <button type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Creating...' : 'Create investigation'}
        </button>
      </form>

      {submit.status === 'error' && (
        <div className="state state--error" role="alert">
          {submit.message}
        </div>
      )}
    </section>
  )
}
