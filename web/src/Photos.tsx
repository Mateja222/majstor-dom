import { useEffect, useRef, useState, type ChangeEvent } from 'react'
import { api, getImage, type Photo } from './api'

export function Avatar({ name, url, size }: { name: string; url: string | null; size: number }) {
  const initials = name.split(/\s+/).filter(Boolean).slice(0, 2).map(w => w[0].toUpperCase()).join('')
  return (
    <span className="avatar" style={{ width: size, height: size, fontSize: size * 0.36 }} aria-hidden="true">
      {url ? <img src={url} alt="" width={size} height={size} loading="lazy" /> : initials}
    </span>
  )
}

/** Galerija radova; klik otvara veliku sliku, a strelice listaju. */
export function Gallery({ photos, label = 'rad', onRemove }: { photos: Photo[]; label?: string; onRemove?: (id: number) => void }) {
  const [index, setIndex] = useState<number | null>(null)
  const dialog = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    if (index === null) dialog.current?.close()
    else if (!dialog.current?.open) dialog.current?.showModal()
  }, [index])
  const photo = index === null ? null : photos[index]
  const move = (n: number) => setIndex(i => (i === null ? i : (i + n + photos.length) % photos.length))

  return (
    <>
      <ul className="gallery">
        {photos.map((p, i) => (
          <li key={p.id}>
            <button type="button" onClick={() => setIndex(i)} aria-label={`Uvećaj sliku: ${p.caption ?? `${label} ${i + 1}`}`}>
              <img src={p.url} alt="" loading="lazy" />
            </button>
            {p.caption && <p>{p.caption}</p>}
            {onRemove && <button type="button" className="link" aria-label={`Ukloni sliku ${i + 1}`} onClick={() => onRemove(p.id)}>Ukloni</button>}
          </li>
        ))}
      </ul>
      <dialog ref={dialog} className="viewer" aria-label="Uvećana slika" onClose={() => setIndex(null)}
        onClick={e => { if (e.target === e.currentTarget) setIndex(null) }}
        onKeyDown={e => { if (e.key === 'ArrowRight') move(1); if (e.key === 'ArrowLeft') move(-1) }}>
        {photo && (
          <div>
            <img src={photo.url} alt={photo.caption ?? `${label} ${index! + 1}`} />
            <div className="viewer-bar">
              <p>{photo.caption} <span>{index! + 1} od {photos.length}</span></p>
              {photos.length > 1 && <><button type="button" className="quiet" onClick={() => move(-1)}>Prethodna</button><button type="button" className="quiet" onClick={() => move(1)}>Sledeća</button></>}
              <button type="button" className="quiet" onClick={() => setIndex(null)}>Zatvori</button>
            </div>
          </div>
        )}
      </dialog>
    </>
  )
}

/** Smanjuje sliku pre slanja: brže je, a nestaju i skriveni podaci kao što je lokacija snimanja. */
export async function shrink(file: File, max: number): Promise<Blob> {
  let bitmap: ImageBitmap
  try { bitmap = await createImageBitmap(file, { imageOrientation: 'from-image' }) }
  catch { throw new Error(`„${file.name}” nije slika koju pregledač ume da otvori. Probajte JPG ili PNG.`) }
  const scale = Math.min(1, max / Math.max(bitmap.width, bitmap.height))
  const canvas = document.createElement('canvas')
  canvas.width = Math.max(1, Math.round(bitmap.width * scale))
  canvas.height = Math.max(1, Math.round(bitmap.height * scale))
  const g = canvas.getContext('2d')!
  g.fillStyle = '#fff'
  g.fillRect(0, 0, canvas.width, canvas.height)
  g.drawImage(bitmap, 0, 0, canvas.width, canvas.height)
  bitmap.close()
  return new Promise((resolve, reject) =>
    canvas.toBlob(b => (b ? resolve(b) : reject(new Error('Slika nije mogla da se pripremi. Pokušajte sa drugom.'))), 'image/jpeg', 0.85))
}

// ---------- slike uz zahtev ----------

export const maxRequestPhotos = 6

/** Šalje slike jednu po jednu; vraća koliko ih nije uspelo i zašto. */
export async function uploadRequestPhotos(requestId: number, files: File[]) {
  let failed = 0, reason = ''
  for (const file of files) {
    try {
      const form = new FormData()
      form.append('file', await shrink(file, 1600), 'slika.jpg')
      await api.post(`/requests/${requestId}/photos`, form)
    } catch (e) { failed++; reason = (e as Error).message }
  }
  return failed ? `${failed === files.length ? 'Slike nisu poslate' : `Nije poslato slika: ${failed}`}. ${reason}` : ''
}

/** Izbor slika pre slanja zahteva, sa umanjenim prikazom. */
export function PhotoInput({ files, onChange }: { files: File[]; onChange: (f: File[]) => void }) {
  const [urls, setUrls] = useState<string[]>([])
  useEffect(() => {
    const u = files.map(f => URL.createObjectURL(f))
    setUrls(u)
    return () => u.forEach(URL.revokeObjectURL)
  }, [files])
  const pick = (e: ChangeEvent<HTMLInputElement>) => {
    onChange([...files, ...Array.from(e.target.files ?? []).filter(f => f.type.startsWith('image/'))].slice(0, maxRequestPhotos))
    e.target.value = ''
  }
  const full = files.length >= maxRequestPhotos
  return (
    <div className="photo-input">
      <span className="label">Slike (nije obavezno)</span>
      {urls.length > 0 && (
        <ul className="thumbs">
          {urls.map((u, i) => (
            <li key={u}><img src={u} alt={`Izabrana slika ${i + 1}`} />
              <button type="button" className="link" aria-label={`Ukloni sliku ${i + 1}`} onClick={() => onChange(files.filter((_, n) => n !== i))}>Ukloni</button></li>
          ))}
        </ul>
      )}
      <label className={full ? 'upload outline off' : 'upload outline'}>Dodaj slike
        <input type="file" accept="image/*" multiple disabled={full} onChange={pick} /></label>
      <small className="muted">Slikajte kvar ili prostor. Najviše {maxRequestPhotos} slika, vidi ih samo ovaj majstor.</small>
    </div>
  )
}

/** Učitava zaštićene slike zahteva i oslobađa ih kad više nisu potrebne. */
export function useRequestPhotos(requestId: number, ids: number[]) {
  const [photos, setPhotos] = useState<Photo[]>([])
  const [error, setError] = useState('')
  const loaded = useRef(new Map<number, string>())
  const key = ids.join()
  useEffect(() => {
    let live = true
    const show = () => setPhotos(ids.filter(i => loaded.current.has(i)).map(i => ({ id: i, url: loaded.current.get(i)!, caption: null })))
    setError('')
    Promise.all(ids.filter(i => !loaded.current.has(i)).map(async i => {
      const url = await getImage(`/requests/${requestId}/photos/${i}`)
      // Isti posao dvaput (npr. brzo ponovno otvaranje) ne sme da ostavi sliku u memoriji.
      if (!live || loaded.current.has(i)) URL.revokeObjectURL(url); else loaded.current.set(i, url)
    })).catch(e => { if (live) setError((e as Error).message) }).finally(() => { if (live) show() })
    return () => { live = false }
  }, [requestId, key])
  useEffect(() => () => { loaded.current.forEach(u => URL.revokeObjectURL(u)); loaded.current.clear() }, [])
  return { photos, error }
}
