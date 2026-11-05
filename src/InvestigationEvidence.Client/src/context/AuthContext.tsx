import { FC, createContext, useContext, useState, useCallback } from 'react'
import { investigationClient, evidenceClient, ApiClient } from '../services/apiClient'

interface AuthContextType {
  token: string | null
  isAuthenticated: boolean
  login: (token: string) => void
  logout: () => void
  setClientTokens: (token: string) => void
}

const AuthContext = createContext<AuthContextType | undefined>(undefined)

export const AuthProvider: FC<{ children: React.ReactNode }> = ({ children }) => {
  const [token, setToken] = useState<string | null>(() => {
    return localStorage.getItem('auth_token')
  })

  const login = useCallback((newToken: string) => {
    setToken(newToken)
    localStorage.setItem('auth_token', newToken)
    setClientTokens(newToken)
  }, [])

  const logout = useCallback(() => {
    setToken(null)
    localStorage.removeItem('auth_token')
    investigationClient.clearAuthToken()
    evidenceClient.clearAuthToken()
  }, [])

  const setClientTokens = (newToken: string) => {
    investigationClient.setAuthToken(newToken)
    evidenceClient.setAuthToken(newToken)
  }

  // Set token on mount if it exists
  React.useEffect(() => {
    if (token) {
      setClientTokens(token)
    }
  }, [token])

  const value: AuthContextType = {
    token,
    isAuthenticated: !!token,
    login,
    logout,
    setClientTokens,
  }

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export const useAuth = () => {
  const context = useContext(AuthContext)
  if (context === undefined) {
    throw new Error('useAuth must be used within an AuthProvider')
  }
  return context
}
