import { useEffect, useState, type ReactNode, type FormEvent } from 'react'
import { BrowserRouter, Link, Route, Routes, useNavigate, useParams } from 'react-router-dom'
import { userManager } from './auth'
import { ApiError, createInvestigation, getCase, getMe, listCases, saveMe, type CaseDetail, type CaseSummary, type UserProfile } from './api'
import { Investigations, InvestigationView } from './investigations'
import './index.css'

function useLoad<T>(load: () => Promise<T>, deps: unknown[] = []) {
  const [data, setData] = useState<T>()
  const [error, setError] = useState<string>()
  useEffect(() => {
    load().then(setData).catch((e: unknown) => setError(e instanceof Error ? e.message : 'Something went wrong'))
  }, deps)
  return { data, error }
}

const Status = ({ error, loading }: { error?: string; loading: boolean }) =>
  error ? <p role="alert" className="error">{error}</p> : loading ? <p>Loading…</p> : null

function Cases() {
  const { data, error } = useLoad<CaseSummary[]>(listCases)
  return (
    <section>
      <h2>Available cases</h2>
      <Status error={error} loading={!data} />
      {data?.length === 0 && <p>No cases are published yet.</p>}
      <ul className="cards">
        {data?.map(c => (
          <li key={c.id}><Link to={`/cases/${c.id}`}><strong>{c.title}</strong></Link>
            <span>Victim: {c.victim} · {c.difficulty}</span></li>
        ))}
      </ul>
    </section>
  )
}

function CaseView() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const { data, error } = useLoad<CaseDetail>(() => getCase(id), [id])
  const [startError, setStartError] = useState<string>()

  async function start() {
    setStartError(undefined)
    try {
      const created = await createInvestigation(id)
      navigate(`/investigations/${created.investigationId}`)
    } catch (e) {
      setStartError(e instanceof Error ? e.message : 'Could not start the investigation.')
    }
  }

  return (
    <section>
      <Link to="/">← All cases</Link>
      <Status error={error} loading={!data} />
      {data && <>
        <h2>{data.title}</h2>
        <p>{data.description}</p>
        <button type="button" onClick={start}>Start investigation</button>
        {startError && <p role="alert" className="error">{startError}</p>}
        <h3>Suspects</h3>
        <ul className="cards">{data.suspects.map(s =>
          <li key={s.id}><strong>{s.name}</strong><span>{s.occupation} · {s.relationshipToVictim}</span></li>)}</ul>
        <h3>Locations</h3>
        <ul className="cards">{data.locations.map(l =>
          <li key={l.id}><strong>{l.name}</strong><span>{l.description}</span></li>)}</ul>
      </>}
    </section>
  )
}

function Profile() {
  const [profile, setProfile] = useState<UserProfile>()
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [error, setError] = useState<string>()
  const [saved, setSaved] = useState(false)

  useEffect(() => {
    getMe().then(p => { setProfile(p); setName(p.displayName); setEmail(p.email) })
      .catch((e: unknown) => { if (!(e instanceof ApiError && e.status === 404)) setError((e as Error).message) }) // 404 = no profile yet
  }, [])

  async function submit(e: FormEvent) {
    e.preventDefault()
    setError(undefined); setSaved(false)
    if (!name.trim() || !/^\S+@\S+\.\S+$/.test(email)) { setError('Enter a display name and a valid email.'); return }
    try { setProfile(await saveMe(name.trim(), email.trim())); setSaved(true) }
    catch (err) { setError((err as Error).message) }
  }

  return (
    <section>
      <h2>Your profile {profile && <small>({profile.role})</small>}</h2>
      <form onSubmit={submit}>
        <label>Display name <input value={name} onChange={e => setName(e.target.value)} maxLength={50} /></label>
        <label>Email <input type="email" value={email} onChange={e => setEmail(e.target.value)} /></label>
        <button type="submit">Save</button>
      </form>
      {error && <p role="alert" className="error">{error}</p>}
      {saved && <p>Saved.</p>}
    </section>
  )
}

function Callback() {
  const navigate = useNavigate()
  useEffect(() => { userManager.signinRedirectCallback().then(() => navigate('/', { replace: true })).catch(() => navigate('/', { replace: true })) }, [navigate])
  return <p>Signing in…</p>
}

function Shell({ children }: { children: ReactNode }) {
  return (
    <>
      <header>
        <h1>The Missing Piece</h1>
        <nav><Link to="/">Cases</Link><Link to="/investigations">Investigations</Link><Link to="/profile">Profile</Link>
          <button onClick={() => userManager.signoutRedirect()}>Sign out</button></nav>
      </header>
      <main>{children}</main>
    </>
  )
}

export default function App() {
  return (
    <BrowserRouter>
      <Shell>
        <Routes>
          <Route path="/" element={<Cases />} />
          <Route path="/cases/:id" element={<CaseView />} />
          <Route path="/investigations" element={<Investigations />} />
          <Route path="/investigations/:id" element={<InvestigationView />} />
          <Route path="/profile" element={<Profile />} />
          <Route path="/callback" element={<Callback />} />
        </Routes>
      </Shell>
    </BrowserRouter>
  )
}
