import { useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { api, type AdminReview, type AdminSummary, type AdminUser, type Paged, type Profession } from '../api'
import { messageTime, monthYear, plural } from '../format'
import { useAction, useData } from '../hooks'
import { Stars } from '../Reviews'
import { ErrorNote, Field, Input, Loading, Verified } from '../ui'
import { Icon } from '../Icon'

const tabs = [{ key: 'users', label: 'Korisnici' }, { key: 'reviews', label: 'Recenzije' }, { key: 'professions', label: 'Profesije' }] as const

export function Admin() {
  const { data: s, error, reload } = useData<AdminSummary>('/admin/summary', 30000)
  const [tab, setTab] = useState<(typeof tabs)[number]['key']>('users')
  if (!s) return <Loading error={error} retry={reload} />
  const refresh = () => reload(true)
  return (
    <>
      <header className="page-head"><h1>Administracija</h1></header>
      <section className="block numbers">
        <h2><Icon name="info" />Stanje na sajtu</h2>
        <dl>
          <div><dt>Klijenti</dt><dd>{s.clients}</dd></div>
          <div><dt>Majstori</dt><dd>{s.craftsmen}</dd></div>
          <div><dt>Otvoreni zahtevi</dt><dd>{s.openRequests}</dd></div>
          <div><dt>Odobreni</dt><dd>{s.approvedRequests}</dd></div>
          <div><dt>Završeni</dt><dd>{s.completedRequests}</dd></div>
          <div className={s.reportedReviews ? 'alert' : undefined}><dt>Prijavljene recenzije</dt><dd>{s.reportedReviews}</dd></div>
        </dl>
      </section>
      <div className="tabs admin-tabs" role="group" aria-label="Deo administracije">
        {tabs.map(t => <button key={t.key} aria-pressed={tab === t.key} onClick={() => setTab(t.key)}>{t.label}{t.key === 'reviews' && s.reportedReviews > 0 && <span className="badge">{s.reportedReviews}</span>}</button>)}
      </div>
      {tab === 'users' ? <Users onChange={refresh} /> : tab === 'reviews' ? <ReviewsAdmin startReported={s.reportedReviews > 0} onChange={refresh} /> : <Professions />}
    </>
  )
}

function Pager({ data, onPage }: { data: Paged<unknown>; onPage: (p: number) => void }) {
  const pages = Math.ceil(data.total / data.pageSize)
  if (pages <= 1) return null
  return (
    <div className="pager">
      <button className="quiet" disabled={data.page <= 1} onClick={() => onPage(data.page - 1)}>Prethodna</button>
      <span>Strana {data.page} od {pages}</span>
      <button className="quiet" disabled={data.page >= pages} onClick={() => onPage(data.page + 1)}>Sledeća</button>
    </div>
  )
}

function Users({ onChange }: { onChange: () => void }) {
  const [text, setText] = useState('')
  const [search, setSearch] = useState('')
  const [show, setShow] = useState('')
  const [page, setPage] = useState(1)
  useEffect(() => { const t = setTimeout(() => { setSearch(text.trim()); setPage(1) }, 300); return () => clearTimeout(t) }, [text])
  const query = new URLSearchParams({ page: String(page) })
  if (search) query.set('search', search)
  if (show === 'blocked') query.set('blocked', 'true'); else if (show) query.set('role', show)
  const { data, error, reload } = useData<Paged<AdminUser>>(`/admin/users?${query}`)
  // Poslednji red na strani može da nestane posle odblokiranja.
  useEffect(() => { if (data && !data.items.length && page > 1) setPage(page - 1) }, [data])

  return (
    <section className="block">
      <h2><Icon name="person" />Korisnici</h2>
      <div className="inline filters">
        <Input label="Traži" type="search" value={text} onChange={e => setText(e.target.value)} placeholder="Ime, email ili telefon" />
        <Field label="Prikaži"><select value={show} onChange={e => { setShow(e.target.value); setPage(1) }}>
          <option value="">sve</option><option value="Craftsman">majstore</option><option value="Client">klijente</option><option value="blocked">blokirane</option>
        </select></Field>
      </div>
      {!data ? <Loading error={error} retry={reload} /> : data.total === 0 ? <p>Nema korisnika za ovaj izbor.</p> : <>
        <ul className="rows">{data.items.map(u => <UserRow key={u.id} u={u} onChange={() => { reload(true); onChange() }} />)}</ul>
        <Pager data={data} onPage={setPage} />
      </>}
    </section>
  )
}

function UserRow({ u, onChange }: { u: AdminUser; onChange: () => void }) {
  const [blocking, setBlocking] = useState(false)
  const { busy, error, run, setError } = useAction()
  const act = (f: () => Promise<unknown>) => run(async () => { await f(); setBlocking(false); onChange() })
  return (
    <li className="admin-row">
      <div>
        <strong>{u.craftsmanId && !u.blockedAtUtc ? <Link to={`/majstor/${u.craftsmanId}`}>{u.fullName}</Link> : u.fullName}</strong>
        {u.isVerified && <Verified />}{u.blockedAtUtc && <span className="status Rejected">Blokiran</span>}
        <p>{u.role === 'Craftsman' ? `Majstor: ${u.profession}, ${u.city}` : 'Klijent'}</p>
        <small className="muted">{u.email}, {u.phone}<br />{plural(u.requestCount, 'zahtev', 'zahteva', 'zahteva')}, na sajtu od: {monthYear(u.createdAtUtc)}</small>
        {u.blockReason && <p className="pre">Razlog blokade: {u.blockReason}</p>}
      </div>
      {!blocking && <div className="buttons">
        {u.role === 'Craftsman' && !u.blockedAtUtc && <button className="quiet" disabled={busy} onClick={() => act(() => api.put(`/admin/users/${u.id}/verified`, { isVerified: !u.isVerified }))}>{u.isVerified ? 'Skini oznaku' : 'Označi kao proveren'}</button>}
        {u.blockedAtUtc
          ? <button className="quiet" disabled={busy} onClick={() => act(() => api.post(`/admin/users/${u.id}/unblock`))}>Odblokiraj</button>
          : <button className="quiet danger" onClick={() => setBlocking(true)}>Blokiraj</button>}
      </div>}
      {blocking && (
        <form onSubmit={(e: FormEvent<HTMLFormElement>) => { e.preventDefault(); const reason = String(new FormData(e.currentTarget).get('reason')); act(() => api.post(`/admin/users/${u.id}/block`, { reason })) }}>
          <Field label="Razlog blokade" hint="Korisnik ga vidi kad pokuša da se prijavi.">
            <textarea name="reason" rows={2} maxLength={500} required autoFocus /></Field>
          <p>Otvoreni zahtevi i termini koji tek dolaze biće otkazani. Odblokiranje ih ne vraća.</p>
          <div className="buttons"><button className="danger-fill" disabled={busy}>Blokiraj nalog</button>
            <button type="button" className="quiet" onClick={() => { setBlocking(false); setError('') }}>Nazad</button></div>
        </form>
      )}
      <ErrorNote>{error}</ErrorNote>
    </li>
  )
}

function ReviewsAdmin({ startReported, onChange }: { startReported: boolean; onChange: () => void }) {
  const [reported, setReported] = useState(startReported)
  const [page, setPage] = useState(1)
  const { data, error, reload } = useData<Paged<AdminReview>>(`/admin/reviews?reported=${reported}&page=${page}`)
  const action = useAction()
  useEffect(() => { if (data && !data.items.length && page > 1) setPage(page - 1) }, [data])
  const act = (f: () => Promise<unknown>) => action.run(async () => { await f(); reload(true); onChange() })
  return (
    <section className="block">
      <h2><Icon name="star" />Recenzije</h2>
      <label className="check"><input type="checkbox" checked={reported} onChange={e => { setReported(e.target.checked); setPage(1) }} />Samo prijavljene</label>
      <ErrorNote>{action.error}</ErrorNote>
      {!data ? <Loading error={error} retry={reload} /> : data.total === 0 ? <p>{reported ? 'Nema prijavljenih recenzija.' : 'Još nema recenzija.'}</p> : <>
        <ul className="rows">
          {data.items.map(r => (
            <li key={r.id} className="admin-row">
              <div>
                <p className="review-head"><Stars value={r.rating} /><b>{r.clientName}</b><span>za majstora <Link to={`/majstor/${r.craftsmanId}`}>{r.craftsmanName}</Link></span></p>
                <small className="muted">{r.serviceName}, {messageTime(r.createdAtUtc)}</small>
                {r.comment && <p className="pre">{r.comment}</p>}
                {r.reply && <blockquote><b>Odgovor majstora</b><p className="pre">{r.reply}</p></blockquote>}
                {r.reports.map((p, i) => <p key={i} className="report-note"><b>Prijavio {p.userName}:</b> <span className="pre">{p.reason}</span></p>)}
              </div>
              <div className="buttons">
                {r.reports.length > 0 && <button className="quiet" disabled={action.busy} onClick={() => act(() => api.post(`/admin/reviews/${r.id}/keep`))}>U redu je, ostavi</button>}
                <button className="quiet danger" disabled={action.busy} onClick={() => { if (confirm('Ukloniti recenziju? Klijent za ovaj posao neće moći da objavi novu.')) act(() => api.delete(`/admin/reviews/${r.id}`)) }}>Ukloni</button>
              </div>
            </li>
          ))}
        </ul>
        <Pager data={data} onPage={setPage} />
      </>}
    </section>
  )
}

function Professions() {
  const { data, error, reload } = useData<Profession[]>('/admin/professions')
  const [editing, setEditing] = useState<number | null>(null)
  const action = useAction()
  const act = (f: () => Promise<unknown>, done?: () => void) => action.run(async () => { await f(); setEditing(null); done?.(); reload(true) })
  const name = (e: FormEvent<HTMLFormElement>) => { e.preventDefault(); return { name: String(new FormData(e.currentTarget).get('name')) } }
  return (
    <section className="block">
      <h2><Icon name="tag" />Profesije</h2>
      <form className="add-line" onSubmit={e => { const form = e.currentTarget, body = name(e); act(() => api.post('/admin/professions', body), () => form.reset()) }}>
        <Input label="Nova profesija" name="name" maxLength={100} required placeholder="Npr. Tapetar" /><button disabled={action.busy}>Dodaj</button>
      </form>
      <ErrorNote>{action.error}</ErrorNote>
      {!data ? <Loading error={error} retry={reload} /> : (
        <ul className="rows">
          {data.map(p => (
            <li key={p.id} className="admin-row">
              {editing === p.id ? (
                <form className="add-line" onSubmit={e => { const body = name(e); act(() => api.put(`/admin/professions/${p.id}`, body)) }}>
                  <Input label="Naziv" name="name" maxLength={100} defaultValue={p.name} required autoFocus />
                  <button disabled={action.busy}>Sačuvaj</button><button type="button" className="quiet" onClick={() => setEditing(null)}>Nazad</button>
                </form>
              ) : <>
                <div><strong>{p.name}</strong><small className="muted"> {plural(p.craftsmenCount, 'majstor', 'majstora', 'majstora')}</small></div>
                <div className="buttons">
                  <button className="quiet" aria-label={`Preimenuj: ${p.name}`} onClick={() => { action.setError(''); setEditing(p.id) }}>Preimenuj</button>
                  {p.craftsmenCount === 0 && <button className="quiet danger" aria-label={`Obriši: ${p.name}`} disabled={action.busy} onClick={() => { if (confirm(`Obrisati profesiju ${p.name}?`)) act(() => api.delete(`/admin/professions/${p.id}`)) }}>Obriši</button>}
                </div>
              </>}
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
