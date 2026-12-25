import type { BookingRequest, Day, Service, Status, Unit } from './api'

const locale = 'sr-Latn-RS'
export const days: Day[] = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday']
export const dayNames: Record<Day, string> = {
  Monday: 'Ponedeljak', Tuesday: 'Utorak', Wednesday: 'Sreda', Thursday: 'Četvrtak',
  Friday: 'Petak', Saturday: 'Subota', Sunday: 'Nedelja',
}

export const statusNames: Record<Status, string> = {
  Pending: 'Čeka odgovor', InDiscussion: 'U dogovoru', Approved: 'Odobreno',
  Rejected: 'Odbijeno', Cancelled: 'Otkazano', Completed: 'Završeno',
}

const pad = (n: number) => String(n).padStart(2, '0')
export const isoDate = (d: Date) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
/** Datum bez vremena, u podne, da pomeranje sata ne promeni dan. */
export const parseDate = (iso: string) => new Date(iso.slice(0, 10) + 'T12:00:00')
export const addDays = (iso: string, n: number) => { const d = parseDate(iso); d.setDate(d.getDate() + n); return isoDate(d) }
export const today = () => isoDate(new Date())
export const dayOf = (iso: string): Day => days[(parseDate(iso).getDay() + 6) % 7]
export const mondayOf = (iso: string) => addDays(iso, -((parseDate(iso).getDay() + 6) % 7))

export const toMinutes = (time: string) => { const [h, m] = time.split(':').map(Number); return h * 60 + m }
export const fromMinutes = (m: number) => `${pad(Math.floor(m / 60))}:${pad(m % 60)}`
export const timeOf = (iso: string) => iso.slice(11, 16)

export const longDate = (iso: string) =>
  parseDate(iso).toLocaleDateString(locale, { weekday: 'long', day: 'numeric', month: 'long' })
export const shortDate = (iso: string) => parseDate(iso).toLocaleDateString(locale, { day: 'numeric', month: 'short' })
export const weekdayShort = (iso: string) => dayNames[dayOf(iso)].slice(0, 3).toLowerCase()

/** "ponedeljak, 28. decembar, 09:00 do 10:30" */
export const slotText = (start: string, end: string) =>
  start.slice(0, 10) === end.slice(0, 10)
    ? `${longDate(start)}, ${timeOf(start)} do ${timeOf(end)}`
    : `${longDate(start)} ${timeOf(start)} do ${longDate(end)} ${timeOf(end)}`

/** Posao van ponude do prihvaćene ponude ima samo željeni dan. */
export const whenText = (r: BookingRequest) =>
  r.segments.length ? slotText(r.startsAt, r.endsAt) : `Željeni dan: ${longDate(r.startsAt)}`

export const monthYear = (utc: string) => new Date(utc).toLocaleDateString(locale, { month: 'long', year: 'numeric' })

export const messageTime = (utc: string) =>
  new Date(utc).toLocaleString(locale, { day: 'numeric', month: 'numeric', hour: '2-digit', minute: '2-digit' })

export function duration(min: number) {
  const h = Math.floor(min / 60), m = min % 60
  return [h && `${h} h`, m && `${m} min`].filter(Boolean).join(' ')
}
export const price = (n: number | null) => (n === null ? 'Cena po dogovoru' : n === 0 ? 'Besplatno' : `od ${n.toLocaleString(locale)} RSD`)

export const unitNames: Record<Unit, string> = { SquareMeter: 'm²', Meter: 'm', Piece: 'kom' }
export const money = (n: number) => `${n.toLocaleString(locale)} RSD`
export const ratingText = (n: number) => n.toLocaleString(locale, { minimumFractionDigits: 1, maximumFractionDigits: 1 })
/** Za poređenje bez kvačica: "Čačak" i "cacak" su isto. */
export const plain = (s: string) => s.toLowerCase().replaceAll('đ', 'dj').normalize('NFD').replace(/\p{M}/gu, '')
export const kilometers = (n: number) => `${n.toLocaleString(locale, { maximumFractionDigits: 1 })} km`
export const amount = (n: number, unit: Unit) => `${n.toLocaleString(locale)} ${unitNames[unit]}`
export const servicePrice = (s: Service) => s.unit === null ? price(s.priceFrom)
  : s.pricePerUnit === null ? 'Cena po dogovoru' : `${money(s.pricePerUnit)} po ${unitNames[s.unit]}`
export const serviceTime = (s: Service) => s.unit === null ? `oko ${duration(s.durationMinutes)}` : 'po količini'

/** Isti obračun kao na serveru (WorkPlanner.Calculate); ovde služi samo za primer dok majstor kuca. */
export function calculate(base: number, prep: number, perUnit: number | null, minutes: number, quantity: number) {
  return { minutes: Math.max(15, Math.ceil((prep + quantity * minutes) / 15) * 15), price: perUnit === null ? null : Math.round(base + quantity * perUnit) }
}

/** 1 godina, 2 godine, 5 godina */
export function plural(n: number, one: string, few: string, many: string) {
  const d = n % 10, h = n % 100
  if (d === 1 && h !== 11) return `${n} ${one}`
  if (d >= 2 && d <= 4 && (h < 12 || h > 14)) return `${n} ${few}`
  return `${n} ${many}`
}
export const experience = (n: number) => (n > 0 ? plural(n, 'godina', 'godine', 'godina') + ' iskustva' : '')
