
import { FC } from 'react'
import { useLoading } from '../context/LoadingContext'

export const LoadingSpinner: FC = () => {
  const { isLoading } = useLoading()

  if (!isLoading) return null

  return (
    <div style={{ textAlign: 'center', padding: '2rem' }}>
      <p>Loading...</p>
    </div>
  )
}

export const ErrorBanner: FC = () => {
  const { error, setError } = useLoading()

  if (!error) return null

  return (
    <div
      style={{
        backgroundColor: '#fee',
        borderLeft: '4px solid #f44',
        padding: '1rem',
        marginBottom: '1rem',
        borderRadius: '4px',
      }}
    >
      <p style={{ color: '#c00', margin: 0 }}>{error}</p>
      <button onClick={() => setError(null)} style={{ marginTop: '0.5rem', cursor: 'pointer' }}>
        Dismiss
      </button>
    </div>
  )
}
