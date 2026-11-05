
import { FC } from 'react'
import { BrowserRouter as Router, Routes, Route, Navigate } from 'react-router-dom'
import { useAuth } from './context/AuthContext'
import { LoginPage } from './pages/LoginPage'
import { InvestigationListPage } from './pages/InvestigationListPage'
import { InvestigationDetailPage } from './pages/InvestigationDetailPage'
import { CreateInvestigationPage } from './pages/CreateInvestigationPage'

const ProtectedRoute: FC<{ children: React.ReactNode }> = ({ children }) => {
  const { isAuthenticated } = useAuth()
  return isAuthenticated ? <>{children}</> : <Navigate to="/login" replace />
}

export const App: FC = () => {
  const { isAuthenticated } = useAuth()

  return (
    <Router>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route
          path="/investigations"
          element={
            <ProtectedRoute>
              <InvestigationListPage />
            </ProtectedRoute>
          }
        />
        <Route
          path="/investigations/create"
          element={
            <ProtectedRoute>
              <CreateInvestigationPage />
            </ProtectedRoute>
          }
        />
        <Route
          path="/investigations/:investigationId"
          element={
            <ProtectedRoute>
              <InvestigationDetailPage />
            </ProtectedRoute>
          }
        />
        <Route path="/" element={isAuthenticated ? <Navigate to="/investigations" replace /> : <Navigate to="/login" replace />} />
      </Routes>
    </Router>
  )
}
