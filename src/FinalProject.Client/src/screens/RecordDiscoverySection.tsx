import { useState, type FormEvent } from 'react'
import { createDiscovery } from '../api/discoveries'
import { ApiError } from '../api/http'
import type { Discovery } from '../types/discoveries'
import type { Investigation } from '../types/investigations'

// Format check only. The API decides whether the evidence exists and whether it was already recorded.
const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

type SubmitState =
  | { status: 'idle' }
  | { status: 'submitting' }
  | { status: 'success'; message: string }
  | { status: 'error'; message: string }

function describeError(error: unknown): string {
  if (error instanceof ApiError) {
    if (error.status === 401 || error.status === 403) {
      return 'Missing or invalid token. Check that VITE_DEV_TOKEN in .env is set to a valid token with an evidence scope (evidence.write).'
    }
    if (error.status === 404) {
      return 'Evidence or investigation not found.'
    }
    if (error.status === 409) {
      return error.detail ? error.detail : 'This evidence was already recorded for this investigation.'
    }
    const label = error.message && error.message !== 'Request failed' ? error.message : `HTTP ${error.status}`
    return error.detail ? `${label}: ${error.detail}` : `${label} (HTTP ${error.status})`
  }
  return error instanceof Error ? error.message : 'Something went wrong.'
}

interface RecordDiscoverySectionProps {
  investigation: Investigation
  onRecorded: (discovery: Discovery) => void
}

export function RecordDiscoverySection({ investigation, onRecorded }: RecordDiscoverySectionProps) {
  const [evidenceId, setEvidenceId] = useState('')
  const [evidenceIdError, setEvidenceIdError] = useState<string | undefined>()
  const [submit, setSubmit] = useState<SubmitState>({ status: 'idle' })

  const isSubmitting = submit.status === 'submitting'

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    const id = evidenceId.trim()
    if (id === '') {
      setEvidenceIdError('Evidence ID is required.')
      return
    }
    if (!GUID_PATTERN.test(id)) {
      setEvidenceIdError('Evidence ID must be a GUID.')
      return
    }
    setEvidenceIdError(undefined)

    setSubmit({ status: 'submitting' })
    try {
      const discovery = await createDiscovery({
        investigationId: investigation.investigationId,
        evidenceId: id,
      })
      onRecorded(discovery)
      setEvidenceId('')
      setSubmit({ status: 'success', message: 'Discovery recorded.' })
    } catch (error: unknown) {
      setSubmit({ status: 'error', message: describeError(error) })
    }
  }

  return (
    <section className="discovery" aria-labelledby="discovery-heading">
      <form className="form" onSubmit={handleSubmit} noValidate>
        <h3 id="discovery-heading">Record discovery</h3>

        <label htmlFor="discovery-evidence">Evidence ID</label>
        <input
          id="discovery-evidence"
          name="evidenceId"
          type="text"
          value={evidenceId}
          onChange={(event) => setEvidenceId(event.target.value)}
          aria-invalid={evidenceIdError !== undefined}
          aria-describedby={evidenceIdError ? 'discovery-evidence-error' : undefined}
          disabled={isSubmitting}
          autoComplete="off"
        />
        {evidenceIdError && (
          <p id="discovery-evidence-error" className="field-error" role="alert">
            {evidenceIdError}
          </p>
        )}

        <button type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Recording...' : 'Record discovery'}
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
