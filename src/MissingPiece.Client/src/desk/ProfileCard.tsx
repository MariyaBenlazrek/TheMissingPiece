import { useEffect, useState, type ChangeEvent, type FormEvent } from 'react'
import { ApiError, getMe, getPictureUrl, saveMe, uploadPicture, type UserProfile } from '../api'
import { failure } from './format'

const maxPictureBytes = 2 * 1024 * 1024 // mirrors the server; the server stays authoritative

export function ProfileCard() {
  const [profile, setProfile] = useState<UserProfile>()
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [error, setError] = useState<string>()
  const [saved, setSaved] = useState(false)
  const [picture, setPicture] = useState<string>()

  useEffect(() => {
    getMe().then(value => { setProfile(value); setName(value.displayName); setEmail(value.email) })
      .catch((e: unknown) => { if (!(e instanceof ApiError && e.status === 404)) setError(failure(e)) })
  }, [])

  // Re-fetch whenever the server says the picture changed; free the previous blob URL each time.
  useEffect(() => {
    if (!profile?.hasPicture) return
    let url: string | undefined
    let cancelled = false
    getPictureUrl().then(value => { url = value; if (cancelled) URL.revokeObjectURL(value); else setPicture(value) })
      .catch((e: unknown) => { if (!cancelled) setError(failure(e)) })
    return () => { cancelled = true; if (url) URL.revokeObjectURL(url) }
  }, [profile?.hasPicture, profile?.pictureUpdatedAt])

  async function choosePicture(e: ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0]
    e.target.value = ''
    if (!file) return
    setError(undefined)
    if (!['image/png', 'image/jpeg'].includes(file.type)) { setError('Choose a PNG or JPEG image.'); return }
    if (file.size > maxPictureBytes) { setError('The picture must be 2 MB or smaller.'); return }
    try { setProfile(await uploadPicture(file)) }
    catch (err) { setError(failure(err)) }
  }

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
      {profile && (
        <div className="avatar-row">
          {profile.hasPicture && picture ? <img className="avatar" src={picture} alt="Your profile" /> : <div className="avatar" aria-hidden="true" />}
          <label>Profile picture (PNG or JPEG, up to 2 MB)
            <input type="file" accept="image/png,image/jpeg" onChange={choosePicture} />
          </label>
        </div>
      )}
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
