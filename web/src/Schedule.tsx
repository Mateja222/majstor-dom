import type { Segment } from './api'
import { duration, longDate, plural, timeOf } from './format'

const minutesOf = (s: Segment) => (new Date(s.endsAt).getTime() - new Date(s.startsAt).getTime()) / 60000

export function byDay(segments: Segment[]) {
  const days = new Map<string, Segment[]>()
  for (const s of segments) {
    const d = s.startsAt.slice(0, 10)
    days.set(d, [...(days.get(d) ?? []), s])
  }
  return [...days]
}
export const workDays = (segments: Segment[]) => plural(byDay(segments).length, 'radni dan', 'radna dana', 'radnih dana')

/** Raspored posla po danima, sa pauzama i satima rada. */
export function Schedule({ segments }: { segments: Segment[] }) {
  return (
    <ol className="schedule">
      {byDay(segments).map(([date, parts]) => (
        <li key={date}>
          <span>{longDate(date)}</span>
          <span>{parts.map(p => `${timeOf(p.startsAt)} do ${timeOf(p.endsAt)}`).join(' i ')}</span>
          <small>{duration(parts.reduce((n, p) => n + minutesOf(p), 0))}</small>
        </li>
      ))}
    </ol>
  )
}
