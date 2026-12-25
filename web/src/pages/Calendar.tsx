import { useState } from 'react'
import { Link } from 'react-router-dom'
import type { BookingRequest, Calendar } from '../api'
import { addDays, dayOf, duration, kilometers, plural, fromMinutes, longDate, mondayOf, parseDate, shortDate, statusNames, timeOf, toMinutes, today, weekdayShort } from '../format'
import { useData, useMedia } from '../hooks'
import { OsmNote } from '../Address'
import { Loading } from '../ui'
import { Icon } from '../Icon'

const HOUR = 56

/** Deo događaja koji pada u dati dan, u minutima; null ako ga nema. */
function clip(date: string, start: string, end: string): [number, number] | null {
  if (start.slice(0, 10) > date || end.slice(0, 10) < date) return null
  const a = start.slice(0, 10) < date ? 0 : toMinutes(timeOf(start))
  const b = end.slice(0, 10) > date ? 1440 : toMinutes(timeOf(end))
  return b > a ? [a, b] : null
}

/** Delovi jednog posla u datom danu; posao kroz više dana se vidi u svakom od njih. */
const spansOn = (date: string, r: BookingRequest) => r.segments.map(s => clip(date, s.startsAt, s.endsAt)).filter(s => s !== null)

/** Preklopljeni zahtevi stoje jedan pored drugog. */
function layout(events: { r: BookingRequest; span: [number, number] }[]) {
  const result: { r: BookingRequest; span: [number, number]; lane: number; lanes: number }[] = []
  let cluster: typeof result = [], ends: number[] = []
  const close = () => { cluster.forEach(e => (e.lanes = ends.length)); result.push(...cluster); cluster = []; ends = [] }
  for (const e of [...events].sort((a, b) => a.span[0] - b.span[0])) {
    if (cluster.length && ends.every(x => x <= e.span[0])) close()
    let lane = ends.findIndex(x => x <= e.span[0])
    if (lane < 0) lane = ends.length
    ends[lane] = e.span[1]
    cluster.push({ ...e, lane, lanes: 1 })
  }
  close()
  return result
}

export function CalendarPage() {
  const [week, setWeek] = useState(mondayOf(today()))
  const [selected, setSelected] = useState(today())
  const narrow = useMedia('(max-width: 800px)')
  const { data, error, reload } = useData<Calendar>(`/me/craftsman/calendar?from=${week}&to=${addDays(week, 6)}`, 20000)

  const dates = Array.from({ length: 7 }, (_, i) => addDays(week, i))
  const move = (to: string) => { const m = mondayOf(to); setWeek(m); setSelected(m === mondayOf(today()) ? today() : m) }
  const shown = narrow ? [selected] : dates

  // Raspon sati obuhvata radno vreme i sve što je zakazano van njega.
  const spans = data ? [
    ...data.workingHours.map(w => [toMinutes(w.start), toMinutes(w.end)]),
    ...dates.flatMap(d => data.requests.flatMap(r => spansOn(d, r))),
  ] : []
  const first = Math.floor(Math.min(480, ...spans.map(s => s[0])) / 60) * 60
  const last = Math.ceil(Math.max(960, ...spans.map(s => s[1])) / 60) * 60
  const y = (m: number) => ((Math.min(Math.max(m, first), last) - first) / 60) * HOUR
  const hours = Array.from({ length: (last - first) / 60 }, (_, i) => first / 60 + i)

  return (
    <div className="stack">
      <section className="block">
      <div className="section-head">
        <h1><Icon name="calendar" />{shortDate(week)} do {shortDate(addDays(week, 6))}</h1>
        <div className="step">
          <button className="quiet" onClick={() => move(addDays(week, -7))}>Prethodna nedelja</button>
          <button className="quiet" onClick={() => move(today())}>Danas</button>
          <button className="quiet" onClick={() => move(addDays(week, 7))}>Sledeća nedelja</button>
        </div>
      </div>
      {!data ? <Loading error={error} retry={reload} /> : <>
        {narrow && (
          <div className="dates week" role="group" aria-label="Dan">
            {dates.map(d => {
              const n = data.requests.filter(r => spansOn(d, r).length).length
              return (
                <button key={d} aria-pressed={d === selected} onClick={() => setSelected(d)} aria-label={`${longDate(d)}, zahteva: ${n}`}>
                  <span>{weekdayShort(d)}</span><b>{parseDate(d).getDate()}</b><i className={n ? 'dot on' : 'dot'} />
                </button>
              )
            })}
          </div>
        )}
        <div className="week-grid" style={{ gridTemplateColumns: `44px repeat(${shown.length}, minmax(0, 1fr))` }}>
          {!narrow && <><div />{dates.map(d => (
            <div key={d} className={d === today() ? 'day-head now' : 'day-head'}><span>{weekdayShort(d)}</span> <b>{parseDate(d).getDate()}</b></div>
          ))}</>}
          <div className="axis" style={{ height: y(last) }} aria-hidden="true">
            {hours.map(h => <span key={h} style={{ top: y(h * 60) }}>{h}</span>)}
          </div>
          {shown.map(d => (
            <div key={d} className="day" style={{ height: y(last), backgroundSize: `100% ${HOUR}px` }} role="list" aria-label={longDate(d)}>
              {data.workingHours.filter(w => w.day === dayOf(d)).map(w => (
                <div key={w.start} className="work" style={{ top: y(toMinutes(w.start)), height: y(toMinutes(w.end)) - y(toMinutes(w.start)) }} />
              ))}
              {data.timeOffs.map(t => {
                const s = clip(d, t.startsAt, t.endsAt)
                return s && y(s[1]) > y(s[0]) && (
                  <div key={t.id} className="off" role="listitem" style={{ top: y(s[0]), height: y(s[1]) - y(s[0]) }}><span>{t.reason || 'Ne radim'}</span></div>
                )
              })}
              {data.drives.filter(v => v.startsAt.startsWith(d) && v.minutes > 0).map(v => {
                const s = toMinutes(timeOf(v.startsAt))
                return (
                  <div key={`${v.fromRequestId}-${v.toRequestId}`} className="drive" role="listitem" title={`Vožnja oko ${duration(v.minutes)}, ${kilometers(v.km)}`}
                    style={{ top: y(s), height: Math.max(y(s + v.minutes) - y(s), 15) }}>vožnja {duration(v.minutes)}</div>
                )
              })}
              {layout(data.requests.flatMap(r => spansOn(d, r).map(span => ({ r, span })))).map(({ r, span, lane, lanes }) => (
                <div key={`${r.id}-${span[0]}`} role="listitem">
                  <Link to={`/zahtevi/${r.id}`} className={`event ${r.status}`}
                    title={`${r.serviceName}, ${r.clientName}, ${statusNames[r.status]}`}
                    style={{ top: y(span[0]) + 1, height: Math.max(y(span[1]) - y(span[0]) - 2, 20), left: `${(lane / lanes) * 100}%`, width: `calc(${100 / lanes}% - 3px)` }}>
                    <b>{fromMinutes(span[0])}</b> {r.serviceName}<small>{r.clientName}</small>
                  </Link>
                </div>
              ))}
            </div>
          ))}
        </div>
        <ul className="legend">
          <li><i className="event Approved" />Odobreno</li>
          <li><i className="event Pending" />Čeka vaš odgovor ili dogovor</li>
          <li><i className="drive" />Vožnja do sledećeg posla</li>
          <li><i className="off" />Ne radite</li>
        </ul>
        <p>Radno vreme i slobodne dane menjate u <Link to="/moj-profil">profilu</Link>.</p>
      </>}
      </section>
        {data && data.routes.length > 0 && (
          <section className="block routes">
            <h2><Icon name="route" />Putanje po danima</h2>
            <ul className="rows">
              {data.routes.map(v => (
                <li key={v.date} className="row service-row">
                  <span><strong>{longDate(v.date)}</strong><small>{plural(v.stops, 'adresa', 'adrese', 'adresa')}{v.minutes > 0 && `, oko ${duration(v.minutes)} vožnje, ${kilometers(v.km)}`}</small></span>
                  <a href={v.mapUrl} target="_blank" rel="noreferrer">Otvori u Google mapama</a>
                </li>
              ))}
            </ul>
            <OsmNote />
          </section>
        )}
    </div>
  )
}
