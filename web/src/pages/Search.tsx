import { Link, useSearchParams } from 'react-router-dom'
import type { City, CraftsmanListItem, Paged, Profession } from '../api'
import { plural } from '../format'
import { useData, useSession } from '../hooks'
import { Pegboard } from '../Pegboard'
import { Avatar } from '../Photos'
import { Picker } from '../Picker'
import { RatingLine } from '../Reviews'
import { Loading, Verified } from '../ui'
import { Icon } from '../Icon'

export function Search() {
  const { user } = useSession()
  const [params, setParams] = useSearchParams()
  const profession = params.get('profesija') ?? ''
  const city = params.get('grad') ?? ''
  const byRating = params.get('redosled') === 'ocena'
  const page = Math.max(1, Number(params.get('strana')) || 1)

  const update = (changes: Record<string, string>) => setParams(prev => {
    const next = new URLSearchParams(prev)
    next.delete('strana')
    for (const [k, v] of Object.entries(changes)) v ? next.set(k, v) : next.delete(k)
    return next
  }, { preventScrollReset: true })

  const { data: professions } = useData<Profession[]>('/professions')
  const { data: cities } = useData<City[]>('/cities')
  const query = new URLSearchParams({ page: String(page), pageSize: '20' })
  if (profession) query.set('professionId', profession)
  if (city) query.set('city', city)
  if (byRating) query.set('byRating', 'true')
  const { data, error, reload } = useData<Paged<CraftsmanListItem>>(`/craftsmen?${query}`)
  const pages = data ? Math.ceil(data.total / data.pageSize) : 0

  const cityOptions = [{ value: '', label: 'bilo koji' }, ...(cities ?? []).map(c => ({ value: c.name, label: c.name, count: c.craftsmenCount }))]
  // Grad iz starog linka može da ostane bez majstora; i tada mora pisati šta je izabrano.
  if (city && !cityOptions.some(o => o.value === city)) cityOptions.push({ value: city, label: city, count: 0 })

  return (
    <>
      <section className="hero">
        <div className="hero-in">
          <div className="ask">
            <h1 className="sr-only">Nađite majstora</h1>
            <div className="ask-line"><span>Treba mi</span>
              <Picker label="Profesija" value={profession} onChange={v => update({ profesija: v })}
                options={[{ value: '', label: 'bilo koji majstor' }, ...(professions ?? []).map(p => ({ value: String(p.id), label: p.name.toLowerCase(), count: p.craftsmenCount }))]} />
            </div>
            <div className="ask-line"><span>za grad</span>
              <Picker label="Grad" value={city} onChange={v => update({ grad: v })} options={cityOptions} />
            </div>
            <p>Pogledajte radove, izaberite slobodan termin i pošaljite zahtev. Majstor ga potvrdi ili predloži drugi.</p>
          </div>
          <Pegboard />
        </div>
      </section>

      <section className="block results" aria-label="Majstori">
        {!data ? <Loading error={error} retry={reload} /> : data.total === 0 ? (
          <div className="empty">
            <h2>Nema majstora za ovaj izbor</h2>
            <p>Probajte drugi grad ili pogledajte sve majstore.</p>
            <button className="quiet" onClick={() => update({ profesija: '', grad: '' })}>Prikaži sve majstore</button>
          </div>
        ) : <>
          <div className="section-head">
            <h2 role="status"><Icon name="search" />{plural(data.total, 'majstor', 'majstora', 'majstora')}</h2>
            <div className="sort">
              <label>Redosled <select value={byRating ? 'ocena' : ''} onChange={e => update({ redosled: e.target.value })}>
                <option value="">po imenu</option><option value="ocena">najbolje ocenjeni</option>
              </select></label>
            {(profession || city) && <button className="link" onClick={() => update({ profesija: '', grad: '' })}>Poništi izbor</button>}
            </div>
          </div>
          <ul className="rows">
            {data.items.map(c => (
              <li key={c.id}>
                <Link to={`/majstor/${c.id}`} className="row craftsman-row">
                  <Avatar name={c.fullName} url={c.avatarUrl} size={76} />
                  <span className="craftsman-name"><strong>{c.fullName}</strong>{c.isVerified && <Verified />}<span>{c.profession}, {c.city}</span><RatingLine rating={c.rating} count={c.reviewCount} /></span>
                  <span className="craftsman-about">
                    {c.bio && <span className="clamp">{c.bio}</span>}
                    {c.services.length > 0 && <small>{c.services.join(', ')}</small>}
                    {c.cities.some(x => x !== c.city) && <small>Radi i u: {c.cities.filter(x => x !== c.city).join(', ')}</small>}
                  </span>
                </Link>
              </li>
            ))}
          </ul>
          {pages > 1 && (
            <div className="pager">
              <button className="quiet" disabled={page <= 1} onClick={() => update({ strana: String(page - 1) })}>Prethodna</button>
              <span>Strana {page} od {pages}</span>
              <button className="quiet" disabled={page >= pages} onClick={() => update({ strana: String(page + 1) })}>Sledeća</button>
            </div>
          )}
        </>}
      </section>

      <section className="how" id="kako-radi">
        <h2>Od kvara do dogovora</h2>
        <ol>
          <li><h3>Izaberite uslugu i termin</h3><p>Na profilu vidite okvirno trajanje, početnu cenu i kada je majstor slobodan. Ako usluge nema na spisku, opišite šta vam treba.</p></li>
          <li><h3>Opišite posao</h3><p>Majstor dobija zahtev sa adresom, opisom i slikama. Ako mu nešto nije jasno, piše vam u razgovoru.</p></li>
          <li><h3>Potvrdite dogovor</h3><p>Kad je termin odobren, vidite brojeve telefona. Ako ne odgovara, dogovarate drugi.</p></li>
        </ol>
      </section>

      {!user && (
        <section className="join">
          <div>
            <h2>Vi ste majstor?</h2>
            <p>Postavite usluge, slike radova i radno vreme. Zahtevi stižu u vaš kalendar, a vi odlučujete šta prihvatate.</p>
          </div>
          <Link to="/registracija?kao=majstor" className="button">Registrujte se kao majstor</Link>
        </section>
      )}
    </>
  )
}
