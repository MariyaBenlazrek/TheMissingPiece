import { FC, useState } from 'react'
import { useAuth } from '../context/AuthContext'

export const LoginPage: FC = () => {
  const [tokenInput, setTokenInput] = useState('')
  const { login } = useAuth()

  const handleLogin = (e: React.FormEvent) => {
    e.preventDefault()
    if (tokenInput.trim()) {
      login(tokenInput)
    }
  }

  return (
    <div style={{ maxWidth: '400px', margin: '2rem auto' }}>
      <h1>Investigation & Evidence System</h1>
      <form onSubmit={handleLogin}>
        <label>
          <p>JWT Token:</p>
          <textarea
            value={tokenInput}
            onChange={(e) => setTokenInput(e.target.value)}
            placeholder="Paste your JWT token here"
            style={{ width: '100%', height: '120px', fontFamily: 'monospace' }}
          />
        </label>
        <button type="submit" style={{ marginTop: '1rem', padding: '0.5rem 1rem', cursor: 'pointer' }}>
          Login
        </button>
      </form>
    </div>
  )
}
