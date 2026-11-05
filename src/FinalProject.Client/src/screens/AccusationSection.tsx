import { useState, type FormEvent } from 'react'
import { ApiError } from '../api/http'
import { submitAccusation } from '../api/investigations'
import type { Investigation } from '../types/investigations'

// Format checks only. The API decides whether the suspect exists and whether the accusation is allowed.
const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
const MOTIVE_MIN = 3
const MOTIVE_MAX = 500

type SubmitState =
  | { status: 'idle' }
  | { status: 'submitting' }
  | { status: 'success'; message: string }
  | { status: 'error'; message: string }

interface FieldErrors {
  suspectId?: string
  motive?: string
}

function validate(suspectId: string, motive: string): FieldErrors {
  const errors: FieldErrors = {}
  const suspect = suspectId.trim()
  if (suspect === '') {
    errors.suspectId = 'Suspect ID is required.'
  } else if (!GUID_PATTERN.test(suspect)) {
    errors.suspectId = 'Suspect ID must be a GUID.'
  }

  const trimmedMotive = motive.trim()
  if (trimmedMotive === '') {
    errors.motive = 'Motive is required.'
  } else if (trimmedMotive.length < MOTIVE_MIN || trimmedMotive.length > MOTIVE_MAX) {
    errors.motive = `Motive must be between ${MOTIVE_MIN} and ${MOTIVE_MAX} characters.`
  }
  return errors
}

function describeError(error: unknown): string {
  if (error instanceof ApiError) {
    if (error.status === 401 || error.status === 403) {
      return 'Missing or invalid token. Check that VITE_DEV_TOKEN in .env is set to a valid token with the investigations.write scope.'
    }
    if (error.status === 404) {
      return 'Investigation not found.'
    }
    if (error.status === 409) {
      return error.detail
        ? `An accusation cannot be submitted: ${error.detail}`
        : 'An accusation was already submitted for this investigation.'
    }
    const label = error.message && error.message !== 'Request failed' ? error.message : `HTTP ${error.status}`
    return error.detail ? `${label}: ${error.detail}` : label
  }
  return error instanceof Error ? error.message : 'Something went wrong.'
}

function formatDate(value: string | null): string {
  return value ? new Date(value).toLocaleString() : '—'
}

interface AccusationSectionProps {
  investigation: Investigation
  onSubmitted: (updated: Investigation) => void
}

export function AccusationSection({ investigation, onSubmitted }: AccusationSectionProps) {
  const [suspectId, setSuspectId] = useState('')
  const [motive, setMotive] = useState('')
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({})
  const [submit, setSubmit] = useState<SubmitState>({ status: 'idle' })

  const isSubmitting = submit.status === 'submitting'

  // Once an accusation exists, show it read-only.
  if (investigation.accusedSuspectId) {
    return (
      <section className="accusation" aria-labelledby="accusation-heading">
        <h3 id="accusation-heading">Accusation</h3>
        <dl className="details">
          <dt>Suspect</dt>
          <dd>{investigation.accusedSuspectId}</dd>
          <dt>Motive</dt>
          <dd>{investigation.accusedMotive ?? '—'}</dd>
          <dt>Submitted</dt>
          <dd>{formatDate(investigation.accusationSubmittedAt)}</dd>
        </dl>
      </section>
    )
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    const errors = validate(suspectId, motive)
    setFieldErrors(errors)
    if (errors.suspectId || errors.motive) {
      return
    }

    setSubmit({ status: 'submitting' })
    try {
      const updated = await submitAccusation(investigation.investigationId, {
        suspectId: suspectId.trim(),
        motive: motive.trim(),
      })
      onSubmitted(updated)
      setSubmit({ status: 'success', message: 'Accusation submitted.' })
    } catch (error: unknown) {
      setSubmit({ status: 'error', message: describeError(error) })
    }
  }

  return (
    <section className="accusation" aria-labelledby="accusation-heading">
      <form className="form" onSubmit={handleSubmit} noValidate>
        <h3 id="accusation-heading">Submit accusation</h3>
        <p className="form-hint">Submitting an accusation completes this investigation and cannot be undone.</p>

        <label htmlFor="accuse-suspect">Suspect ID</label>
        <input
          id="accuse-suspect"
          name="suspectId"
          type="text"
          value={suspectId}
          onChange={(event) => setSuspectId(event.target.value)}
          aria-invalid={fieldErrors.suspectId !== undefined}
          aria-describedby={fieldErrors.suspectId ? 'accuse-suspect-error' : undefined}
          disabled={isSubmitting}
          autoComplete="off"
        />
        {fieldErrors.suspectId && (
          <p id="accuse-suspect-error" className="field-error" role="alert">
            {fieldErrors.suspectId}
          </p>
        )}

        <label htmlFor="accuse-motive">Motive</label>
        <textarea
          id="accuse-motive"
          name="motive"
          rows={3}
          value={motive}
          onChange={(event) => setMotive(event.target.value)}
          aria-invalid={fieldErrors.motive !== undefined}
          aria-describedby={fieldErrors.motive ? 'accuse-motive-error' : undefined}
          disabled={isSubmitting}
        />
        {fieldErrors.motive && (
          <p id="accuse-motive-error" className="field-error" role="alert">
            {fieldErrors.motive}
          </p>
        )}

        <button type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Submitting...' : 'Submit accusation'}
        </button>

        {submit.status === 'success' && (
          <p className="form-success" role="status">
            {submit.message}
          </p>
        )}
        {submit.status === 'error' && (
          <div className="state state--error" role="alert">
            {submit.message}
          </div>
        )}
      </form>
    </section>
  )
}
