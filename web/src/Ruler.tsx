import { useEffect, useRef } from 'react'
import { fromMinutes, toMinutes } from './format'

const HOUR = 88 // px; pola sata je 44 px, dovoljno za prst

/**
 * Dan kao drveni metar: brojevi su sati, žuto je slobodno za početak posla,
 * a izabrani termin pokriva trajanje posla, najviše do kraja radnog dana.
 */
export function Ruler({ from, to, starts, duration, split, pickedEnd, value, onChange }: {
  from: number; to: number; starts: string[]; duration: number; split: boolean; pickedEnd: number | null; value: string | null; onChange: (start: string) => void
}) {
  const scroller = useRef<HTMLDivElement>(null)
  const first = Math.floor(from / 60) * 60
  const last = Math.ceil(to / 60) * 60
  const x = (min: number) => ((min - first) / 60) * HOUR
  const hours = Array.from({ length: (last - first) / 60 + 1 }, (_, i) => first + i * 60)
  const selected = value ? toMinutes(value) : null
  const end = selected === null ? 0 : pickedEnd ?? Math.min(selected + duration, split ? to : Infinity)

  // Na telefonu prvi slobodan termin mora biti vidljiv bez traženja.
  const firstFree = starts[0]
  useEffect(() => {
    if (firstFree) scroller.current?.scrollTo({ left: Math.max(0, x(toMinutes(firstFree)) - 24) })
  }, [firstFree, first])

  return (
    <div className="ruler" ref={scroller}>
      <div className="ruler-body" style={{ width: x(last) + 1 }} role="group" aria-label="Početak termina">
        {starts.map(s => {
          const start = s.slice(0, 5), m = toMinutes(s)
          return (
            <button key={s} type="button" className="ruler-slot" style={{ left: x(m), width: HOUR / 2 }}
              aria-pressed={value === start} aria-label={split ? `${start}, početak posla` : `${start} do ${fromMinutes(m + duration)}`}
              onClick={() => onChange(start)} />
          )
        })}
        {selected !== null && (
          <div className="ruler-pick" style={{ left: x(selected), width: x(end) - x(selected), ...(end - selected > 150 && { justifyItems: 'start', paddingLeft: 14 }) }}>
            {fromMinutes(selected)}{end - selected >= 90 && <> do {fromMinutes(end)}</>}
          </div>
        )}
        <div className="ruler-ticks" aria-hidden="true" />
        {hours.slice(0, -1).map(h => <span key={h} className="ruler-hour" style={{ left: x(h) }} aria-hidden="true">{h / 60}</span>)}
      </div>
    </div>
  )
}
