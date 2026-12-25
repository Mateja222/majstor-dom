import { useEffect, useState, type KeyboardEvent } from 'react'
import { api, ApiError, type Place } from './api'
import { useAction } from './hooks'
import { ErrorNote, Input } from './ui'

export interface AddressValue { address: string; city: string; place: Place | null; /** Mape ne rade; nastavlja se bez provere. */ unchecked: boolean }

export const OsmNote = () => (
  <small className="muted">Adrese i putevi: © <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">OpenStreetMap</a> saradnici</small>
)

export function PlaceNote({ place }: { place: Place }) {
  return place.isApproximate
    ? <p className="place approx">Ulicu nismo našli, pa put računamo od mesta: {place.label}. Proverite naziv ulice ili nastavite ovako.</p>
    : <p className="place">Nađeno: {place.label}</p>
}

/** Adresa se traži na dugme, ne dok korisnik kuca, jer servis za mape dozvoljava malo upita. */
export function AddressPicker({ value, onChange }: { value: AddressValue; onChange: (v: AddressValue) => void }) {
  const [address, setAddress] = useState(value.address)
  const [city, setCity] = useState(value.city)
  const { busy, error, run, setError } = useAction()
  useEffect(() => { setAddress(value.address); setCity(value.city) }, [value.address, value.city])

  const edit = (a: string, c: string) => {
    setAddress(a); setCity(c); setError('')
    if (value.place || value.unchecked) onChange({ ...value, place: null, unchecked: false })
  }
  const check = () => run(async () => {
    if (!address.trim() || !city.trim()) throw new Error('Unesite ulicu, broj i grad.')
    const base = { address: address.trim(), city: city.trim() }
    try {
      onChange({ ...base, place: await api.post<Place>('/places/find', base), unchecked: false })
    } catch (e) {
      if (e instanceof ApiError && e.code === 'maps-down') onChange({ ...base, place: null, unchecked: true })
      throw e
    }
  })
  const enter = (e: KeyboardEvent) => { if (e.key === 'Enter') { e.preventDefault(); check() } }
  const done = value.place !== null || value.unchecked

  return (
    <div className="address">
      <div className="address-in">
        <Input label="Ulica i broj" value={address} onChange={e => edit(e.target.value, city)} onKeyDown={enter} maxLength={150} autoComplete="address-line1" placeholder="Npr. Obrenovićeva 12" />
        <Input label="Grad ili mesto" value={city} onChange={e => edit(address, e.target.value)} onKeyDown={enter} maxLength={100} autoComplete="address-level2" />
        {!done && <button type="button" disabled={busy} onClick={check}>{busy ? 'Tražim…' : 'Proveri adresu'}</button>}
      </div>
      <div aria-live="polite">{value.place && <PlaceNote place={value.place} />}</div>
      <ErrorNote>{error}</ErrorNote>
      {value.unchecked && <p>Zahtev možete da pošaljete i bez provere. Majstor će sam proceniti put.</p>}
      <OsmNote />
    </div>
  )
}
