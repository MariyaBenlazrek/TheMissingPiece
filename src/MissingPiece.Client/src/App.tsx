import { useEffect } from 'react'
import { BrowserRouter, NavLink, Outlet, Route, Routes, useNavigate } from 'react-router-dom'
import { finishSignIn, userManager } from './auth'
import { CaseBriefing, Cases } from './desk/Cases'
import { InvestigationView, Investigations } from './desk/InvestigationDesk'
import { ProfileCard } from './desk/ProfileCard'
import './index.css'

function Callback() {
  const navigate = useNavigate()
  useEffect(() => {
    let cancelled = false
    finishSignIn()
      .then(path => { if (!cancelled) navigate(path, { replace: true }) })
      .catch(() => { if (!cancelled) navigate('/', { replace: true }) })
    return () => { cancelled = true }
  }, [navigate])
  return <p className="slip">Signing in…</p>
}

function Shell() {
  return (
    <>
      <header className="desk-nav">
        <p className="plate">The Missing Piece</p>
        <nav>
          <NavLink to="/">Cases</NavLink>
          <NavLink to="/investigations">Investigations</NavLink>
          <NavLink to="/profile">Profile</NavLink>
          <button type="button" onClick={() => userManager.signoutRedirect()}>Sign out</button>
        </nav>
      </header>
      <main><Outlet /></main>
    </>
  )
}

export default function App() {
  return (
    <BrowserRouter>
      <div className="desk">
        <Routes>
          <Route path="/callback" element={<Callback />} />
          <Route element={<Shell />}>
            <Route path="/" element={<Cases />} />
            <Route path="/cases/:id" element={<CaseBriefing />} />
            <Route path="/investigations" element={<Investigations />} />
            <Route path="/investigations/:id" element={<InvestigationView />} />
            <Route path="/profile" element={<ProfileCard />} />
          </Route>
        </Routes>
      </div>
    </BrowserRouter>
  )
}
