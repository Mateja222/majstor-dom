import { useEffect, useRef, useState, type ChangeEvent, type FormEvent } from 'react'
import { Link, useLocation, useParams } from 'react-router-dom'
import { api, type BookingRequest, type Message, type Neighbour, type RequestTravel } from '../api'
import { amount, duration, isoDate, kilometers, messageTime, money, slotText, timeOf, today, whenText } from '../format'
import { useAction, useData, useSession } from '../hooks'
import { OsmNote } from '../Address'
import { Gallery, maxRequestPhotos, uploadRequestPhotos, useRequestPhotos } from '../Photos'
import { RequestReview } from '../Reviews'
import { Schedule, workDays } from '../Schedule'
import { ErrorNote, Field, Input, Loading, StatusTag, TimeSelect } from '../ui'
import { Icon } from '../Icon'

export function RequestPage() {
  const { id } = useParams()
  const { user } = useSession()
  const photoError = (useLocation().state as { photoError?: string } | null)?.photoError
  const { data: r, error, reload, set } = useData<BookingRequest>(`/requests/${id}`, 5000)
  if (!r) return <Loading error={error} retry={reload} />

  const craftsman = user!.role === 'Craftsman'
  const phone = craftsman ? r.clientPhone : r.craftsmanPhone
  return (
    <>
      <p><Link to="/zahtevi" className="back">Svi zahtevi</Link></p>
      <header className="request-head">
        <h1>{r.serviceName}</h1>
        <StatusTag status={r.status} />
      </header>
      {photoError && <p className="notice" role="alert">Zahtev je poslat. {photoError} Možete da ih dodate ovde.</p>}
      <div className="split request">
        <div>
          <section className="block">
          <h2><Icon name="info" />Detalji posla</h2>
          <dl className="facts">
            <div><dt>Termin</dt><dd>{r.segments.length > 1
              ? <>{workDays(r.segments)}, ukupno {duration(r.durationMinutes)} rada<Schedule segments={r.segments} /></>
              : <>{whenText(r)}{r.segments.length === 0 && <small>Tačan termin predlaže majstor.</small>}</>}</dd></div>
            {r.quantity !== null && r.unit && <div><dt>Količina</dt><dd>{amount(r.quantity, r.unit)}</dd></div>}
            {r.estimatedPrice !== null && <div><dt>{r.isPriceAgreed ? 'Dogovorena cena' : 'Okvirna cena'}</dt><dd>{!r.isPriceAgreed && r.quantity === null && r.estimatedPrice > 0 && 'od '}{r.estimatedPrice === 0 ? 'Besplatno' : money(r.estimatedPrice)}</dd></div>}
            <div><dt>{craftsman ? 'Klijent' : 'Majstor'}</dt>
              <dd>{craftsman ? r.clientName : <Link to={`/majstor/${r.craftsmanId}`}>{r.craftsmanName}</Link>}
                {phone && <>, <a href={`tel:${phone.replace(/[^\d+]/g, '')}`}>{phone}</a></>}</dd></div>
            <div><dt>Adresa</dt><dd>{r.address}</dd></div>
            <div><dt>Opis posla</dt><dd className="pre">{r.description}</dd></div>
            {r.statusReason && <div><dt>Razlog</dt><dd className="pre">{r.statusReason}</dd></div>}
          </dl>
          </section>
          <RequestPhotos r={r} craftsman={craftsman} onChange={() => reload(true)} />
          {craftsman && !['Rejected', 'Cancelled'].includes(r.status) && <Travel r={r} />}
          <RequestReview key={r.review ? 'ima' : 'nema'} r={r} craftsman={craftsman} onChange={() => reload(true)} />
          <Actions r={r} craftsman={craftsman} onChange={set} onError={() => reload(true)} />
        </div>
        <Chat r={r} userId={user!.id} onSent={() => reload(true)} />
      </div>
    </>
  )
}

function RequestPhotos({ r, craftsman, onChange }: { r: BookingRequest; craftsman: boolean; onChange: () => void }) {
  const { photos, error } = useRequestPhotos(r.id, r.photoIds)
  const action = useAction()
  const editable = !craftsman && !['Rejected', 'Cancelled', 'Completed'].includes(r.status)
  if (r.photoIds.length === 0 && !editable) return null
  const left = maxRequestPhotos - r.photoIds.length
  const pick = (e: ChangeEvent<HTMLInputElement>) => {
    const all = Array.from(e.target.files ?? [])
    e.target.value = ''
    if (!all.length) return
    action.run(async () => {
      const problem = await uploadRequestPhotos(r.id, all.slice(0, left))
      onChange()
      if (problem) throw new Error(problem)
      if (all.length > left) throw new Error(`Dodato je prvih ${left}. Uz zahtev može najviše ${maxRequestPhotos} slika.`)
    })
  }
  const remove = (id: number) => {
    if (confirm('Ukloniti sliku?')) action.run(async () => { await api.delete(`/requests/${r.id}/photos/${id}`); onChange() })
  }
  return (
    <section className="block request-photos">
      <h2><Icon name="photo" />{craftsman ? 'Slike od klijenta' : 'Slike za majstora'}</h2>
      {r.photoIds.length === 0 ? <p>Slika kvara ili prostora pomaže majstoru da proceni posao.</p>
        : photos.length > 0 && <Gallery photos={photos} label="Slika uz zahtev" onRemove={editable ? remove : undefined} />}
      {editable && left > 0 && (
        <label className={action.busy ? 'upload outline off' : 'upload outline'}>{action.busy ? 'Šaljem…' : 'Dodaj slike'}
          <input type="file" accept="image/*" multiple disabled={action.busy} onChange={pick} /></label>
      )}
      <ErrorNote>{action.error || error}</ErrorNote>
    </section>
  )
}

function Travel({ r }: { r: BookingRequest }) {
  const { data } = useData<RequestTravel>(`/requests/${r.id}/travel?v=${r.status}-${r.startsAt}`)
  if (!data) return null
  const drive = (minutes: number | null, km: number | null) =>
    minutes === null || km === null ? 'vreme puta nije poznato' : km === 0 ? 'ista adresa' : `oko ${duration(minutes)} vožnje, ${kilometers(km)}`
  const job = (n: Neighbour) => <><Link to={`/zahtevi/${n.requestId}`}>{n.serviceName}</Link>, {n.address}</>
  return (
    <section className="block travel">
      <h2><Icon name="route" />Put</h2>
      <ul>
        {data.previous && <li>Pre toga u {timeOf(data.previous.at)} završavate: {job(data.previous)}<strong>{drive(data.previous.minutes, data.previous.km)}</strong></li>}
        {!data.previous && data.baseMinutes !== null && <li>Od vaše polazne adrese<strong>{drive(data.baseMinutes, data.baseKm)}</strong></li>}
        {data.next && <li>Posle toga u {timeOf(data.next.at)} počinjete: {job(data.next)}<strong>{drive(data.next.minutes, data.next.km)}</strong></li>}
        {!data.place ? <li>Adresa nije proverena na mapi, pa put procenite sami.</li>
          : data.place.isApproximate && <li>Ulica nije nađena; računa se od mesta {data.place.label}.</li>}
      </ul>
      <a className="button outline" href={data.mapUrl} target="_blank" rel="noreferrer">Otvori putanju u Google mapama</a>
      <p><OsmNote /></p>
    </section>
  )
}

function Actions({ r, craftsman, onChange, onError }: {
  r: BookingRequest; craftsman: boolean; onChange: (r: BookingRequest) => void; onError: () => void
}) {
  const [panel, setPanel] = useState<'reject' | 'cancel' | 'propose' | null>(null)
  const { busy, error, code, run, setError } = useAction()
  const [proposal, setProposal] = useState<object>()
  const open = r.status === 'Pending' || r.status === 'InDiscussion'
  // Posao van ponude još nema dogovoren termin ni cenu.
  const quote = r.segments.length === 0
  const started = new Date(r.startsAt) <= new Date()

  // Kad se status promeni (i sa druge strane), otvoreni obrazac više nema smisla.
  useEffect(() => setPanel(null), [r.status])

  const act = async (path: string, body?: unknown) => {
    const ok = await run(async () => onChange(await api.post<BookingRequest>(`/requests/${r.id}/${path}`, body)))
    if (ok) setPanel(null); else onError()
  }
  const show = (p: typeof panel) => { setError(''); setPanel(p) }
  if (!open && r.status !== 'Approved') return null
  // Kad termin počne, klijent više nema šta da menja.
  if (r.status === 'Approved' && !craftsman && started) return null

  return (
    <section className="block actions">
      <h2><Icon name="check" />{r.proposedStartsAt ? (quote ? 'Ponuda majstora' : 'Predlog drugog termina') : quote && craftsman ? 'Pošaljite ponudu' : open && craftsman ? 'Odgovorite na zahtev' : 'Upravljanje terminom'}</h2>
      {r.proposedStartsAt && (
        <div className="proposal">
          <p>{craftsman ? (quote ? 'Ponudili ste:' : 'Predložili ste drugi termin:') : quote ? 'Majstor nudi:' : 'Majstor predlaže drugi termin:'}</p>
          <strong>{slotText(r.proposedStartsAt, r.proposedEndsAt!)}</strong>
          {(quote || r.proposedPrice !== null) && <p className="offer-price">{r.proposedPrice === null ? 'Cena po dogovoru' : r.proposedPrice === 0 ? 'Besplatno' : money(r.proposedPrice)}</p>}
          {r.proposedSegments.length > 1 && <Schedule segments={r.proposedSegments} />}
          {craftsman ? <p>Čeka se odgovor klijenta.</p> : (
            <div className="buttons">
              <button disabled={busy} onClick={() => act('accept-proposal')}>{quote ? 'Prihvati ponudu' : 'Prihvati termin'}</button>
              <button className="quiet" disabled={busy} onClick={() => act('decline-proposal')}>Ne odgovara mi</button>
            </div>
          )}
        </div>
      )}

      {quote && !r.proposedStartsAt && <p>{craftsman ? 'Klijent je opisao posao kog nema u vašoj ponudi. Pošaljite mu termin i cenu, ili ga prvo pitajte za detalje u razgovoru.' : 'Kad majstor pošalje ponudu sa cenom i terminom, ovde je prihvatate ili odbijate.'}</p>}

      {panel === null && (
        <div className="buttons">
          {open && craftsman && <>
            {!r.proposedStartsAt && !quote && <button disabled={busy} onClick={() => act('approve')}>Odobri termin</button>}
            <button className={quote && !r.proposedStartsAt ? undefined : 'quiet'} onClick={() => show('propose')}>{!quote ? 'Predloži drugi termin' : r.proposedStartsAt ? 'Izmeni ponudu' : 'Napravi ponudu'}</button>
            <button className="quiet danger" onClick={() => show('reject')}>Odbij</button>
          </>}
          {r.status === 'Approved' && craftsman && started && <button disabled={busy} onClick={() => act('complete')}>Označi kao završeno</button>}
          {((r.status === 'Approved' && !started) || (open && !craftsman)) &&
            <button className="quiet danger" onClick={() => show('cancel')}>{open ? 'Otkaži zahtev' : 'Otkaži termin'}</button>}
        </div>
      )}

      {(panel === 'reject' || panel === 'cancel') && (
        <form onSubmit={e => { e.preventDefault(); act(panel, { reason: String(new FormData(e.currentTarget).get('reason')).trim() || null }) }}>
          <Field label="Razlog (nije obavezno)" hint="Druga strana će ga videti.">
            <textarea name="reason" rows={2} maxLength={500} autoFocus />
          </Field>
          <div className="buttons">
            <button className="danger-fill" disabled={busy}>{panel === 'reject' ? 'Odbij zahtev' : open ? 'Otkaži zahtev' : 'Otkaži termin'}</button>
            <button type="button" className="quiet" onClick={() => show(null)}>Nazad</button>
          </div>
        </form>
      )}
      {panel === 'propose' && <Propose r={r} busy={busy} onSubmit={b => { setProposal(b); act('propose-time', b) }} onBack={() => show(null)} />}
      <ErrorNote>{error}</ErrorNote>
      {craftsman && code === 'travel' && (panel === null || panel === 'propose') && (
        <div className="buttons">
          <button className="quiet" disabled={busy} onClick={() => (panel === 'propose'
            ? act('propose-time', { ...proposal, ignoreTravel: true }) : act('approve?ignoreTravel=true'))}>
            {panel === 'propose' ? 'Stižem, ipak predloži' : 'Stižem, ipak odobri'}
          </button>
        </div>
      )}
    </section>
  )
}

function Propose({ r, busy, onSubmit, onBack }: { r: BookingRequest; busy: boolean; onSubmit: (b: object) => void; onBack: () => void }) {
  const quote = r.segments.length === 0
  const offered = r.proposedSegments.reduce((sum, s) => sum + (Date.parse(s.endsAt) - Date.parse(s.startsAt)) / 60000, 0)
  const current = quote ? offered || 120 : r.durationMinutes
  const time = quote ? r.proposedStartsAt ? timeOf(r.proposedStartsAt) : '09:00' : timeOf(r.startsAt)
  const [minutes, setMinutes] = useState(current)
  const [custom, setCustom] = useState(false)
  const options = [...new Set([15, 30, 45, 60, 90, 120, 150, 180, 240, 300, 360, 480, 600, 720, current])].sort((a, b) => a - b)
  const day = isoDate(new Date((quote && r.proposedStartsAt) || r.startsAt))
  return (
    <form onSubmit={e => {
      e.preventDefault()
      const v = Object.fromEntries(new FormData(e.currentTarget)) as Record<string, string>
      onSubmit({ startsAt: `${v.date}T${v.time}:00`, durationMinutes: minutes, price: v.price.trim() === '' ? null : Number(v.price), message: v.message.trim() || null })
    }}>
      <div className="inline">
        <Input label="Dan" name="date" type="date" min={today()} defaultValue={day < today() ? today() : day} required />
        <Field label="Početak"><TimeSelect name="time" current={time} defaultValue={time} /></Field>
        <Field label="Trajanje">
          <select value={custom ? 'custom' : minutes} onChange={e => { const c = e.target.value === 'custom'; setCustom(c); if (!c) setMinutes(Number(e.target.value)) }}>
            {options.map(m => <option key={m} value={m}>{duration(m)}</option>)}<option value="custom">Drugo…</option>
          </select>
        </Field>
        {custom && <Input label="Sati rada" type="number" min={0.25} max={200} step={0.25} defaultValue={minutes / 60} required onChange={e => setMinutes(Math.round(Number(e.target.value) * 60))} />}
      </div>
      <Input label={quote ? 'Cena, RSD' : 'Nova cena, RSD (nije obavezno)'} name="price" type="number" min={0} max={10000000} step="any" inputMode="decimal" defaultValue={r.proposedPrice ?? ''}
        hint={quote ? 'Ako ne možete da procenite, ostavite prazno. Klijentu piše „Cena po dogovoru”.' : 'Ako ostavite prazno, važi okvirna cena iz zahteva.'} />
      <p className="muted">{quote ? 'Ako posao ne stane u dan, nastavlja se sledećeg radnog dana.' : 'Posao koji sme da se deli prelazi na vaš sledeći radni dan.'} Ako počinje van radnog vremena, mora da se završi istog dana.</p>
      <Field label="Poruka klijentu (nije obavezno)"><textarea name="message" rows={2} maxLength={2000} /></Field>
      <div className="buttons">
        <button disabled={busy}>{quote ? 'Pošalji ponudu' : 'Pošalji predlog'}</button>
        <button type="button" className="quiet" onClick={onBack}>Nazad</button>
      </div>
    </form>
  )
}

function Chat({ r, userId, onSent }: { r: BookingRequest; userId: number; onSent: () => void }) {
  const { data, error, reload } = useData<Message[]>(`/requests/${r.id}/messages`, 4000)
  const [text, setText] = useState('')
  const send = useAction()
  const list = useRef<HTMLDivElement>(null)
  const count = data?.length ?? 0
  useEffect(() => { list.current?.scrollTo({ top: list.current.scrollHeight }) }, [count])

  const closed = ['Rejected', 'Cancelled', 'Completed'].includes(r.status)
  const lastRead = data?.findLast(m => m.senderId === userId && m.readAtUtc)?.id
  const submit = async (e?: FormEvent) => {
    e?.preventDefault()
    if (!text.trim()) return
    if (await send.run(() => api.post(`/requests/${r.id}/messages`, { text }))) { setText(''); reload(true); onSent() }
  }

  return (
    <section className="block chat">
      <h2><Icon name="chat" />Razgovor</h2>
      <div className="messages" ref={list} aria-live="polite" tabIndex={0} aria-label="Poruke">
        {!data ? <Loading error={error} retry={reload} />
          : count === 0 ? <p className="muted">{closed ? 'Nije bilo poruka.' : 'Pitajte ili dogovorite detalje pre dolaska.'}</p>
          : data.map(m => (
            <div key={m.id} className={m.senderId === userId ? 'message mine' : 'message'}>
              <p>{m.text}</p>
              <small>{messageTime(m.sentAtUtc)}{m.id === lastRead && ', pročitano'}</small>
            </div>
          ))}
      </div>
      {closed ? <p className="muted">Zahtev je zatvoren, pa se poruke više ne mogu slati.</p> : (
        <form onSubmit={submit}>
          <label className="sr-only" htmlFor="message">Poruka</label>
          <textarea id="message" rows={2} maxLength={2000} value={text} placeholder="Napišite poruku" onChange={e => setText(e.target.value)}
            onKeyDown={e => { if (e.key === 'Enter' && !e.shiftKey && !e.nativeEvent.isComposing) { e.preventDefault(); submit() } }} />
          <button disabled={send.busy || !text.trim()}>Pošalji</button>
        </form>
      )}
      <ErrorNote>{send.error}</ErrorNote>
    </section>
  )
}
