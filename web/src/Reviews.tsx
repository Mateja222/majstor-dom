import { useState, type FormEvent } from 'react'
import { api, type BookingRequest, type Paged, type PublicReview, type Review } from './api'
import { monthYear, plural, ratingText } from './format'
import { useAction, useData, useSession } from './hooks'
import { ErrorNote, Field, Loading } from './ui'
import { Icon } from './Icon'

const Star = ({ on }: { on: boolean }) => (
  <svg viewBox="0 0 24 24" className={on ? 'star on' : 'star'} aria-hidden="true">
    <path d="m12 2.500 2.900 6.200 6.800.8-5 4.700 1.300 6.700L12 17.600l-6 3.300 1.300-6.700-5-4.700 6.800-.8z" />
  </svg>
)

export const Stars = ({ value }: { value: number }) => (
  <span className="stars" role="img" aria-label={`Ocena ${ratingText(value)} od 5`}>
    <span>{[1, 2, 3, 4, 5].map(n => <Star key={n} on={false} />)}</span>
    <span className="filled" style={{ width: `${(value / 5) * 100}%` }}>{[1, 2, 3, 4, 5].map(n => <Star key={n} on />)}</span>
  </span>
)

export function RatingLine({ rating, count }: { rating: number | null; count: number }) {
  if (rating === null) return <span className="rating muted">Još nema recenzija</span>
  return <span className="rating"><Stars value={rating} /> <b>{ratingText(rating)}</b> ({plural(count, 'recenzija', 'recenzije', 'recenzija')})</span>
}

/** Sve recenzije na profilu majstora, sa rasporedom ocena. */
export function ReviewList({ craftsmanId, rating, counts }: { craftsmanId: number; rating: number | null; counts: number[] }) {
  const [shown, setShown] = useState(5)
  const { user } = useSession()
  const total = counts.reduce((a, b) => a + b, 0)
  const { data, error, reload } = useData<Paged<PublicReview>>(total ? `/craftsmen/${craftsmanId}/reviews?pageSize=${Math.min(shown, 50)}` : null)
  if (rating === null) return <p>Još nema recenzija. Ostavljaju ih samo klijenti kojima je posao urađen.</p>
  return (
    <>
      <div className="rating-summary">
        <div><strong>{ratingText(rating)}</strong><Stars value={rating} /><small>{plural(total, 'recenzija', 'recenzije', 'recenzija')}</small></div>
        <ol>
          {[5, 4, 3, 2, 1].map(n => (
            <li key={n} aria-label={`Ocena ${n}: ${counts[n - 1]}`}>
              <span>{n}</span><i><b style={{ width: `${(counts[n - 1] / total) * 100}%` }} /></i><span>{counts[n - 1]}</span>
            </li>
          ))}
        </ol>
      </div>
      {!data && !error ? <Loading /> : !data ? <Loading error={error} retry={reload} /> : (
        <ul className="reviews">
          {data.items.map(r => (
            <li key={r.id}>
              <p className="review-head"><Stars value={r.rating} /><b>{r.author}</b><span className="muted">{r.serviceName}, {monthYear(r.createdAtUtc)}</span></p>
              {r.comment && <p className="pre">{r.comment}</p>}
              {r.reply && <blockquote><b>Odgovor majstora</b><p className="pre">{r.reply}</p></blockquote>}
              {user && user.role !== 'Admin' && <Report id={r.id} />}
            </li>
          ))}
        </ul>
      )}
      {total > shown && shown < 50 && <button className="quiet" onClick={() => setShown(shown + 10)}>Prikaži još</button>}
    </>
  )
}

function Report({ id }: { id: number }) {
  const [state, setState] = useState<'closed' | 'open' | 'sent'>('closed')
  const { busy, error, run, setError } = useAction()
  if (state === 'sent') return <p className="saved" role="status">Prijava je poslata administratoru.</p>
  if (state === 'closed') return <button className="link report" onClick={() => setState('open')}>Prijavi recenziju</button>
  return (
    <form className="report-form" onSubmit={e => {
      e.preventDefault()
      const reason = String(new FormData(e.currentTarget).get('reason'))
      run(async () => { await api.post(`/reviews/${id}/report`, { reason }); setState('sent') })
    }}>
      <Field label="Šta nije u redu?" hint="Vidi samo administrator."><textarea name="reason" rows={2} maxLength={500} required autoFocus placeholder="Npr. uvrede, lični podaci, izmišljen posao" /></Field>
      <ErrorNote>{error}</ErrorNote>
      <div className="buttons"><button disabled={busy}>Pošalji prijavu</button><button type="button" className="quiet" onClick={() => { setError(''); setState('closed') }}>Nazad</button></div>
    </form>
  )
}

export const canReview = (r: BookingRequest) =>
  !r.isReviewRemoved && (r.status === 'Completed' || (r.status === 'Approved' && new Date(r.endsAt) <= new Date()))

/** Recenzija na stranici zahteva: klijent ocenjuje, majstor odgovara. */
export function RequestReview({ r, craftsman, onChange }: { r: BookingRequest; craftsman: boolean; onChange: () => void }) {
  const [editing, setEditing] = useState(false)
  const [rating, setRating] = useState(r.review?.rating ?? 0)
  const { busy, error, run, setError } = useAction()
  if (r.isReviewRemoved && !craftsman) return (
    <section className="block"><h2><Icon name="star" />Recenzija</h2><p>Administrator je uklonio vašu recenziju, pa se za ovaj posao ne može objaviti nova.</p></section>
  )
  if (!r.review && (craftsman || !canReview(r))) return null

  const save = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault()
    const comment = String(new FormData(e.currentTarget).get('comment'))
    if (!rating) { setError('Izaberite broj zvezdica.'); return }
    run(async () => { await api.put<Review>(`/requests/${r.id}/review`, { rating, comment }); setEditing(false); onChange() })
  }
  const reply = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault()
    const text = String(new FormData(e.currentTarget).get('reply'))
    run(async () => { await api.post<Review>(`/requests/${r.id}/review/reply`, { text }); onChange() })
  }
  const remove = () => {
    if (confirm('Obrisati recenziju? Ako je majstor odgovorio, nestaje i odgovor.'))
      run(async () => { await api.delete(`/requests/${r.id}/review`); setRating(0); setEditing(false); onChange() })
  }

  return (
    <section className="block review-box">
      <h2><Icon name="star" />{craftsman ? 'Recenzija klijenta' : r.review ? 'Vaša recenzija' : `Kako je radio majstor ${r.craftsmanName}?`}</h2>
      {r.review && !editing ? <>
        <p className="review-head"><Stars value={r.review.rating} /><b>{r.review.rating} od 5</b></p>
        {r.review.comment && <p className="pre">{r.review.comment}</p>}
        {r.review.reply && <blockquote><b>{craftsman ? 'Vaš odgovor' : 'Odgovor majstora'}</b><p className="pre">{r.review.reply}</p></blockquote>}
        {craftsman && !r.review.reply && (
          <form onSubmit={reply}>
            <Field label="Odgovor" hint="Vide ga svi na vašem profilu. Posle slanja ne može da se menja."><textarea name="reply" rows={3} maxLength={1000} required /></Field>
            <button disabled={busy}>Objavi odgovor</button>
          </form>
        )}
        {!craftsman && (
          <div className="buttons">
            {!r.review.reply && <button className="quiet" onClick={() => { setRating(r.review!.rating); setEditing(true) }}>Izmeni</button>}
            <button className="quiet danger" disabled={busy} onClick={remove}>Obriši</button>
          </div>
        )}
      </> : (
        <form onSubmit={save}>
          <fieldset className="star-input">
            <legend>Ocena</legend>
            <div>
              {[1, 2, 3, 4, 5].map(n => (
                <label key={n} title={`${n} od 5`}>
                  <input type="radio" name="rating" value={n} checked={rating === n} onChange={() => { setRating(n); setError('') }} aria-label={`${n} od 5`} />
                  <Star on={n <= rating} />
                </label>
              ))}
            </div>
          </fieldset>
          <Field label="Utisak (nije obavezno)" hint="Vide ga svi, uz vaše ime i prvo slovo prezimena.">
            <textarea name="comment" rows={4} maxLength={1000} defaultValue={r.review?.comment ?? ''} placeholder="Da li je došao na vreme, kako je uradio posao, da li je cena bila po dogovoru?" />
          </Field>
          <div className="buttons">
            <button disabled={busy}>{r.review ? 'Sačuvaj recenziju' : 'Objavi recenziju'}</button>
            {editing && <button type="button" className="quiet" onClick={() => { setEditing(false); setError('') }}>Nazad</button>}
          </div>
        </form>
      )}
      <ErrorNote>{error}</ErrorNote>
    </section>
  )
}
