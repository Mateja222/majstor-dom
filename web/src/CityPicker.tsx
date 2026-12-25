import { useState } from 'react'
import { api, type CityOption } from './api'
import { plain, plural } from './format'
import { useAction, useData } from './hooks'
import { ErrorNote, Input, Loading } from './ui'

/** Majstor sa spiska bira gradove u kojima radi. */
export function CityPicker({ home, chosen, onSaved }: { home: string; chosen: CityOption[]; onSaved: (c: CityOption[]) => void }) {
  const { data, error: loadError, reload } = useData<CityOption[]>('/cities/all')
  const [ids, setIds] = useState(() => new Set(chosen.map(c => c.id)))
  const [filter, setFilter] = useState('')
  const [saved, setSaved] = useState(false)
  const { busy, error, run } = useAction()
  if (!data) return <Loading error={loadError} retry={reload} />

  const isHome = (c: CityOption) => plain(c.name) === plain(home)
  const toggle = (id: number) => { const next = new Set(ids); next.has(id) ? next.delete(id) : next.add(id); setIds(next); setSaved(false) }
  const words = plain(filter.trim())
  // Mesta koja počinju traženim tekstom idu ispred onih koja ga samo sadrže.
  const found = data.filter(c => plain(c.name).includes(words))
    .sort((a, b) => Number(plain(b.name).startsWith(words)) - Number(plain(a.name).startsWith(words)))
  const selected = data.filter(c => ids.has(c.id) && !isHome(c))
  const save = () => run(async () => { onSaved(await api.put<CityOption[]>('/me/craftsman/cities', [...ids])); setSaved(true) })

  return (
    <div className="cities">
      <ul className="chips" aria-label="Izabrani gradovi">
        <li className="home">{home}<small>vaš grad</small></li>
        {selected.map(c => (
          <li key={c.id}><button type="button" onClick={() => toggle(c.id)} aria-label={`Ukloni ${c.name}`}>{c.name}<span aria-hidden="true">×</span></button></li>
        ))}
      </ul>
      <Input label="Nađite grad" value={filter} onChange={e => setFilter(e.target.value)} placeholder="Počnite da kucate, npr. prok" type="search" />
      <div className="city-list" role="group" aria-label="Gradovi">
        {found.map(c => (
          <label key={c.id} className="check">
            <input type="checkbox" checked={isHome(c) || ids.has(c.id)} disabled={isHome(c)} onChange={() => toggle(c.id)} />{c.name}
          </label>
        ))}
        {found.length === 0 && <p>Nema tog mesta na spisku. Za sela je dovoljno da izaberete najbliži grad.</p>}
      </div>
      <ErrorNote>{error}</ErrorNote>
      <div className="buttons">
        <button type="button" disabled={busy} onClick={save}>Sačuvaj gradove</button>
        {saved ? <span className="saved" role="status">Gradovi su sačuvani</span>
          : <span className="muted">{selected.length ? `Izabrano: ${plural(selected.length, 'grad', 'grada', 'gradova')} uz ${home}` : `Radite samo u mestu ${home}`}</span>}
      </div>
    </div>
  )
}
