import { FC, useEffect, useState } from 'react'
import { useParams, useNavigate } from 'react-router-dom'
import { useInvestigations } from '../hooks/useInvestigations'
import { useEvidence } from '../hooks/useEvidence'
import { LoadingSpinner, ErrorBanner } from '../components/Common'
import { UpdateInvestigationRequest, SubmitAccusationRequest, RecordEvidenceDiscoveryRequest } from '../types/contracts'

export const InvestigationDetailPage: FC = () => {
  const { investigationId } = useParams<{ investigationId: string }>()
  const navigate = useNavigate()
  const { currentInvestigation, getInvestigation, updateInvestigation, submitAccusation } = useInvestigations()
  const { discoveries, getDiscoveriesByInvestigation, recordDiscovery, evidenceList, getEvidenceByCaseId } = useEvidence()

  const [notes, setNotes] = useState('')
  const [suspectId, setSuspectId] = useState('')
  const [motive, setMotive] = useState('')
  const [selectedEvidenceId, setSelectedEvidenceId] = useState('')

  useEffect(() => {
    if (investigationId) {
      getInvestigation(investigationId)
      getDiscoveriesByInvestigation(investigationId)
    }
  }, [investigationId, getInvestigation, getDiscoveriesByInvestigation])

  useEffect(() => {
    if (currentInvestigation) {
      setNotes(currentInvestigation.notes)
      getEvidenceByCaseId(currentInvestigation.caseId)
    }
  }, [currentInvestigation, getEvidenceByCaseId])

  const handleUpdateInvestigation = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!investigationId || !currentInvestigation) return

    try {
      const request: UpdateInvestigationRequest = {
        notes,
        status: currentInvestigation.status,
      }
      await updateInvestigation(investigationId, request)
      alert('Investigation updated successfully')
    } catch (error) {
      console.error('Failed to update investigation', error)
    }
  }

  const handleSubmitAccusation = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!investigationId) return

    try {
      const request: SubmitAccusationRequest = {
        suspectId,
        motive,
      }
      await submitAccusation(investigationId, request)
      alert('Accusation submitted successfully')
      setSuspectId('')
      setMotive('')
    } catch (error) {
      console.error('Failed to submit accusation', error)
    }
  }

  const handleRecordDiscovery = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!investigationId || !selectedEvidenceId) return

    try {
      const request: RecordEvidenceDiscoveryRequest = {
        investigationId,
        evidenceId: selectedEvidenceId,
      }
      await recordDiscovery(request)
      alert('Evidence discovery recorded')
      setSelectedEvidenceId('')
    } catch (error) {
      console.error('Failed to record discovery', error)
    }
  }

  if (!currentInvestigation) {
    return <LoadingSpinner />
  }

  return (
    <div style={{ padding: '2rem', maxWidth: '900px', margin: '0 auto' }}>
      <button onClick={() => navigate('/investigations')} style={{ marginBottom: '1rem', padding: '0.5rem 1rem', cursor: 'pointer' }}>
        ← Back to Investigations
      </button>

      <ErrorBanner />
      <LoadingSpinner />

      <h1>Investigation: {currentInvestigation.caseId}</h1>

      <div style={{ marginBottom: '2rem', padding: '1rem', backgroundColor: '#f5f5f5', borderRadius: '4px' }}>
        <h2>Investigation Details</h2>
        <p>Status: <strong>{currentInvestigation.status}</strong></p>
        <form onSubmit={handleUpdateInvestigation}>
          <label>
            <p>Notes:</p>
            <textarea
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              style={{ width: '100%', height: '100px' }}
            />
          </label>
          <button type="submit" style={{ marginTop: '1rem', padding: '0.5rem 1rem', cursor: 'pointer' }}>
            Update Notes
          </button>
        </form>
      </div>

      {currentInvestigation.status === 'InProgress' && !currentInvestigation.accusedSuspectId && (
        <div style={{ marginBottom: '2rem', padding: '1rem', backgroundColor: '#f0f0f0', borderRadius: '4px' }}>
          <h2>Submit Accusation</h2>
          <form onSubmit={handleSubmitAccusation}>
            <label>
              <p>Suspect ID:</p>
              <input
                type="text"
                value={suspectId}
                onChange={(e) => setSuspectId(e.target.value)}
                placeholder="Enter suspect ID"
                style={{ width: '100%', padding: '0.5rem' }}
              />
            </label>
            <label style={{ marginTop: '1rem' }}>
              <p>Motive:</p>
              <input
                type="text"
                value={motive}
                onChange={(e) => setMotive(e.target.value)}
                placeholder="Enter motive"
                style={{ width: '100%', padding: '0.5rem' }}
              />
            </label>
            <button type="submit" style={{ marginTop: '1rem', padding: '0.5rem 1rem', cursor: 'pointer' }}>
              Submit Accusation
            </button>
          </form>
        </div>
      )}

      {currentInvestigation.accusedSuspectId && (
        <div style={{ marginBottom: '2rem', padding: '1rem', backgroundColor: '#ffe6e6', borderRadius: '4px' }}>
          <h2>Accusation Submitted</h2>
          <p>Accused Suspect: <strong>{currentInvestigation.accusedSuspectId}</strong></p>
          <p>Motive: <strong>{currentInvestigation.accusedMotive}</strong></p>
          <p>Submitted: {new Date(currentInvestigation.accusationSubmittedAt!).toLocaleString()}</p>
        </div>
      )}

      <div style={{ marginBottom: '2rem', padding: '1rem', backgroundColor: '#e6f3ff', borderRadius: '4px' }}>
        <h2>Record Evidence Discovery</h2>
        <form onSubmit={handleRecordDiscovery}>
          <label>
            <p>Select Evidence:</p>
            <select
              value={selectedEvidenceId}
              onChange={(e) => setSelectedEvidenceId(e.target.value)}
              style={{ width: '100%', padding: '0.5rem' }}
            >
              <option value="">Choose evidence...</option>
              {evidenceList.map((evidence) => (
                <option key={evidence.evidenceId} value={evidence.evidenceId}>
                  {evidence.name}
                </option>
              ))}
            </select>
          </label>
          <button type="submit" disabled={!selectedEvidenceId} style={{ marginTop: '1rem', padding: '0.5rem 1rem', cursor: 'pointer' }}>
            Record Discovery
          </button>
        </form>
      </div>

      <div style={{ padding: '1rem', backgroundColor: '#f9f9f9', borderRadius: '4px' }}>
        <h2>Discovered Evidence ({discoveries.length})</h2>
        {discoveries.length === 0 ? (
          <p>No evidence discovered yet.</p>
        ) : (
          <ul style={{ listStyle: 'none', padding: 0 }}>
            {discoveries.map((discovery) => (
              <li key={discovery.discoveryId} style={{ padding: '0.5rem', marginBottom: '0.5rem', backgroundColor: 'white', borderRadius: '4px' }}>
                Evidence ID: {discovery.evidenceId} - Discovered: {new Date(discovery.discoveredAt).toLocaleString()}
              </li>
            ))}
          </ul>
        )}
      </div>
    </div>
  )
}
