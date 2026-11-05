import { useState, type FormEvent } from 'react'
import { ApiError } from '../api/http'
import { updateInvestigation, type UpdateInvestigationRequest } from '../api/investigations'
import type { Investigation } from '../types/investigations'

const COMPLETED = 'Completed'

type SaveState =
  | { status: 'idle' }
  | { status: 'submitting' }
  | { status: 'success'; message: string }
  | { status: 'error'; message: string }

function describeError(error: unknown): string {
  if (error instanceof ApiError) {
    if (error.status === 401 || error.status === 403) {
      return 'Missing or invalid token. Check that VITE_DEV_TOKEN in .env is set to a valid token with the investigations.write scope.'
    }
    if (error.status === 404) {
      return 'Investigation not found.'
    }
    const label = error.message && error.message !== 'Request failed' ? error.message : `HTTP ${error.status}`
    return error.detail ? `${label}: ${error.detail}` : label
  }
  return error instanceof Error ? error.message : 'Something went wrong.'
}

interface InvestigationEditFormProps {
  investigation: Investigation
  onSaved: (updated: Investigation) => void
}

export function InvestigationEditForm({ investigation, onSaved }: InvestigationEditFormProps) {
  const [notes, setNotes] = useState(investigation.notes)
  // '' means keep the current status.
  const [statusChoice, setStatusChoice] = useState('')
  const [save, setSave] = useState<SaveState>({ status: 'idle' })

  const notesChanged = notes !== investigation.notes
  const statusChanged = statusChoice === COMPLETED && investigation.status !== COMPLETED
  const hasChanges = notesChanged || statusChanged
  const isSubmitting = save.status === 'submitting'

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!hasChanges) {
      return
    }

    // Send only the fields the user changed.
    const request: UpdateInvestigationRequest = {}
    if (notesChanged) {
      request.notes = notes
    }
    if (statusChanged) {
      request.status = COMPLETED
    }

    setSave({ status: 'submitting' })
    try {
      const updated = await updateInvestigation(investigation.investigationId, request)
      onSaved(updated)
      setNotes(updated.notes)
      setStatusChoice('')
      setSave({ status: 'success', message: 'Investigation updated.' })
    } catch (error: unknown) {
      setSave({ status: 'error', message: describeError(error) })
    }
  }

  return (
    <form className="form" onSubmit={handleSubmit} noValidate aria-labelledby="edit-investigation-heading">
      <h3 id="edit-investigation-heading">Edit investigation</h3>

      <label htmlFor="edit-notes">Notes</label>
      <textarea
        id="edit-notes"
        name="notes"
        rows={4}
        value={notes}
        onChange={(event) => setNotes(event.target.value)}
        disabled={isSubmitting}
      />

      <label htmlFor="edit-status">Status</label>
      <select
        id="edit-status"
        name="status"
        value={statusChoice}
        onChange={(event) => setStatusChoice(event.target.value)}
        disabled={isSubmitting}
      >
        <option value="">Keep current ({investigation.status})</option>
        <option value={COMPLETED}>{COMPLETED}</option>
      </select>

      <button type="submit" disabled={isSubmitting || !hasChanges}>
        {isSubmitting ? 'Saving...' : 'Save changes'}
      </button>

      {save.status === 'success' && (
        <p className="form-success" role="status">
          {save.message}
        </p>
      )}
      {save.status === 'error' && (
        <div className="state state--error" role="alert">
          {save.message}
        </div>
      )}
    </form>
  )
}
