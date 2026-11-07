import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { ApiError, createInvestigation, getCase, listCases, listInvestigations, type CaseDetail, type CaseSummary } from '../api'
import { failure, portraitFor } from './format'
import { Notebook, Status } from './Notebook'

const sameId = (left?: string | null, right?: string | null) =>
  !!left && !!right && left.toLowerCase() === right.toLowerCase()

export function Cases() {
  const [cases, setCases] = useState<CaseSummary[]>()
  const [error, setError] = useState<string>()

  useEffect(() => {
    let cancelled = false
    listCases().then(value => { if (!cancelled) setCases(value) }).catch(e => { if (!cancelled) setError(failure(e)) })
    return () => { cancelled = true }
  }, [])

  return (
    <section>
      <h2 className="desk-title">Open files</h2>
      <Status error={error} loading={!cases && !error} />
      {cases?.length === 0 && <p className="slip">No cases are published yet.</p>}
      <div className="file-row">
        {cases?.map(item => (
          <Link key={item.id} className="file-card" to={`/cases/${item.id}`}>
            <strong>{item.title}</strong>
            <span>Victim: {item.victim}</span>
            <span>{item.difficulty} · {item.date}</span>
          </Link>
        ))}
      </div>
    </section>
  )
}

export function CaseBriefing() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const [data, setData] = useState<CaseDetail>()
  const [error, setError] = useState<string>()
  const [startError, setStartError] = useState<string>()
  const [existingId, setExistingId] = useState<string>()
  const [suspect, setSuspect] = useState(0)
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    let cancelled = false
    Promise.all([getCase(id), listInvestigations(false).catch(() => [])])
      .then(([detail, mine]) => {
        if (cancelled) return
        setData(detail)
        setExistingId(mine.find(item => sameId(item.caseId, id))?.investigationId)
      })
      .catch(e => { if (!cancelled) setError(failure(e)) })
    return () => { cancelled = true }
  }, [id])

  async function start() {
    setStartError(undefined)
    if (existingId) { navigate(`/investigations/${existingId}`); return }
    setBusy(true)
    try {
      const created = await createInvestigation(id)
      if (!created.investigationId) { setStartError('The investigation did not open.'); return }
      navigate(`/investigations/${created.investigationId}`)
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        const mine = await listInvestigations(false).catch(() => [])
        const found = mine.find(item => sameId(item.caseId, id))
        if (found?.investigationId) { navigate(`/investigations/${found.investigationId}`); return }
      }
      setStartError(failure(e))
    } finally {
      setBusy(false)
    }
  }

  const person = data?.suspects[suspect]

  return (
    <section>
      <Link className="back" to="/">All files</Link>
      <Status error={error} loading={!data && !error} />
      {data && (
        <Notebook kicker="Briefing" title={data.title}>
          <p className="lede">{data.description}</p>
          <p className="meta">Victim {data.victim} · {data.date} · {data.difficulty}</p>
          {person && (
            <article className="dossier">
              <img src={portraitFor(person.name)} alt="" />
              <div>
                <h3>{person.name}</h3>
                <p><span>Occupation</span> {person.occupation}</p>
                <p><span>Relationship</span> {person.relationshipToVictim}</p>
                {data.suspects.length > 1 && (
                  <div className="pager">
                    <button type="button" onClick={() => setSuspect(index => (index + data.suspects.length - 1) % data.suspects.length)}>Previous</button>
                    <button type="button" onClick={() => setSuspect(index => (index + 1) % data.suspects.length)}>Next</button>
                  </div>
                )}
              </div>
            </article>
          )}
          <div className="slips">
            {data.locations.map(location => (
              <article key={location.id} className="slip">
                <strong>{location.name}</strong>
                <span>{location.description}</span>
              </article>
            ))}
          </div>
          <button className="seal" type="button" onClick={start} disabled={busy}>
            {existingId ? 'Continue the investigation' : 'Take the case'}
          </button>
          {startError && <p role="alert" className="ink-error">{startError}</p>}
        </Notebook>
      )}
    </section>
  )
}
