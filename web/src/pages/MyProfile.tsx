import { useState, type ChangeEvent, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { api, type Calendar, type Craftsman, type Day, type Photo, type Profession, type Service, type TimeOff, type TravelSettings, type Unit, type WorkingHours } from '../api'
import { addDays, calculate, dayNames, days, duration, longDate, money, servicePrice, serviceTime, slotText, today, toMinutes, unitNames } from '../format'
import { useAction, useData, useSession } from '../hooks'
import { OsmNote, PlaceNote } from '../Address'
import { CityPicker } from '../CityPicker'
import { Avatar, shrink } from '../Photos'
import { ErrorNote, Field, Input, Loading, TimeSelect } from '../ui'
import { Icon } from '../Icon'

const values = (e: FormEvent<HTMLFormElement>) => {
  e.preventDefault()
  return Object.fromEntries(new FormData(e.currentTarget)) as Record<string, string>
}

export function MyProfile() {
  const { user } = useSession()
  const { data: c, error, reload, set } = useData<Craftsman>('/me/craftsman')
  const { data: professions } = useData<Profession[]>('/professions')
  if (!c || !professions) return <Loading error={error} retry={reload} />
  return (
    <div className="mid">
      <div className="page-head">
        <h1>Moj profil</h1>
        {c.isActive && <Link to={`/majstor/${c.id}`}>Pogledajte kako vas klijenti vide</Link>}
      </div>
      {c.services.length === 0 && <p className="notice">Dodajte bar jednu uslugu. Bez nje klijenti ne mogu da vam pošalju zahtev.</p>}
      <div className="settings">
        <Services items={c.services} hours={c.workingHours} onChange={services => set({ ...c, services })} />
        <Pictures c={c} onAvatar={avatarUrl => set({ ...c, avatarUrl })} onPhotos={photos => set({ ...c, photos })} />
        <Hours initial={c.workingHours} onSaved={workingHours => set({ ...c, workingHours })} />
        <section className="block">
          <h2><Icon name="city" />Gradovi u kojima radite</h2>
          <p className="intro">Klijenti vas nalaze kad izaberu bilo koji od ovih gradova.</p>
          <CityPicker key={c.city} home={c.city} chosen={c.cities} onSaved={cities => set({ ...c, cities })} />
        </section>
        <Travel />
        <TimeOffs />
        <Details c={c} phone={user!.phone} professions={professions} onSaved={set} />
      </div>
    </div>
  )
}

function Services({ items, hours, onChange }: { items: Service[]; hours: WorkingHours[]; onChange: (s: Service[]) => void }) {
  const [editing, setEditing] = useState<number | 'new' | null>(items.length ? null : 'new')
  const { busy, error, run, setError } = useAction()
  const open = (v: typeof editing) => { setError(''); setEditing(v) }
  const longest = Math.max(0, ...hours.map(h => toMinutes(h.end) - toMinutes(h.start)))

  const save = (body: unknown, id?: number) => run(async () => {
    if (id) { const s = await api.put<Service>(`/me/craftsman/services/${id}`, body); onChange(items.map(x => (x.id === id ? s : x))) }
    else onChange([...items, await api.post<Service>('/me/craftsman/services', body)])
    setEditing(null)
  })
  const remove = (s: Service) => {
    if (confirm(`Obrisati uslugu „${s.name}”? Postojeći zahtevi ostaju.`))
      run(async () => { await api.delete(`/me/craftsman/services/${s.id}`); onChange(items.filter(x => x.id !== s.id)); setEditing(null) })
  }
  const form = (s?: Service) => (
    <ServiceForm s={s} busy={busy} error={error} onSave={body => save(body, s?.id)}
      onBack={s || items.length > 0 ? () => open(null) : undefined} onRemove={s && (() => remove(s))} />
  )

  return (
    <section className="block">
      <h2><Icon name="tag" />Usluge i cenovnik</h2>
      <ul className="rows">
        {items.map(s => editing === s.id ? <li key={s.id}>{form(s)}</li> : (
          <li key={s.id} className="row service-row">
            <span><strong>{s.name}</strong>
              <small>{s.unit ? `${servicePrice(s)}, ${s.minutesPerUnit} min po ${unitNames[s.unit]}` : `${serviceTime(s)}, ${s.priceFrom === null ? 'cena po dogovoru' : servicePrice(s)}`}</small>
              {!s.canSplit && !s.unit && s.durationMinutes > longest && <small className="unread">Ne staje ni u jedan vaš radni dan, pa klijenti ne vide termine. Dozvolite nastavak sledećeg dana.</small>}
            </span>
            <button className="quiet" onClick={() => open(s.id)} aria-label={`Izmeni uslugu ${s.name}`}>Izmeni</button>
          </li>
        ))}
      </ul>
      {editing === 'new' ? form() : <button className="quiet" onClick={() => open('new')}>Nova usluga</button>}
    </section>
  )
}

function ServiceForm({ s, busy, error, onSave, onBack, onRemove }: {
  s?: Service; busy: boolean; error: string; onSave: (body: unknown) => void; onBack?: () => void; onRemove?: () => void
}) {
  const [perUnit, setPerUnit] = useState(!!s?.unit)
  const [unit, setUnit] = useState<Unit>(s?.unit ?? 'SquareMeter')
  const [hoursPart, setHours] = useState(s ? Math.floor(s.durationMinutes / 60) : 1)
  const [minutesPart, setMinutes] = useState(s ? s.durationMinutes % 60 : 0)
  const [base, setBase] = useState(s?.priceFrom?.toString() ?? '')
  const [unitPrice, setUnitPrice] = useState(s?.pricePerUnit?.toString() ?? '')
  const [unitMinutes, setUnitMinutes] = useState(s?.minutesPerUnit?.toString() ?? '')
  const [split, setSplit] = useState(s?.canSplit ?? false)
  const [example, setExample] = useState('50')
  const u = unitNames[unit]
  const result = Number(unitMinutes) > 0 && Number(example) > 0
    ? calculate(Number(base) || 0, hoursPart * 60 + minutesPart, unitPrice === '' ? null : Number(unitPrice), Number(unitMinutes), Number(example)) : null

  return (
    <form className="panel" onSubmit={e => {
      const v = values(e)
      onSave({
        name: v.name, description: v.description.trim() || null, durationMinutes: hoursPart * 60 + minutesPart,
        priceFrom: base === '' ? null : Number(base), canSplit: split,
        ...(perUnit && { unit, pricePerUnit: unitPrice === '' ? null : Number(unitPrice), minutesPerUnit: Number(unitMinutes), quantityHint: v.hint.trim() || null }),
      })
    }}>
      <fieldset className="choice">
        <legend className="sr-only">Način obračuna</legend>
        <label><input type="radio" checked={!perUnit} onChange={() => setPerUnit(false)} /><span>Ista cena i trajanje</span></label>
        <label><input type="radio" checked={perUnit} onChange={() => { setPerUnit(true); setSplit(true) }} /><span>Računa se po količini</span></label>
      </fieldset>
      <Input label="Naziv usluge" name="name" defaultValue={s?.name} maxLength={150} required placeholder={perUnit ? 'Npr. krečenje' : 'Npr. zamena slavine'} />
      <Field label="Opis (nije obavezno)"><textarea name="description" rows={2} maxLength={1000} defaultValue={s?.description ?? ''} /></Field>
      {perUnit && <>
        <div className="inline">
          <Field label="Jedinica mere">
            <select value={unit} onChange={e => setUnit(e.target.value as Unit)}>
              <option value="SquareMeter">Kvadratni metar (m²)</option><option value="Meter">Dužni metar (m)</option><option value="Piece">Komad (kom)</option>
            </select>
          </Field>
          <Input label={`Cena po ${u}, RSD`} type="number" min={0} max={10000000} step="any" value={unitPrice} onChange={e => setUnitPrice(e.target.value)} placeholder="Po dogovoru" />
          <Input label={`Minuta rada po ${u}`} type="number" min={0.1} max={6000} step="any" value={unitMinutes} onChange={e => setUnitMinutes(e.target.value)} required placeholder="Npr. 8" />
        </div>
        <Input label="Šta klijent treba da izmeri?" name="hint" maxLength={150} defaultValue={s?.quantityHint ?? ''} placeholder="Npr. površina zidova i plafona, ne poda" hint="Piše iznad polja u koje klijent unosi broj." />
      </>}
      <div className="inline">
        <Field label={perUnit ? 'Priprema i čišćenje' : 'Okvirno trajanje'}>
          <span className="pair">
            <select aria-label="Sati" value={hoursPart} onChange={e => setHours(Number(e.target.value))}>
              {[...new Set([...Array.from({ length: 13 }, (_, i) => i), 16, 20, 24, 32, 40, 60, 80, hoursPart])].sort((a, b) => a - b).map(h => <option key={h} value={h}>{h} h</option>)}
            </select>
            <select aria-label="Minuti" value={minutesPart} onChange={e => setMinutes(Number(e.target.value))}>
              {[...new Set([0, 15, 30, 45, minutesPart])].sort((a, b) => a - b).map(m => <option key={m} value={m}>{m} min</option>)}
            </select>
          </span>
        </Field>
        <Input label={perUnit ? 'Početna cena, RSD' : 'Cena od, RSD'} name="price" type="number" min={0} max={10000000} step="any" value={base} onChange={e => setBase(e.target.value)} placeholder={perUnit ? 'Bez početne cene' : 'Po dogovoru'} />
      </div>
      <label className="check"><input type="checkbox" checked={split} onChange={e => setSplit(e.target.checked)} /> Ako ne stane u radni dan, nastavljam sledećeg radnog dana</label>
      {perUnit && (
        <div className="example">
          <label>Primer za <input inputMode="decimal" value={example} onChange={e => setExample(e.target.value.replace(',', '.'))} aria-label={`Količina za primer, ${u}`} /> {u}:</label>
          <strong>{result ? `${result.price === null ? 'cena po dogovoru' : money(result.price)}, ${duration(result.minutes)} rada` : 'unesite cenu i vreme'}</strong>
        </div>
      )}
      <ErrorNote>{error}</ErrorNote>
      <div className="buttons">
        <button disabled={busy}>{s ? 'Sačuvaj uslugu' : 'Dodaj uslugu'}</button>
        {onBack && <button type="button" className="quiet" onClick={onBack}>Nazad</button>}
        {onRemove && <button type="button" className="quiet danger" disabled={busy} onClick={onRemove}>Obriši</button>}
      </div>
    </form>
  )
}

function Pictures({ c, onAvatar, onPhotos }: { c: Craftsman; onAvatar: (url: string | null) => void; onPhotos: (p: Photo[]) => void }) {
  const { busy, error, run } = useAction()
  const [progress, setProgress] = useState('')
  const send = async (file: File, max: number) => {
    const form = new FormData()
    form.append('file', await shrink(file, max), 'slika.jpg')
    return form
  }
  const pickAvatar = (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0]
    e.target.value = ''
    if (file) run(async () => onAvatar((await api.put<{ avatarUrl: string }>('/me/craftsman/avatar', await send(file, 600))).avatarUrl))
  }
  const pickPhotos = (e: ChangeEvent<HTMLInputElement>) => {
    const files = [...(e.target.files ?? [])]
    e.target.value = ''
    run(async () => {
      let photos = c.photos
      try {
        for (const [i, file] of files.entries()) {
          setProgress(`Šalje se ${i + 1} od ${files.length}`)
          photos = [await api.post<Photo>('/me/craftsman/photos', await send(file, 1600)), ...photos]
        }
      } finally { setProgress(''); onPhotos(photos) }
    })
  }
  const caption = (p: Photo, text: string) => {
    if (text.trim() === (p.caption ?? '')) return
    run(async () => { const saved = await api.put<Photo>(`/me/craftsman/photos/${p.id}`, { caption: text }); onPhotos(c.photos.map(x => (x.id === p.id ? saved : x))) })
  }
  const remove = (p: Photo) => {
    if (confirm('Obrisati ovu sliku?')) run(async () => { await api.delete(`/me/craftsman/photos/${p.id}`); onPhotos(c.photos.filter(x => x.id !== p.id)) })
  }

  return (
    <section className="block">
      <h2><Icon name="photo" />Slike</h2>
      <div className="avatar-edit">
        <Avatar name={c.fullName} url={c.avatarUrl} size={112} />
        <div>
          <p>Vaša slika pomaže klijentu da zna ko mu dolazi.</p>
          <div className="buttons">
            <label className={busy ? 'upload off' : 'upload'}>{c.avatarUrl ? 'Promeni moju sliku' : 'Dodaj moju sliku'}
              <input type="file" accept="image/*" disabled={busy} onChange={pickAvatar} /></label>
            {c.avatarUrl && <button className="quiet" disabled={busy} onClick={() => run(async () => { await api.delete('/me/craftsman/avatar'); onAvatar(null) })}>Ukloni</button>}
          </div>
        </div>
      </div>
      <h3 className="split-line">Slike radova</h3>
      <p className="muted">Do 20 slika, najnovija je prva. Opis se čuva čim izađete iz polja.</p>
      {c.photos.length > 0 && (
        <ul className="gallery edit">
          {c.photos.map(p => (
            <li key={p.id}>
              <img src={p.url} alt={p.caption ?? 'Slika rada bez opisa'} loading="lazy" />
              <input defaultValue={p.caption ?? ''} maxLength={150} placeholder="Šta je na slici?" aria-label="Opis slike" onBlur={e => caption(p, e.target.value)} />
              <button className="link" disabled={busy} onClick={() => remove(p)}>Obriši sliku</button>
            </li>
          ))}
        </ul>
      )}
      <ErrorNote>{error}</ErrorNote>
      <div className="buttons">
        <label className={busy ? 'upload off' : 'upload'}>Dodaj slike radova
          <input type="file" accept="image/*" multiple disabled={busy} onChange={pickPhotos} /></label>
        {progress && <span role="status">{progress}</span>}
      </div>
    </section>
  )
}

function Hours({ initial, onSaved }: { initial: WorkingHours[]; onSaved: (h: WorkingHours[]) => void }) {
  const [hours, setHours] = useState(() => initial.map(h => ({ ...h, start: h.start.slice(0, 5), end: h.end.slice(0, 5) })))
  const [saved, setSaved] = useState(false)
  const { busy, error, run } = useAction()
  const change = (next: WorkingHours[]) => { setSaved(false); setHours(next) }
  const add = (day: Day) => {
    const same = hours.filter(h => h.day === day)
    const lastEnd = same.map(h => h.end).sort().at(-1)
    // Drugi interval počinje sat posle prvog, da pauza bude odmah vidljiva.
    const at = lastEnd ? Math.min(Number(lastEnd.slice(0, 2)) + 1, 22) : 8
    const p = (n: number) => String(n).padStart(2, '0') + ':00'
    change([...hours, { day, start: p(at), end: p(lastEnd ? Math.min(at + 3, 23) : 16) }])
  }

  return (
    <section className="block">
      <h2><Icon name="clock" />Radno vreme</h2>
      <form onSubmit={e => { e.preventDefault(); run(async () => { onSaved(await api.put<WorkingHours[]>('/me/craftsman/working-hours', hours)); setSaved(true) }) }}>
        {days.map(day => {
          const mine = hours.map((h, i) => ({ h, i })).filter(x => x.h.day === day)
          return (
            <div key={day} className="day-row">
              <label className="check">
                <input type="checkbox" checked={mine.length > 0} onChange={e => (e.target.checked ? add(day) : change(hours.filter(h => h.day !== day)))} />
                {dayNames[day]}
              </label>
              <div>
                {mine.length === 0 && <span className="muted">Ne radim</span>}
                {mine.map(({ h, i }, n) => (
                  <div key={i} className="interval">
                    <TimeSelect current={h.start} value={h.start} aria-label={`${dayNames[day]}, početak`} onChange={e => change(hours.map((x, j) => (j === i ? { ...x, start: e.target.value } : x)))} />
                    <span>do</span>
                    <TimeSelect current={h.end} value={h.end} aria-label={`${dayNames[day]}, kraj`} onChange={e => change(hours.map((x, j) => (j === i ? { ...x, end: e.target.value } : x)))} />
                    {n > 0 ? <button type="button" className="link" onClick={() => change(hours.filter((_, j) => j !== i))}>Ukloni</button>
                      : mine.length === 1 && <button type="button" className="link" onClick={() => add(day)}>Dodaj pauzu</button>}
                  </div>
                ))}
              </div>
            </div>
          )
        })}
        <ErrorNote>{error}</ErrorNote>
        <div className="buttons">
          <button disabled={busy}>Sačuvaj radno vreme</button>
          {saved && <span className="saved" role="status">Radno vreme je sačuvano</span>}
        </div>
      </form>
    </section>
  )
}

function Travel() {
  const { data, error: loadError, reload, set } = useData<TravelSettings>('/me/craftsman/travel')
  const [saved, setSaved] = useState(false)
  const { busy, error, run } = useAction()
  const submit = (e: FormEvent<HTMLFormElement>) => {
    const v = values(e)
    setSaved(false)
    run(async () => {
      set(await api.put<TravelSettings>('/me/craftsman/travel', {
        baseAddress: v.baseAddress.trim() || null, baseCity: v.baseCity.trim() || null,
        maxDistanceKm: v.max ? Number(v.max) : null, bufferMinutes: Number(v.buffer),
      }))
      setSaved(true)
    })
  }
  return (
    <section className="block">
      <h2><Icon name="route" />Put između poslova</h2>
      <p className="intro">Klijentima nudimo samo termine na koje stižete sa prethodnog posla i sa kojih stižete na sledeći.</p>
      {!data ? <Loading error={loadError} retry={reload} /> : (
        <form onSubmit={submit} onChange={() => setSaved(false)}>
          <div className="inline">
            <Input label="Odakle krećete" name="baseAddress" defaultValue={data.baseAddress ?? ''} maxLength={150} placeholder="Ulica i broj" hint="Vidite samo vi." />
            <Input label="Grad ili mesto" name="baseCity" defaultValue={data.baseCity} maxLength={100} />
          </div>
          {data.basePlace && <PlaceNote place={data.basePlace} />}
          <div className="inline">
            <Input label="Dolazim najdalje do, km" name="max" type="number" min={1} max={1000} defaultValue={data.maxDistanceKm ?? ''} placeholder="Bez ograničenja" hint="Meri se putem od polazne adrese." />
            <Field label="Dodatno vreme između poslova" hint="Parkiranje, alat, gužva.">
              <select name="buffer" defaultValue={data.bufferMinutes}>
                {[...new Set([0, 5, 10, 15, 20, 30, 45, 60, data.bufferMinutes])].sort((a, b) => a - b).map(m => <option key={m} value={m}>{m} min</option>)}
              </select>
            </Field>
          </div>
          <ErrorNote>{error}</ErrorNote>
          <div className="buttons">
            <button disabled={busy}>{busy ? 'Čuvam…' : 'Sačuvaj podešavanja puta'}</button>
            {saved && <span className="saved" role="status">Podešavanja su sačuvana</span>}
          </div>
          <OsmNote />
        </form>
      )}
    </section>
  )
}

function TimeOffs() {
  // API vraća najviše tri meseca odjednom.
  const { data, error: loadError, reload } = useData<Calendar>(`/me/craftsman/calendar?from=${today()}&to=${addDays(today(), 90)}`)
  const [added, setAdded] = useState<TimeOff[]>([])
  const { busy, error, run } = useAction()
  const known = new Set(data?.timeOffs.map(t => t.id))
  const items = [...(data?.timeOffs ?? []), ...added.filter(t => !known.has(t.id))].sort((a, b) => a.startsAt.localeCompare(b.startsAt))

  const submit = (e: FormEvent<HTMLFormElement>) => {
    const form = e.currentTarget, v = values(e)
    run(async () => {
      // Odsustvo traje do kraja poslednjeg dana.
      const t = await api.post<TimeOff>('/me/craftsman/time-off', {
        startsAt: `${v.from}T00:00:00`, endsAt: `${addDays(v.to || v.from, 1)}T00:00:00`, reason: v.reason.trim() || null,
      })
      setAdded(a => [...a, t]); form.reset(); await reload(true)
    })
  }
  const remove = (id: number) => run(async () => {
    await api.delete(`/me/craftsman/time-off/${id}`)
    setAdded(a => a.filter(t => t.id !== id)); await reload(true)
  })
  const label = (t: TimeOff) => {
    const wholeDays = t.startsAt.slice(11, 16) === '00:00' && t.endsAt.slice(11, 16) === '00:00'
    if (!wholeDays) return slotText(t.startsAt, t.endsAt)
    const a = t.startsAt.slice(0, 10), b = addDays(t.endsAt, -1)
    return a === b ? longDate(a) : `${longDate(a)} do ${longDate(b)}`
  }

  return (
    <section className="block">
      <h2><Icon name="sun" />Slobodni dani</h2>
      {!data ? <Loading error={loadError} retry={reload} /> : (
        <ul className="rows">
          {items.map(t => (
            <li key={t.id} className="row service-row">
              <span><strong>{label(t)}</strong>{t.reason && <small>{t.reason}</small>}</span>
              <button className="quiet" disabled={busy} onClick={() => remove(t.id)}>Ukloni</button>
            </li>
          ))}
        </ul>
      )}
      <form onSubmit={submit}>
        <div className="inline">
          <Input label="Od" name="from" type="date" min={today()} required />
          <Input label="Do, uključujući" name="to" type="date" min={today()} />
          <Input label="Razlog (vidite samo vi)" name="reason" maxLength={200} placeholder="Npr. odmor" />
        </div>
        <ErrorNote>{error}</ErrorNote>
        <button className="quiet" disabled={busy}>Dodaj slobodne dane</button>
      </form>
    </section>
  )
}

function Details({ c, phone, professions, onSaved }: { c: Craftsman; phone: string; professions: Profession[]; onSaved: (c: Craftsman) => void }) {
  const { updateUser } = useSession()
  const [saved, setSaved] = useState(false)
  const { busy, error, run } = useAction()
  const submit = (e: FormEvent<HTMLFormElement>) => {
    const v = values(e)
    run(async () => {
      onSaved(await api.put<Craftsman>('/me/craftsman', {
        ...v, professionId: Number(v.professionId), yearsOfExperience: Number(v.yearsOfExperience) || 0,
        bio: v.bio.trim() || null, serviceArea: v.serviceArea.trim() || null, warranty: v.warranty.trim() || null, isActive: v.isActive === 'on',
      }))
      updateUser({ fullName: v.fullName.trim(), phone: v.phone.trim() })
      setSaved(true)
    })
  }
  return (
    <section className="block">
      <h2><Icon name="card" />Podaci</h2>
      <form onSubmit={submit} onChange={() => setSaved(false)}>
        <Input label="Ime i prezime" name="fullName" defaultValue={c.fullName} maxLength={100} required />
        <Input label="Telefon" name="phone" type="tel" defaultValue={phone} maxLength={30} required />
        <div className="inline">
          <Field label="Profesija"><select name="professionId" defaultValue={c.professionId}>{professions.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}</select></Field>
          <Input label="Grad" name="city" defaultValue={c.city} maxLength={100} required />
          <Input label="Godine iskustva" name="yearsOfExperience" type="number" min={0} max={70} defaultValue={c.yearsOfExperience} />
        </div>
        <div className="inline">
          <Input label="Napomena o terenu" name="serviceArea" defaultValue={c.serviceArea ?? ''} maxLength={150} placeholder="Npr. dolazim i u okolna sela" />
          <Input label="Garancija" name="warranty" defaultValue={c.warranty ?? ''} maxLength={150} placeholder="Npr. 12 meseci na ugradnju" />
        </div>
        <Field label="O vama"><textarea name="bio" rows={4} maxLength={2000} defaultValue={c.bio ?? ''} placeholder="Šta radite, sa kojim materijalima, dajete li garanciju" /></Field>
        <label className="check"><input type="checkbox" name="isActive" defaultChecked={c.isActive} /> Primam nove zahteve i vidim se u pretrazi</label>
        <ErrorNote>{error}</ErrorNote>
        <div className="buttons">
          <button disabled={busy}>Sačuvaj podatke</button>
          {saved && <span className="saved" role="status">Podaci su sačuvani</span>}
        </div>
      </form>
    </section>
  )
}
