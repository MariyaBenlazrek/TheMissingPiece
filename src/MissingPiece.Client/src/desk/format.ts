const namedPortraits: Record<string, string> = {
  james: '/art/james.jpg',
  'margaret blackwood': '/art/margaret.jpg',
  'edward blackwood': '/art/edward.jpg',
  'dr. helen crowe': '/art/helen.jpg',
  'clara voss': '/art/clara.jpg',
  'thomas reed': '/art/thomas.jpg',
  'agnes pike': '/art/agnes.jpg',
  'walter hale': '/art/walter.jpg',
}

const fallbackPortraits = ['/art/bust-a.jpg', '/art/bust-b.jpg', '/art/bust-c.jpg']

function hash(id: string) {
  let h = 2166136261
  for (const char of id) h = Math.imul(h ^ char.charCodeAt(0), 16777619)
  return h >>> 0
}

export function portraitFor(name: string) {
  const key = name.trim().toLowerCase()
  return namedPortraits[key] ?? fallbackPortraits[hash(key) % fallbackPortraits.length]
}

export function scatter(id: string) {
  const n = hash(id)
  return {
    rotate: (n % 9) - 4,
    top: `${6 + (n % 48)}%`,
    left: `${(n >> 8) % 58}%`,
  }
}

export const speakerName = (speaker: number | string, suspectName: string) =>
  speaker === 1 || speaker === 'Suspect' ? suspectName : 'You'

export const isSuspect = (speaker: number | string) => speaker === 1 || speaker === 'Suspect'

export const isDone = (status: number | string) => status === 1 || status === 'Completed'

export function when(iso: string) {
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return iso
  return date.toLocaleString(undefined, { month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit' })
}

export function failure(error: unknown) {
  return error instanceof Error ? error.message : 'Something went wrong'
}
