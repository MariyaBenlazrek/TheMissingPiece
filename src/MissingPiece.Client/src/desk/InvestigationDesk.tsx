import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router-dom'
import {
  accuseInvestigation, accuseProgress, completeInterview, getCase, getInvestigation, getScorecard,
  listCases, listClues, listEvidence, listInterviews, listInvestigations, recordDiscovery, saveNotes,
  sendInterviewMessage, startInterview,
  type CaseDetail, type CaseSummary, type Clue, type EvidenceItem, type Interview, type Investigation, type Scorecard,
} from '../api'
import { failure, isDone, isSuspect, portraitFor, tilt, speakerName, when } from './format'
import { Notebook, Status, Tabs } from './Notebook'

type DeskData = {
  current: Investigation
  detail: CaseDetail
  items: EvidenceItem[]
  sessions: Interview[]
  score: Scorecard | null
  clueList: Clue[]
}

async function fetchDesk(investigationId: string): Promise<DeskData> {
  const current = await getInvestigation(investigationId)
  const [detail, items, sessions, score, clueList] = await Promise.all([
    getCase(current.caseId),
    listEvidence(current.caseId),
    listInterviews(investigationId),
    getScorecard(investigationId),
    listClues(current.caseId),
  ])
  return { current, detail, items, sessions, score, clueList }
}

const tabs = [
  { id: 'dossiers', label: 'Dossiers' },
  { id: 'evidence', label: 'Evidence' },
  { id: 'interview', label: 'Interview' },
  { id: 'notes', label: 'Notes' },
  { id: 'file', label: 'Case file' },
]

export function Investigations() {
  const [items, setItems] = useState<Investigation[]>()
  const [cases, setCases] = useState<CaseSummary[]>()
  const [error, setError] = useState<string>()

  useEffect(() => {
    let cancelled = false
    Promise.all([listInvestigations(), listCases()])
      .then(([mine, published]) => { if (!cancelled) { setItems(mine); setCases(published) } })
      .catch(e => { if (!cancelled) setError(failure(e)) })
    return () => { cancelled = true }
  }, [])

  return (
    <section>
      <h2 className="desk-title">Your investigations</h2>
      <Status error={error} loading={!items && !error} />
      {items?.length === 0 && <p className="slip">You have not started an investigation. Open a case to begin.</p>}
      <div className="file-row">
        {items?.map(item => (
          <Link key={item.investigationId} className="file-card" to={`/investigations/${item.investigationId}`}>
            <strong>{cases?.find(c => c.id === item.caseId)?.title ?? 'Open case'}</strong>
            <span>{item.status}</span>
            <span>{item.discoveredEvidence.length} piece{item.discoveredEvidence.length === 1 ? '' : 's'} of evidence</span>
          </Link>
        ))}
      </div>
    </section>
  )
}

export function InvestigationView() {
  const { id = '' } = useParams()
  const [investigation, setInvestigation] = useState<Investigation>()
  const [caseDetail, setCaseDetail] = useState<CaseDetail>()
  const [catalog, setCatalog] = useState<EvidenceItem[]>()
  const [clues, setClues] = useState<Clue[]>()
  const [interviews, setInterviews] = useState<Interview[]>()
  const [scorecard, setScorecard] = useState<Scorecard | null>()
  const [error, setError] = useState<string>()
  const [tab, setTab] = useState('dossiers')
  const [dossier, setDossier] = useState(0)
  const [pastId, setPastId] = useState<string>()
  const [message, setMessage] = useState('')
  const [draft, setDraft] = useState<{ id: string; text: string } | null>(null)
  const [motive, setMotive] = useState('')
  const [accusedId, setAccusedId] = useState('')
  const [busy, setBusy] = useState(false)
  const [asking, setAsking] = useState(false)

  const show = useCallback((bundle: DeskData) => {
    setInvestigation(bundle.current)
    setCaseDetail(bundle.detail)
    setCatalog(bundle.items)
    setInterviews(bundle.sessions)
    setScorecard(bundle.score)
    setClues(bundle.clueList)
    setAccusedId(currentId => currentId || bundle.current.accusedSuspectId || bundle.detail.suspects[0]?.id || '')
    setDossier(index => Math.min(index, Math.max(bundle.detail.suspects.length - 1, 0)))
  }, [])

  const reload = useCallback(async () => show(await fetchDesk(id)), [id, show])

  useEffect(() => {
    let cancelled = false
    fetchDesk(id).then(bundle => { if (!cancelled) show(bundle) }).catch(e => { if (!cancelled) setError(failure(e)) })
    return () => { cancelled = true }
  }, [id, show])

  async function run(action: () => Promise<unknown>) {
    setError(undefined)
    setBusy(true)
    try { await action(); await reload() }
    catch (e) { setError(failure(e)) }
    finally { setBusy(false) }
  }

  const discovered = new Set(investigation?.discoveredEvidence.map(item => item.evidenceId))
  const found = catalog?.filter(item => discovered.has(item.evidenceId)) ?? []
  const completedInterviews = interviews?.filter(session => isDone(session.status)).length ?? 0
  const sealsLeft = Math.max(0, completedInterviews * 2 - (investigation?.discoveredEvidence.length ?? 0))
  const visibleClues = clues?.filter(clue => !clue.requiredEvidenceId || discovered.has(clue.requiredEvidenceId)) ?? []
  const open = interviews?.find(session => !isDone(session.status))
  const past = interviews?.filter(session => isDone(session.status)) ?? []
  const readingPast = past.find(session => session.id === pastId)
  const transcript = readingPast ?? open ?? past[0]
  const person = caseDetail?.suspects[dossier]
  const notes = draft?.id === id ? draft.text : (investigation?.notes ?? '')

  async function begin(suspectId: string) {
    const suspect = caseDetail?.suspects.find(item => item.id === suspectId)
    if (!suspect) { setError('Choose a suspect.'); return }
    setTab('interview')
    await run(() => startInterview(id, suspect.id, suspect.name))
  }

  async function ask(e: FormEvent) {
    e.preventDefault()
    if (!open || !message.trim() || asking) { setError('Write a question first.'); return }
    const text = message.trim()
    setError(undefined)
    setAsking(true)
    try {
      const voice = caseDetail?.suspects.find(item => item.id === open.suspectId)
      await sendInterviewMessage(open.id, text, found.map(item => item.name), voice?.occupation, voice?.relationshipToVictim)
      setMessage('')
      await reload()
    } catch (e) {
      setError(failure(e))
    } finally {
      setAsking(false)
    }
  }

  async function keepNotes(e: FormEvent) {
    e.preventDefault()
    setError(undefined)
    setBusy(true)
    try {
      await saveNotes(id, notes)
      setDraft(null)
      await reload()
    } catch (e) {
      setError(failure(e))
    } finally {
      setBusy(false)
    }
  }

  async function fileAccusation(e: FormEvent) {
    e.preventDefault()
    const suspect = caseDetail?.suspects.find(item => item.id === accusedId)
    const written = motive.trim()
    if (!suspect || written.length < 3 || written.length > 200) {
      setError('Name a suspect and a motive of 3 to 200 characters.')
      return
    }
    await run(async () => {
      const score = await accuseProgress(id, suspect.name, written)
      if (isDone(score.status)) await accuseInvestigation(id, suspect.id, written)
      setMotive('')
    })
  }

  const timeline = (investigation?.discoveredEvidence ?? [])
    .map(item => ({ ...item, name: catalog?.find(entry => entry.evidenceId === item.evidenceId)?.name ?? 'Evidence' }))
    .sort((a, b) => a.discoveredAt.localeCompare(b.discoveredAt))

  return (
    <section>
      <Link className="back" to="/investigations">Your investigations</Link>
      <Status error={error} loading={!investigation && !error} />
      {investigation && caseDetail && (
        <Notebook kicker="Working notes" title={caseDetail.title}>
          <p className="lede">Use the tabs. Break the seal under Evidence, then open Interview and question the suspect.</p>
          <Tabs tabs={tabs} tab={tab} onTab={setTab} />
          <div role="tabpanel" aria-labelledby={`tab-${tab}`}>
            {tab === 'dossiers' && person && (
              <article className="dossier">
                <img src={portraitFor(person.name)} alt="" />
                <div>
                  <h3>{person.name}</h3>
                  <p><span>Occupation</span> {person.occupation}</p>
                  <p><span>Relationship</span> {person.relationshipToVictim}</p>
                  {caseDetail.suspects.length > 1 && (
                    <div className="pager">
                      <button type="button" onClick={() => setDossier(index => (index + caseDetail.suspects.length - 1) % caseDetail.suspects.length)}>Previous</button>
                      <button type="button" onClick={() => setDossier(index => (index + 1) % caseDetail.suspects.length)}>Next</button>
                    </div>
                  )}
                  {open && open.suspectId !== person.id ? (
                    <p className="meta">Finish up the currently started interview to start a new one</p>
                  ) : (
                    <button type="button" disabled={busy} onClick={() => open?.suspectId === person.id ? setTab('interview') : begin(person.id)}>
                      {open?.suspectId === person.id ? 'Return to the interview' : 'Question this suspect'}
                    </button>
                  )}
                </div>
              </article>
            )}

            {tab === 'evidence' && (
              <>
                {catalog?.length === 0 && <p>This case has no evidence yet.</p>}
                <div className="board">
                  {found.map(item => (
                    <article key={item.evidenceId} className={item.isImportant ? 'sticky important' : 'sticky'} style={{ transform: `rotate(${tilt(item.evidenceId)}deg)` }}>
                      <strong>{item.name}</strong>
                      <span>{item.locationFound}. {item.description}</span>
                    </article>
                  ))}
                  {visibleClues.map(clue => (
                    <article key={clue.clueId} className="sticky clue" style={{ transform: `rotate(${tilt(clue.clueId)}deg)` }}>
                      <strong>{clue.name}</strong>
                      <span>{clue.description}</span>
                    </article>
                  ))}
                </div>
                {catalog?.some(item => !discovered.has(item.evidenceId)) && (
                  <p className="meta">{sealsLeft === 0 ? 'Complete an interview to unseal more.' : `You can unseal ${sealsLeft} more.`}</p>
                )}
                <div className="slips">
                  {catalog?.filter(item => !discovered.has(item.evidenceId)).map(item => (
                    sealsLeft === 0 ? (
                      <article key={item.evidenceId} className="slip sealed">
                        <strong>Sealed · {item.name}</strong>
                        <span>Complete an interview to unseal more.</span>
                      </article>
                    ) : (
                      <button key={item.evidenceId} type="button" className="slip sealed" disabled={busy} onClick={() => run(() => recordDiscovery(id, item.evidenceId))}>
                        <strong>Sealed · {item.name}</strong>
                        <span>Break the seal</span>
                      </button>
                    )
                  ))}
                </div>
              </>
            )}

            {tab === 'interview' && (
              transcript ? (
                <>
                  <p className="meta">Talking to {transcript.suspectName}.{isDone(transcript.status) ? ' This interview is closed.' : ''}</p>
                  <ol className="dialogue">
                    {transcript.messages.map(line => (
                      <li key={line.id} className={isSuspect(line.speaker) ? 'suspect' : 'you'}>
                        {isSuspect(line.speaker) && <img src={portraitFor(transcript.suspectName)} alt="" />}
                        <div>
                          <strong>{speakerName(line.speaker, transcript.suspectName)}</strong>
                          <p>{line.text}</p>
                        </div>
                      </li>
                    ))}
                  </ol>
                  {asking && <p className="waiting float">{transcript.suspectName} is considering the question…</p>}
                  {open && (
                    <form className="ask" onSubmit={ask}>
                      <label>Question
                        <input value={message} onChange={e => setMessage(e.target.value)} disabled={asking} />
                      </label>
                      {!asking && (
                        <>
                          <button type="submit">Send</button>
                          <button type="button" disabled={busy} onClick={() => run(() => completeInterview(open.id))}>Complete interview</button>
                        </>
                      )}
                    </form>
                  )}
                  {past.length > 0 && (
                    <div className="pager">
                      {open && readingPast && <button type="button" onClick={() => setPastId(undefined)}>Back to the open interview</button>}
                      {past.map(session => (
                        <button key={session.id} type="button" aria-pressed={readingPast?.id === session.id} onClick={() => setPastId(session.id)}>
                          {session.suspectName} closed
                        </button>
                      ))}
                    </div>
                  )}
                </>
              ) : (
                <p>Choose a suspect from the dossiers to begin.</p>
              )
            )}

            {tab === 'notes' && (
              <>
                {timeline.length === 0 ? <p>Nothing has been found yet.</p> : (
                  <ol className="timeline">
                    {timeline.map(item => (
                      <li key={item.discoveryId}><time dateTime={item.discoveredAt}>{when(item.discoveredAt)}</time><strong>{item.name}</strong></li>
                    ))}
                  </ol>
                )}
                <form onSubmit={keepNotes}>
                  <label>Notes
                    <textarea className="notes" value={notes} maxLength={2000} onChange={e => setDraft({ id, text: e.target.value })} />
                  </label>
                  <button type="submit" disabled={busy}>Save notes</button>
                </form>
              </>
            )}

            {tab === 'file' && (
              <article className="folder">
                <p className="kicker">Case report</p>
                <h3>{caseDetail.title}</h3>
                {scorecard ? (
                  <ul className="stamps">
                    <li><strong>Evidence</strong><span>{scorecard.evidenceDiscovered} / {scorecard.totalEvidence}</span></li>
                    <li><strong>Suspects interviewed</strong><span>{scorecard.suspectsInterviewed} / {scorecard.totalSuspects}</span></li>
                    <li><strong>Clues</strong><span>{scorecard.cluesFound} / {scorecard.totalClues}</span></li>
                    <li><strong>Progress</strong><span>{scorecard.discoveryPercent}%</span></li>
                    {scorecard.finalScorePercent !== null && <li><strong>Final score</strong><span>{scorecard.finalScorePercent}%</span></li>}
                  </ul>
                ) : <p>No scorecard has been opened for this investigation yet.</p>}
                {(scorecard?.attempts ?? []).map(attempt => (
                  <p key={attempt.number} className="verdict">{attempt.correct ? 'Right' : 'Wrong'} — {attempt.suspectName}: {attempt.reason}</p>
                ))}
                {scorecard?.revealedCulprit && <p className="verdict">It was {scorecard.revealedCulprit}.</p>}
                {(scorecard && isDone(scorecard.status)) || investigation.accusedSuspectId ? null : (
                  <form onSubmit={fileAccusation}>
                    <p className="meta">Guesses left: {3 - (scorecard?.attempts?.length ?? 0)}</p>
                    <label>Suspect
                      <select value={accusedId} onChange={e => setAccusedId(e.target.value)}>
                        {caseDetail.suspects.map(suspect => <option key={suspect.id} value={suspect.id}>{suspect.name}</option>)}
                      </select>
                    </label>
                    <label>Reason
                      <textarea value={motive} maxLength={200} onChange={e => setMotive(e.target.value)} />
                    </label>
                    <button type="submit" disabled={busy}>File the guess</button>
                  </form>
                )}
              </article>
            )}
          </div>
        </Notebook>
      )}
    </section>
  )
}
