import { useEffect, useState, type FormEvent } from 'react'
import { ApiError, getMe, saveMe, type UserProfile } from '../api'
import { failure } from './format'

export function ProfileCard() {
  const [profile, setProfile] = useState<UserProfile>()
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [error, setError] = useState<string>()
  const [saved, setSaved] = useState(false)

  useEffect(() => {
    getMe().then(value => { setProfile(value); setName(value.displayName); setEmail(value.email) })
      .catch((e: unknown) => { if (!(e instanceof ApiError && e.status === 404)) setError(failure(e)) })
  }, [])

  async function submit(e: FormEvent) {
    e.preventDefault()
    setError(undefined)
    setSaved(false)
    if (!name.trim() || !/^\S+@\S+\.\S+$/.test(email)) { setError('Enter a display name and a valid email.'); return }
    try {
      setProfile(await saveMe(name.trim(), email.trim()))
      setSaved(true)
    } catch (err) {
      setError(failure(err))
    }
  }

  return (
    <section className="profile-card">
      <p className="kicker">Detective</p>
      <h2>Your card {profile && <small>{profile.role}</small>}</h2>
      <form onSubmit={submit}>
        <label>Display name <input value={name} onChange={e => setName(e.target.value)} maxLength={50} /></label>
        <label>Email <input type="email" value={email} onChange={e => setEmail(e.target.value)} /></label>
        <button type="submit">Save</button>
      </form>
      {error && <p role="alert" className="ink-error">{error}</p>}
      {saved && <p className="saved">Saved in the file.</p>}
    </section>
  )
}
