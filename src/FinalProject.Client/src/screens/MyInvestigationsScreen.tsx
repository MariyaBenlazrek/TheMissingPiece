import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { ApiError } from '../api/http'
import { listMyInvestigations } from '../api/investigations'
import { EmptyState, ErrorState, LoadingState } from '../components/StateViews'
import type { Investigation } from '../types/investigations'

type LoadState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'success'; items: Investigation[] }

function describeError(error: unknown): string {
  if (error instanceof ApiError) {
    if (error.status === 401 || error.status === 403) {
      return 'Not authorized. Check that VITE_DEV_TOKEN in .env is set to a valid token with the investigations.read scope.'
    }
    return error.detail ?? `${error.message} (HTTP ${error.status})`
  }
  return error instanceof Error ? error.message : 'Something went wrong.'
}

export function MyInvestigationsScreen() {
  const [state, setState] = useState<LoadState>({ status: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()

    listMyInvestigations(controller.signal)
      .then((items) => setState({ status: 'success', items }))
      .catch((error: unknown) => {
        if (controller.signal.aborted) {
          return
        }
        setState({ status: 'error', message: describeError(error) })
      })

    return () => controller.abort()
  }, [reloadKey])

  const retry = useCallback(() => {
    setState({ status: 'loading' })
    setReloadKey((key) => key + 1)
  }, [])

  return (
    <section aria-labelledby="my-investigations-heading">
      <div className="section-header">
        <h2 id="my-investigations-heading">My investigations</h2>
        <div>
          <Link to="/evidence">Evidence by case</Link>{' '}
          <Link to="/clues">Clues by case</Link>{' '}
          <Link to="/investigations/new">New investigation</Link>
        </div>
      </div>

      {state.status === 'loading' && <LoadingState message="Loading your investigations..." />}

      {state.status === 'error' && <ErrorState message={state.message} onRetry={retry} />}

      {state.status === 'success' && state.items.length === 0 && (
        <EmptyState message="You have no investigations yet." />
      )}

      {state.status === 'success' && state.items.length > 0 && (
        <table>
          <thead>
            <tr>
              <th scope="col">Investigation</th>
              <th scope="col">Case</th>
              <th scope="col">Status</th>
              <th scope="col">Started</th>
              <th scope="col">Evidence found</th>
            </tr>
          </thead>
          <tbody>
            {state.items.map((investigation) => (
              <tr key={investigation.investigationId}>
                <td>
                  <Link to={`/investigations/${investigation.investigationId}`}>
                    {investigation.investigationId}
                  </Link>
                </td>
                <td>{investigation.caseId}</td>
                <td>{investigation.status}</td>
                <td>{new Date(investigation.startedAt).toLocaleString()}</td>
                <td>{investigation.discoveredEvidence.length}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  )
}
