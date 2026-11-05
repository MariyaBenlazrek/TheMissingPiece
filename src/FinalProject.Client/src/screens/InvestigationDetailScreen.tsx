import { useCallback, useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiError } from '../api/http'
import { getInvestigation } from '../api/investigations'
import { EmptyState, ErrorState, LoadingState } from '../components/StateViews'
import { AccusationSection } from './AccusationSection'
import { InvestigationEditForm } from './InvestigationEditForm'
import { RecordDiscoverySection } from './RecordDiscoverySection'
import type { Discovery } from '../types/discoveries'
import type { Investigation } from '../types/investigations'

type LoadState =
  | { status: 'loading' }
  | { status: 'notFound' }
  | { status: 'error'; message: string }
  | { status: 'success'; investigation: Investigation }

function describeError(error: unknown): string {
  if (error instanceof ApiError) {
    if (error.status === 401 || error.status === 403) {
      return 'Not authorized. Check that VITE_DEV_TOKEN in .env is set to a valid token with the investigations.read scope.'
    }
    return error.detail ?? `${error.message} (HTTP ${error.status})`
  }
  return error instanceof Error ? error.message : 'Something went wrong.'
}

function formatDate(value: string | null): string {
  return value ? new Date(value).toLocaleString() : '—'
}

export function InvestigationDetailScreen() {
  const { investigationId = '' } = useParams()
  const [state, setState] = useState<LoadState>({ status: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()

    getInvestigation(investigationId, controller.signal)
      .then((investigation) => setState({ status: 'success', investigation }))
      .catch((error: unknown) => {
        if (controller.signal.aborted) {
          return
        }
        if (error instanceof ApiError && error.status === 404) {
          setState({ status: 'notFound' })
          return
        }
        setState({ status: 'error', message: describeError(error) })
      })

    return () => controller.abort()
  }, [investigationId, reloadKey])

  const retry = useCallback(() => {
    setState({ status: 'loading' })
    setReloadKey((key) => key + 1)
  }, [])

  // The PATCH response has no discoveredEvidence, so keep the list already loaded.
  const handleSaved = useCallback((updated: Investigation) => {
    setState((prev) =>
      prev.status === 'success'
        ? {
            status: 'success',
            investigation: { ...updated, discoveredEvidence: prev.investigation.discoveredEvidence },
          }
        : prev,
    )
  }, [])

  // Add the new discovery to the list already loaded instead of refetching.
  const handleRecorded = useCallback((discovery: Discovery) => {
    setState((prev) =>
      prev.status === 'success'
        ? {
            status: 'success',
            investigation: {
              ...prev.investigation,
              discoveredEvidence: [
                ...prev.investigation.discoveredEvidence,
                {
                  discoveryId: discovery.discoveryId,
                  evidenceId: discovery.evidenceId,
                  discoveredAt: discovery.discoveredAt,
                },
              ],
            },
          }
        : prev,
    )
  }, [])

  return (
    <section aria-labelledby="investigation-detail-heading">
      <p>
        <Link to="/">← My investigations</Link>
      </p>
      <h2 id="investigation-detail-heading">Investigation</h2>

      {state.status === 'loading' && <LoadingState message="Loading investigation..." />}

      {state.status === 'notFound' && (
        <ErrorState message="No investigation was found with this ID, or you do not have access to it." />
      )}

      {state.status === 'error' && <ErrorState message={state.message} onRetry={retry} />}

      {state.status === 'success' && (
        <>
          <dl className="details">
            <dt>Investigation</dt>
            <dd>{state.investigation.investigationId}</dd>
            <dt>Case</dt>
            <dd>{state.investigation.caseId}</dd>
            <dt>Status</dt>
            <dd>{state.investigation.status}</dd>
            <dt>Started</dt>
            <dd>{formatDate(state.investigation.startedAt)}</dd>
            <dt>Completed</dt>
            <dd>{formatDate(state.investigation.completedAt)}</dd>
            <dt>Notes</dt>
            <dd>{state.investigation.notes || '—'}</dd>
            <dt>Accusation submitted</dt>
            <dd>{formatDate(state.investigation.accusationSubmittedAt)}</dd>
          </dl>

          <InvestigationEditForm
            key={state.investigation.investigationId}
            investigation={state.investigation}
            onSaved={handleSaved}
          />

          <AccusationSection
            key={`accuse-${state.investigation.investigationId}`}
            investigation={state.investigation}
            onSubmitted={handleSaved}
          />

          <RecordDiscoverySection
            key={`discover-${state.investigation.investigationId}`}
            investigation={state.investigation}
            onRecorded={handleRecorded}
          />

          <h3>Discovered evidence</h3>
          {state.investigation.discoveredEvidence.length === 0 ? (
            <EmptyState message="No evidence has been discovered yet." />
          ) : (
            <table>
              <thead>
                <tr>
                  <th scope="col">Evidence</th>
                  <th scope="col">Discovery</th>
                  <th scope="col">Discovered at</th>
                </tr>
              </thead>
              <tbody>
                {state.investigation.discoveredEvidence.map((item) => (
                  <tr key={item.discoveryId}>
                    <td>{item.evidenceId}</td>
                    <td>{item.discoveryId}</td>
                    <td>{formatDate(item.discoveredAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </>
      )}
    </section>
  )
}
