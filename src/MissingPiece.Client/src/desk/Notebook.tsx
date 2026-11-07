import type { ReactNode } from 'react'

export function Status({ error, loading }: { error?: string; loading: boolean }) {
  if (error) return <p role="alert" className="ink-error">{error}</p>
  if (loading) return <p className="waiting">Turning the page…</p>
  return null
}

export function Notebook({ kicker, title, children }: { kicker: string; title: string; children: ReactNode }) {
  return (
    <article className="notebook">
      <div className="rings" aria-hidden="true">{Array.from({ length: 8 }, (_, i) => <span key={i} />)}</div>
      <div className="sheet">
        <p className="kicker">{kicker}</p>
        <h2>{title}</h2>
        {children}
      </div>
    </article>
  )
}

export function Tabs({ tabs, tab, onTab }: { tabs: { id: string; label: string }[]; tab: string; onTab: (id: string) => void }) {
  return (
    <div className="tabs" role="tablist">
      {tabs.map(item => (
        <button key={item.id} type="button" role="tab" id={`tab-${item.id}`} aria-selected={tab === item.id} onClick={() => onTab(item.id)}>
          {item.label}
        </button>
      ))}
    </div>
  )
}
