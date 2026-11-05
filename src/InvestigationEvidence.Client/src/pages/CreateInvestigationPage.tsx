import { FC, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useInvestigations } from '../hooks/useInvestigations'
import { LoadingSpinner, ErrorBanner } from '../components/Common'
import { CreateInvestigationRequest } from '../types/contracts'

export const CreateInvestigationPage: FC = () => {
  const navigate = useNavigate()
  const { createInvestigation } = useInvestigations()
  const [caseId, setCaseId] = useState('')

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!caseId.trim()) return

    try {
      const request: CreateInvestigationRequest = {
        caseId: caseId.trim(),
      }
      await createInvestigation(request)
      alert('Investigation created successfully')
      navigate('/investigations')
    } catch (error) {
      console.error('Failed to create investigation', error)
    }
  }

  return (
    <div style={{ maxWidth: '600px', margin: '2rem auto', padding: '2rem' }}>
      <button onClick={() => navigate('/investigations')} style={{ marginBottom: '1rem', padding: '0.5rem 1rem', cursor: 'pointer' }}>
        ← Back
      </button>

      <h1>Create Investigation</h1>
      <ErrorBanner />
      <LoadingSpinner />

      <form onSubmit={handleSubmit}>
        <label>
          <p>Case ID:</p>
          <input
            type="text"
            value={caseId}
            onChange={(e) => setCaseId(e.target.value)}
            placeholder="Enter case ID"
            style={{ width: '100%', padding: '0.5rem', fontSize: '1rem' }}
          />
        </label>
        <button type="submit" disabled={!caseId.trim()} style={{ marginTop: '1rem', padding: '0.5rem 1rem', cursor: 'pointer' }}>
          Create Investigation
        </button>
      </form>
    </div>
  )
}
