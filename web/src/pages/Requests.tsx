import { useState } from 'react'
import { Link } from 'react-router-dom'
import type { BookingRequest } from '../api'
import { amount, plural, slotText, whenText } from '../format'
import { useData, useSession } from '../hooks'
import { canReview } from '../Reviews'
import { Loading, StatusTag } from '../ui'
import { Icon } from '../Icon'

const groups = [
  { key: 'open', label: 'Otvoreni', statuses: ['Pending', 'InDiscussion'] },
  { key: 'approved', label: 'Odobreni', statuses: ['Approved'] },
  { key: 'closed', label: 'Arhiva', statuses: ['Completed', 'Rejected', 'Cancelled'] },
]

export function Requests() {
  const { user } = useSession()
  const { data, error, reload } = useData<BookingRequest[]>('/requests', 10000)
  const [tab, setTab] = useState('open')
  if (!data) return <Loading error={error} retry={reload} />

  const group = groups.find(g => g.key === tab)!
  const items = data.filter(r => group.statuses.includes(r.status))
  // Odobreni poslovi idu redom kojim dolaze, ostalo od najnovijeg.
  if (tab === 'approved') items.sort((a, b) => a.startsAt.localeCompare(b.startsAt))
  const craftsman = user!.role === 'Craftsman'

  return (
    <section className="block">
      <h1><Icon name="inbox" />{craftsman ? 'Primljeni zahtevi' : 'Moji zahtevi'}</h1>
      <div className="tabs" role="group" aria-label="Prikaz zahteva">
        {groups.map(g => {
          const count = data.filter(r => g.statuses.includes(r.status)).length
          return <button key={g.key} aria-pressed={tab === g.key} onClick={() => setTab(g.key)}>{g.label} <span>{count}</span></button>
        })}
      </div>
      {items.length === 0 ? (
        <div className="empty">
          <h2>{tab === 'open' ? 'Nema otvorenih zahteva' : tab === 'approved' ? 'Nema odobrenih termina' : 'Arhiva je prazna'}</h2>
          {tab === 'open' && (craftsman
            ? <p>Novi zahtevi stižu ovde. Proverite da su vam <Link to="/moj-profil">usluge i radno vreme</Link> ažurni.</p>
            : <p><Link to="/">Nađite majstora</Link> i pošaljite prvi zahtev.</p>)}
        </div>
      ) : (
        <ul className="rows">
          {items.map(r => (
            <li key={r.id}>
              <Link to={`/zahtevi/${r.id}`} className="row request-row">
                <span><strong>{r.serviceName}{r.quantity !== null && r.unit && `, ${amount(r.quantity, r.unit)}`}</strong><small>{craftsman ? r.clientName : r.craftsmanName}{r.isCustom && ', po opisu'}{r.photoIds.length > 0 && `, ${plural(r.photoIds.length, 'slika', 'slike', 'slika')}`}</small></span>
                <span>{whenText(r)}
                  {r.proposedStartsAt && <small>Predloženo: {slotText(r.proposedStartsAt, r.proposedEndsAt!)}</small>}</span>
                <span className="row-end">
                  <StatusTag status={r.status} />
                  {!craftsman && !r.review && canReview(r) && <small className="todo">Ocenite majstora</small>}
                  {craftsman && r.review && !r.review.reply && <small className="todo">Recenzija: {r.review.rating} od 5</small>}
                  {r.unreadMessages > 0 && <small className="unread">{plural(r.unreadMessages, 'nova poruka', 'nove poruke', 'novih poruka')}</small>}
                </span>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
