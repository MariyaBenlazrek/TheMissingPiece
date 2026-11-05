import { FC, useEffect } from 'react'
import { useInvestigations } from '../hooks/useInvestigations'
import { useAuth } from '../context/AuthContext'
import { LoadingSpinner, ErrorBanner } from '../components/Common'
import { Link } from 'react-router-dom'

export const InvestigationListPage: FC = () => {
  const { investigations, getMyInvestigations } = useInvestigations()
  const { logout } = useAuth()

  useEffect(() => {
    getMyInvestigations()
  }, [getMyInvestigations])

  return (
    <div style={{ padding: '2rem' }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <h1>My Investigations</h1>
        <button onClick={logout} style={{ padding: '0.5rem 1rem', cursor: 'pointer' }}>
          Logout
        </button>
      </div>

      <ErrorBanner />
      <LoadingSpinner />

      <Link to="/investigations/create" style={{ marginBottom: '1rem', display: 'inline-block', padding: '0.5rem 1rem', backgroundColor: '#0066cc', color: 'white', textDecoration: 'none', borderRadius: '4px' }}>
        Create Investigation
      </Link>

      <div style={{ marginTop: '2rem' }}>
        {investigations.length === 0 ? (
          <p>No investigations yet. Create one to get started.</p>
        ) : (
          <ul style={{ listStyle: 'none', padding: 0 }}>
            {investigations.map((investigation) => (
              <li key={investigation.investigationId} style={{ marginBottom: '1rem', padding: '1rem', border: '1px solid #ccc', borderRadius: '4px' }}>
                <h3>{investigation.caseId}</h3>
                <p>Status: <strong>{investigation.status}</strong></p>
                {investigation.notes && <p>Notes: {investigation.notes}</p>}
                {investigation.accusedSuspectId && (
                  <div>
                    <p>Accused: {investigation.accusedSuspectId}</p>
                    <p>Motive: {investigation.accusedMotive}</p>
                  </div>
                )}
                <Link to={`/investigations/${investigation.investigationId}`} style={{ color: '#0066cc', textDecoration: 'none' }}>
                  View Details →
                </Link>
              </li>
            ))}
          </ul>
        )}
      </div>
    </div>
  )
}
