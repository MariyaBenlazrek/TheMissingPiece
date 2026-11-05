import { useEffect, useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router-dom'
import {
  ApiError, completeInterview, getCase, getInvestigation, getScorecard, listEvidence, listInterviews,
  listInvestigations, sendInterviewMessage, startInterview,
  type CaseDetail, type EvidenceItem, type Interview, type Investigation, type Scorecard,
} from './api'

function useLoad<T>(load: () => Promise<T>, deps: unknown[] = []) {
  const [data, setData] = useState<T>()
  const [error, setError] = useState<string>()
  useEffect(() => {
    let cancelled = false
    load()
      .then(value => { if (!cancelled) setData(value) })
      .catch((e: unknown) => { if (!cancelled) setError(e instanceof Error ? e.message : 'Something went wrong') })
    return () => { cancelled = true }
  }, deps)
  return { data, error }
}

const Status = ({ error, loading }: { error?: string; loading: boolean }) =>
  error ? <p role="alert" className="error">{error}</p> : loading ? <p>Loading…</p> : null

const speakerLabel = (speaker: number | string) => speaker === 1 || speaker === 'Suspect' ? 'Suspect' : 'You'
const done = (status: number | string) => status === 1 || status === 'Completed'
const once: unknown[] = []

export function Investigations() {
  const { data, error } = useLoad(listInvestigations, once)
  return (
    <section>
      <h2>Your investigations</h2>
      <Status error={error} loading={!data} />
      {data?.length === 0 && <p>You have not started an investigation. Open a case to begin.</p>}
      <ul className="cards">
        {data?.map(item => (
          <li key={item.investigationId}>
            <Link to={`/investigations/${item.investigationId}`}><strong>{item.status}</strong></Link>
            <span>{item.discoveredEvidence.length} piece{item.discoveredEvidence.length === 1 ? '' : 's'} of evidence</span>
          </li>
        ))}
      </ul>
    </section>
  )
}

export function InvestigationView() {
  const { id = '' } = useParams()
  const [investigation, setInvestigation] = useState<Investigation>()
  const [caseDetail, setCaseDetail] = useState<CaseDetail>()
  const [catalog, setCatalog] = useState<EvidenceItem[]>()
  const [interviews, setInterviews] = useState<Interview[]>()
  const [scorecard, setScorecard] = useState<Scorecard | null>()
  const [error, setError] = useState<string>()
  const [suspectId, setSuspectId] = useState('')
  const [message, setMessage] = useState('')

  async function reload() {
    const current = await getInvestigation(id)
    const [detail, items, sessions, score] = await Promise.all([
      getCase(current.caseId),
      listEvidence(current.caseId),
      listInterviews(id),
      getScorecard(id),
    ])
    setInvestigation(current)
    setCaseDetail(detail)
    setCatalog(items)
    setInterviews(sessions)
    setScorecard(score)
    setSuspectId(currentId => currentId || detail.suspects[0]?.id || '')
  }

  useEffect(() => {
    reload().catch((e: unknown) => setError(e instanceof Error ? e.message : 'Something went wrong'))
  }, [id])

  async function run(action: () => Promise<unknown>) {
    setError(undefined)
    try { await action(); await reload() }
    catch (e) { setError(e instanceof ApiError ? e.message : (e as Error).message) }
  }

  const discovered = new Set(investigation?.discoveredEvidence.map(item => item.evidenceId))
  const open = interviews?.find(session => !done(session.status))

  async function begin(e: FormEvent) {
    e.preventDefault()
    const suspect = caseDetail?.suspects.find(item => item.id === suspectId)
    if (!suspect) { setError('Choose a suspect.'); return }
    await run(() => startInterview(id, suspect.id, suspect.name))
  }

  async function ask(e: FormEvent) {
    e.preventDefault()
    if (!open || !message.trim()) { setError('Write a question first.'); return }
    const text = message.trim()
    setMessage('')
    await run(() => sendInterviewMessage(open.id, text))
  }

  return (
    <section>
      <Link to="/investigations">← Your investigations</Link>
      <Status error={error} loading={!investigation} />
      {investigation && caseDetail && <>
        <h2>{caseDetail.title}</h2>
        <p>{caseDetail.description}</p>

        <h3>Evidence</h3>
        {catalog?.length === 0 && <p>This case has no evidence yet.</p>}
        <ul className="cards">
          {catalog?.map(item => {
            const found = discovered.has(item.evidenceId)
            return (
              <li key={item.evidenceId} className={found ? undefined : 'locked'}>
                <strong>{found ? 'Found' : 'Locked'} · {item.name}</strong>
                <span>{found ? `${item.locationFound}. ${item.description}` : 'Not discovered yet.'}</span>
              </li>
            )
          })}
        </ul>

        <h3>Interview</h3>
        {open ? (
          <>
            <p>Talking to {open.suspectName}.</p>
            <ul className="cards">
              {open.messages.map(line => (
                <li key={line.id}><strong>{speakerLabel(line.speaker)}</strong><span>{line.text}</span></li>
              ))}
            </ul>
            <form onSubmit={ask}>
              <label>Question <input value={message} onChange={e => setMessage(e.target.value)} /></label>
              <button type="submit">Send</button>
            </form>
            <button type="button" onClick={() => run(() => completeInterview(open.id))}>Complete interview</button>
          </>
        ) : (
          <form onSubmit={begin}>
            <label>Suspect
              <select value={suspectId} onChange={e => setSuspectId(e.target.value)}>
                {caseDetail.suspects.map(suspect => <option key={suspect.id} value={suspect.id}>{suspect.name}</option>)}
              </select>
            </label>
            <button type="submit">Start interview</button>
          </form>
        )}
        {interviews && interviews.length > 0 && (
          <p>{interviews.filter(session => done(session.status)).length} completed interview{interviews.filter(session => done(session.status)).length === 1 ? '' : 's'}.</p>
        )}

        <h3>Scorecard</h3>
        {scorecard ? (
          <ul className="cards">
            <li><strong>Evidence</strong><span>{scorecard.evidenceDiscovered} / {scorecard.totalEvidence}</span></li>
            <li><strong>Suspects interviewed</strong><span>{scorecard.suspectsInterviewed} / {scorecard.totalSuspects}</span></li>
            <li><strong>Clues</strong><span>{scorecard.cluesFound} / {scorecard.totalClues}</span></li>
            <li><strong>Progress</strong><span>{scorecard.discoveryPercent}%</span></li>
          </ul>
        ) : <p>No scorecard has been opened for this investigation yet.</p>}
      </>}
    </section>
  )
}
