import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { listCluesByCase } from '../api/clues'
import { ApiError } from '../api/http'
import { EmptyState, ErrorState, LoadingState } from '../components/StateViews'
import type { Clue } from '../types/clues'

// Format check only. The API decides whether the case exists.
const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

type LoadState =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'empty' }
  | { status: 'success'; items: Clue[] }
  | { status: 'error'; message: string }

function describeError(error: unknown): string {
  if (error instanceof ApiError) {
    if (error.status === 401 || error.status === 403) {
      return 'Missing or invalid token. Check that VITE_DEV_TOKEN is set to a valid token with an evidence scope (evidence.read or evidence.write).'
    }
    const label = error.message && error.message !== 'Request failed' ? error.message : `HTTP ${error.status}`
    return error.detail ? `${label}: ${error.detail}` : `${label} (HTTP ${error.status})`
  }
  return error instanceof Error ? error.message : 'Something went wrong.'
}

export function CluesByCaseScreen() {
  const [caseId, setCaseId] = useState('')
  const [caseIdError, setCaseIdError] = useState<string | undefined>()
  const [state, setState] = useState<LoadState>({ status: 'idle' })

  async function load(id: string) {
    setState({ status: 'loading' })
    try {
      const items = await listCluesByCase(id)
      setState(items.length === 0 ? { status: 'empty' } : { status: 'success', items })
    } catch (error: unknown) {
      setState({ status: 'error', message: describeError(error) })
    }
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const id = caseId.trim()
    if (id === '') {
      setCaseIdError('Case ID is required.')
      return
    }
    if (!GUID_PATTERN.test(id)) {
      setCaseIdError('Case ID must be a GUID.')
      return
    }
    setCaseIdError(undefined)
    void load(id)
  }

  const isLoading = state.status === 'loading'

  return (
    <section aria-labelledby="clues-heading">
      <div className="section-header">
        <h2 id="clues-heading">Clues by case</h2>
        <Link to="/">My investigations</Link>
      </div>

      <form className="form" onSubmit={handleSubmit} noValidate>
        <label htmlFor="clues-case-id">Case ID</label>
        <input
          id="clues-case-id"
          name="caseId"
          type="text"
          value={caseId}
          onChange={(event) => setCaseId(event.target.value)}
          aria-invalid={caseIdError !== undefined}
          aria-describedby={caseIdError ? 'clues-case-id-error' : undefined}
          disabled={isLoading}
          autoComplete="off"
        />
        {caseIdError && (
          <p id="clues-case-id-error" className="field-error" role="alert">
            {caseIdError}
          </p>
        )}
        <button type="submit" disabled={isLoading}>
          {isLoading ? 'Loading...' : 'Load'}
        </button>
      </form>

      {state.status === 'idle' && <EmptyState message="Enter a case ID and select Load to see its clues." />}

      {state.status === 'loading' && <LoadingState message="Loading clues..." />}

      {state.status === 'empty' && <EmptyState message="No clues exist for this case." />}

      {state.status === 'error' && <ErrorState message={state.message} onRetry={() => void load(caseId.trim())} />}

      {state.status === 'success' && (
        <table>
          <thead>
            <tr>
              <th scope="col">Clue ID</th>
              <th scope="col">Case ID</th>
              <th scope="col">Name</th>
              <th scope="col">Description</th>
              <th scope="col">Required evidence ID</th>
            </tr>
          </thead>
          <tbody>
            {state.items.map((item) => (
              <tr key={item.clueId}>
                <td>{item.clueId}</td>
                <td>{item.caseId}</td>
                <td>{item.name}</td>
                <td>{item.description}</td>
                <td>{item.requiredEvidenceId ?? '—'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  )
}
