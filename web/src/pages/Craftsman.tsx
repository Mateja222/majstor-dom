import { useEffect, useState, type FormEvent, type ReactNode } from 'react'
import { Link, useLocation, useNavigate, useParams, useSearchParams, type NavigateFunction } from 'react-router-dom'
import { api, type Availability, type BookingRequest, type Craftsman, type Plan, type Service } from '../api'
import { addDays, amount, dayNames, dayOf, days, duration, longDate, money, monthYear, parseDate, plural, servicePrice, serviceTime, slotText, timeOf, toMinutes, today, unitNames, weekdayShort } from '../format'
import { useAction, useData, useSession } from '../hooks'
import { AddressPicker, type AddressValue } from '../Address'
import { Avatar, Gallery, PhotoInput, uploadRequestPhotos } from '../Photos'
import { RatingLine, ReviewList } from '../Reviews'
import { Schedule, workDays } from '../Schedule'
import { Ruler } from '../Ruler'
import { ErrorNote, Field, Input, Loading, Verified } from '../ui'
import { Icon } from '../Icon'

/** Prihvata "62,5" i "62.5"; null ako nije ispravna količina. */
function parseQuantity(text: string): number | null {
  if (!/^\s*\d{1,6}([.,]\d{1,2})?\s*$/.test(text)) return null
  const n = Number(text.trim().replace(',', '.'))
  return n > 0 && n <= 100000 ? n : null
}

// Adresa ostaje upamćena dok je kartica otvorena, da se ne kuca ponovo posle prijave ili kod drugog majstora.
const addressKey = 'majstorbooking.address'
function loadAddress(city: string): AddressValue {
  try {
    const v = JSON.parse(sessionStorage.getItem(addressKey) ?? 'null') as AddressValue | null
    if (v?.address && v.place) return v
  } catch { /* privatni režim */ }
  return { address: '', city, place: null, unchecked: false }
}
function saveAddress(v: AddressValue) {
  try { sessionStorage.setItem(addressKey, JSON.stringify(v)) } catch { /* privatni režim */ }
}
const slotEnd = (iso: string) => `${longDate(iso)} u ${timeOf(iso)}`

export function CraftsmanPage() {
  const { id } = useParams()
  const { data: c, error, reload } = useData<Craftsman>(`/craftsmen/${id}`)
  const [params, setParams] = useSearchParams()
  if (!c) return <Loading error={error} retry={reload} />

  const custom = params.get('usluga') === 'drugo' || c.services.length === 0
  const service = custom ? undefined : c.services.find(s => s.id === Number(params.get('usluga'))) ?? (c.services.length === 1 ? c.services[0] : undefined)

  return (
    <>
      <header className="profile-head">
        <Avatar name={c.fullName} url={c.avatarUrl} size={168} />
        <div>
          <h1>{c.fullName}</h1>
          {c.isVerified && <Verified />}
          <p className="lead">{c.profession}, {c.city}</p>
          <p><a href="#recenzije" className="rating-link"><RatingLine rating={c.rating} count={c.ratingCounts.reduce((a, b) => a + b, 0)} /></a></p>
          <a href="#zakazivanje" className="button">{c.services.length > 0 ? 'Izaberite uslugu i termin' : 'Opišite posao'}</a>
        </div>
      </header>
      <div className="split">
        <div>
          {c.bio && <section className="block"><h2><Icon name="person" />O majstoru</h2><p className="bio">{c.bio}</p></section>}
          {c.photos.length > 0 && <section className="block"><h2><Icon name="photo" />Radovi</h2><Gallery photos={c.photos} /></section>}
          <section className="block" id="zakazivanje">
            <h2><Icon name="tag" />Izaberite uslugu</h2>
            {c.services.length === 0 && <p>Ovaj majstor još nije dodao usluge, ali možete da mu opišete posao.</p>}
            <div className="services">
              {c.services.map(s => (
                <label key={s.id} className="service">
                  <input type="radio" name="service" checked={service?.id === s.id}
                    onChange={() => setParams({ usluga: String(s.id) }, { replace: true })} />
                  <span className="service-name"><strong>{s.name}</strong>{s.description && <small>{s.description}</small>}</span>
                  <span>{serviceTime(s)}</span>
                  <span>{servicePrice(s)}</span>
                </label>
              ))}
              <label className="service other">
                <input type="radio" name="service" checked={custom} onChange={() => setParams({ usluga: 'drugo' }, { replace: true })} />
                <span className="service-name"><strong>Nema onoga što mi treba</strong><small>Opišite posao, a majstor vam šalje ponudu sa cenom i terminom</small></span>
              </label>
            </div>
          </section>
          {custom && <CustomBooking craftsman={c} />}
          {service && <Booking key={service.id} craftsman={c} service={service} />}
          <section className="block" id="recenzije">
            <h2><Icon name="star" />Recenzije</h2>
            <ReviewList craftsmanId={c.id} rating={c.rating} counts={c.ratingCounts} />
          </section>
        </div>
        <aside>
          <section className="block">
          <h2><Icon name="info" />Ukratko</h2>
          <dl className="hours brief">
            {c.yearsOfExperience > 0 && <div><dt>Iskustvo</dt><dd>{plural(c.yearsOfExperience, 'godina', 'godine', 'godina')}</dd></div>}
            {c.completedJobs > 0 && <div><dt>Završeni poslovi</dt><dd>{c.completedJobs}</dd></div>}
            <div><dt>Gde radi</dt><dd>{[c.city, ...c.cities.map(x => x.name).filter(x => x !== c.city)].join(', ')}{c.serviceArea && <small>{c.serviceArea}</small>}</dd></div>
            {c.warranty && <div><dt>Garancija</dt><dd>{c.warranty}</dd></div>}
            <div><dt>Na sajtu od</dt><dd>{monthYear(c.memberSinceUtc)}</dd></div>
            <div><dt>Telefon</dt><dd>Vidite ga kad majstor odobri termin</dd></div>
          </dl>
          </section>
          <section className="block">
          <h2><Icon name="clock" />Radno vreme</h2>
          <dl className="hours">
            {days.map(d => {
              const h = c.workingHours.filter(w => w.day === d)
              return <div key={d} className={d === dayOf(today()) ? 'now' : undefined}><dt>{dayNames[d]}</dt><dd>{h.length ? h.map(w => <span key={w.start}>{w.start.slice(0, 5)} do {w.end.slice(0, 5)}</span>) : 'Ne radi'}</dd></div>
            })}
          </dl>
          </section>
        </aside>
      </div>
    </>
  )
}

/** Zahtev koji šalje klijent; neprijavljenom i majstoru objašnjava zašto ne može. */
function ClientOnly({ children }: { children: ReactNode }) {
  const { user } = useSession()
  const location = useLocation()
  const state = { from: location.pathname + location.search }
  if (!user) return <p>Da biste poslali zahtev, <Link to="/prijava" state={state}>prijavite se</Link> ili <Link to="/registracija" state={state}>napravite nalog</Link>.</p>
  if (user.role !== 'Client') return <p>Prijavljeni ste kao {user.role === 'Admin' ? 'administrator' : 'majstor'}. Zahteve šalju klijenti.</p>
  return children
}

/** Zahtev je već poslat, pa neuspela slika ne sme da izgleda kao neuspeo zahtev. */
async function openRequest(id: number, files: File[], navigate: NavigateFunction) {
  const photoError = files.length ? await uploadRequestPhotos(id, files) : ''
  navigate(`/zahtevi/${id}`, { state: photoError ? { photoError } : null })
}

/** Posao kog nema u ponudi: bez cene i termina, jer njih predlaže majstor. */
function CustomBooking({ craftsman }: { craftsman: Craftsman }) {
  const navigate = useNavigate()
  const [address, setAddress] = useState(() => loadAddress(craftsman.city))
  const [files, setFiles] = useState<File[]>([])
  const send = useAction()
  const located = address.place !== null || address.unchecked
  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault()
    const v = Object.fromEntries(new FormData(e.currentTarget))
    send.run(async () => {
      const r = await api.post<BookingRequest>('/requests/custom', { ...v, address: address.address, city: address.city, placeId: address.place?.id ?? null, craftsmanId: craftsman.id })
      await openRequest(r.id, files, navigate)
    })
  }
  return (
    <section className="block">
      <h2><Icon name="pen" />Opišite šta vam treba</h2>
      <ClientOnly>
        <form onSubmit={submit}>
          <Input label="Ukratko" name="title" maxLength={150} required placeholder="Npr. popravka stare česme u dvorištu" />
          <Field label="Detaljan opis">
            <textarea name="description" rows={5} maxLength={2000} required placeholder="Šta se desilo, koliko je veliko, šta ste već probali, imate li materijal?" />
          </Field>
          <PhotoInput files={files} onChange={setFiles} />
          <div className="field"><span>Gde treba doći?</span><AddressPicker value={address} onChange={v => { setAddress(v); saveAddress(v) }} /></div>
          <Input label="Koji dan bi vam odgovarao?" name="preferredDate" type="date" min={today()} max={addDays(today(), 364)} defaultValue={addDays(today(), 1)} required hint="Tačan termin predlaže majstor, a vi ga prihvatate ili ne." />
          <ErrorNote>{send.error}</ErrorNote>
          <button disabled={send.busy || !located}>{send.busy ? 'Šaljem…' : located ? 'Pošalji majstoru' : 'Prvo proverite adresu'}</button>
        </form>
      </ClientOnly>
    </section>
  )
}

function Booking({ craftsman, service }: { craftsman: Craftsman; service: Service }) {
  const navigate = useNavigate()
  const [files, setFiles] = useState<File[]>([])
  const [from, setFrom] = useState(today())
  const [params, setParams] = useSearchParams()
  const [quantityText, setQuantityText] = useState((params.get('kolicina') ?? '').replace('.', ','))
  const [quantity, setQuantity] = useState(() => parseQuantity(params.get('kolicina') ?? ''))
  // Računa se kad korisnik zastane sa kucanjem. Količina ostaje u adresi, da preživi prijavu.
  useEffect(() => {
    const timer = setTimeout(() => {
      const q = parseQuantity(quantityText)
      setQuantity(q)
      if (service.unit) setParams(p => { const n = new URLSearchParams(p); q ? n.set('kolicina', String(q)) : n.delete('kolicina'); return n }, { replace: true })
    }, 350)
    return () => clearTimeout(timer)
  }, [quantityText])
  const settled = !service.unit || parseQuantity(quantityText) === quantity
  const ready = !service.unit || quantity !== null
  const base = `/craftsmen/${craftsman.id}`
  const [address, setAddress] = useState(() => loadAddress(craftsman.city))
  const changeAddress = (v: AddressValue) => { setAddress(v); saveAddress(v) }
  const located = address.place !== null || address.unchecked
  const query = `serviceId=${service.id}${service.unit && quantity ? `&quantity=${quantity}` : ''}${address.place ? `&placeId=${address.place.id}` : ''}`
  const { data, error, reload } = useData<Availability>(ready ? `${base}/availability?${query}&from=${from}&days=14` : null)
  const [picked, setPicked] = useState<string | null>(null)
  const [time, setTime] = useState<string | null>(null)
  const send = useAction()

  // Dok korisnik ne izabere dan, nudimo prvi sa slobodnim terminom.
  const date = picked ?? data?.days.find(d => d.startTimes.length)?.date ?? null
  const day = data?.days.find(d => d.date === date)
  const hours = date ? craftsman.workingHours.filter(w => w.day === dayOf(date)) : []
  // Termin koji je u međuvremenu zauzet više se ne računa kao izabran.
  const start = time && day?.startTimes.some(s => s.startsWith(time)) ? time : null

  const { data: plan, error: planError } = useData<Plan>(start && ready ? `${base}/plan?${query}&startsAt=${date}T${start}:00` : null)
  // Raspored za taj dan, da izabrani deo na metru stane kad majstor završi radno vreme.
  const sameDay = plan?.segments.filter(s => s.startsAt.startsWith(date!))
  const pickedEnd = sameDay?.length ? toMinutes(timeOf(sameDay.at(-1)!.endsAt)) : null

  const move = (n: number) => { setFrom(addDays(from, n)); setPicked(null); setTime(null) }

  const submit = async (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault()
    const v = Object.fromEntries(new FormData(e.currentTarget))
    const ok = await send.run(async () => {
      const r = await api.post<BookingRequest>('/requests', { ...v, address: address.address, city: address.city, placeId: address.place?.id ?? null, craftsmanId: craftsman.id, serviceId: service.id, quantity: service.unit ? quantity : null, startsAt: `${date}T${start}:00` })
      await openRequest(r.id, files, navigate)
    })
    if (!ok) reload(true)
  }

  return (
    <div className="booking">
      {service.unit && (
        <section className="block calc">
          <h2><Icon name="area" />Koliko posla ima?</h2>
          <div className="calc-in">
            <label className="field"><span>{service.quantityHint ?? 'Količina'}</span>
              <span className="with-unit"><input inputMode="decimal" value={quantityText} onChange={e => setQuantityText(e.target.value)} placeholder="Npr. 60" maxLength={9}
                aria-invalid={quantityText !== '' && parseQuantity(quantityText) === null} /><b>{unitNames[service.unit]}</b></span>
            </label>
            <dl className={settled && data ? 'totals' : 'totals waiting'} aria-live="polite">
              <div><dt>Okvirna cena</dt><dd>{data && ready ? (data.estimatedPrice === null ? 'Po dogovoru' : money(data.estimatedPrice)) : '–'}</dd></div>
              <div><dt>Vreme rada</dt><dd>{data && ready ? duration(data.durationMinutes) : '–'}</dd></div>
            </dl>
          </div>
          {quantityText !== '' && parseQuantity(quantityText) === null && <ErrorNote>Unesite broj veći od nule, najviše 100.000.</ErrorNote>}
          {service.pricePerUnit !== null && ready && <p className="muted">{amount(quantity!, service.unit)} × {money(service.pricePerUnit)}{service.priceFrom ? ` + ${money(service.priceFrom)} početna cena` : ''}. Konačnu cenu potvrđuje majstor.</p>}
        </section>
      )}
      {ready && <section className="block where">
        <h2><Icon name="pin" />Gde treba doći?</h2>
        <p>Po adresi računamo da li majstor stiže sa drugih poslova.</p>
        <AddressPicker value={address} onChange={changeAddress} />
      </section>}
      <section className="block">
      <div className="section-head">
        <h2><Icon name="calendar" />Odmerite termin</h2>
        {ready && <div className="step">
          <button type="button" className="quiet" disabled={from <= today()} onClick={() => move(-14)}>Ranije</button>
          <button type="button" className="quiet" disabled={from >= addDays(today(), 350)} onClick={() => move(14)}>Kasnije</button>
        </div>}
      </div>
      {!ready ? <p>Kad unesete količinu, ovde će se pojaviti slobodni termini.</p> : !data ? <Loading error={error} retry={reload} /> : <>
        <div className="dates" role="group" aria-label="Dan">
          {data.days.map(d => (
            <button key={d.date} type="button" disabled={!d.startTimes.length} aria-pressed={d.date === date}
              aria-label={longDate(d.date) + (d.startTimes.length ? '' : ', nema slobodnih termina')}
              onClick={() => { setPicked(d.date); setTime(null) }}>
              <span>{weekdayShort(d.date)}</span><b>{parseDate(d.date).getDate()}</b>
            </button>
          ))}
        </div>
        {!date || !day ? <p>Nema slobodnih termina u ove dve nedelje. Pogledajte kasnije datume.</p> : <>
          <p className="hint">{address.place ? 'U termine je uračunat i put majstora sa drugih poslova. ' : ''}Žuto je slobodno. Kliknite kada želite da majstor počne.</p>
          <Ruler from={Math.min(...hours.map(h => toMinutes(h.start)))} to={Math.max(...hours.map(h => toMinutes(h.end)))}
            starts={day.startTimes} duration={data.durationMinutes} split={service.canSplit} pickedEnd={pickedEnd} value={start} onChange={setTime} />
          <div className="picked" aria-live="polite">
            {!start ? <p>{longDate(date)}</p> : planError ? <ErrorNote>{planError}</ErrorNote> : !plan ? <p>{longDate(date)}, {start}</p>
              : plan.segments.length === 1 ? <p>{slotText(plan.segments[0].startsAt, plan.endsAt)}</p>
              : <><p>Posao traje {workDays(plan.segments)}, završetak {slotEnd(plan.endsAt)}</p><Schedule segments={plan.segments} /></>}
          </div>
        </>}
      </>}
      </section>

      <section className="block">
      <h2><Icon name="send" />Pošaljite zahtev</h2>
      <ClientOnly>
        <form onSubmit={submit}>
          <Field label="Šta treba uraditi?">
            <textarea name="description" rows={4} maxLength={2000} required placeholder="Opišite stanje, materijal i sve što majstor treba da zna pre dolaska" />
          </Field>
          <PhotoInput files={files} onChange={setFiles} />
          <ErrorNote>{send.error}</ErrorNote>
          <button disabled={send.busy || !start || !plan || !settled || !located}>{send.busy ? 'Šaljem…' : !ready ? 'Prvo unesite količinu' : !located ? 'Prvo proverite adresu' : start ? 'Pošalji zahtev' : 'Prvo izaberite vreme'}</button>
        </form>
      </ClientOnly>
      </section>
    </div>
  )
}
