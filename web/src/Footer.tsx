import { Link } from 'react-router-dom'
import type { Profession } from './api'
import { useData, useSession } from './hooks'
import { Logo } from './Logo'

export function Footer() {
  const { user } = useSession()
  const { data } = useData<Profession[]>('/professions')
  const popular = data?.filter(p => p.craftsmenCount > 0).slice(0, 6) ?? []
  return (
    <footer className="foot">
      <div className="foot-in">
        <div>
          <Logo size={44} />
          <p>Nađite majstora, izaberite slobodan termin i dogovorite posao na jednom mestu.</p>
        </div>
        <nav aria-label="Za klijente">
          <h2>Za klijente</h2>
          <Link to="/">Svi majstori</Link>
          <Link to="/#kako-radi">Kako radi</Link>
          {user?.role === 'Client' ? <Link to="/zahtevi">Moji zahtevi</Link> : !user && <Link to="/registracija">Napravite nalog</Link>}
        </nav>
        <nav aria-label={user?.role === 'Admin' ? 'Za administratora' : 'Za majstore'}>
          <h2>{user?.role === 'Admin' ? 'Za administratora' : 'Za majstore'}</h2>
          {user?.role === 'Craftsman'
            ? <><Link to="/zahtevi">Primljeni zahtevi</Link><Link to="/kalendar">Kalendar</Link><Link to="/moj-profil">Moj profil</Link></>
            : user?.role === 'Admin' ? <Link to="/administracija">Administracija</Link>
            : user ? <p>Za majstorski nalog se odjavite i registrujte drugom email adresom.</p>
            : <><Link to="/registracija?kao=majstor">Registrujte se kao majstor</Link><Link to="/prijava">Prijavite se</Link></>}
        </nav>
        {popular.length > 0 && (
          <nav aria-label="Profesije">
            <h2>Profesije</h2>
            {popular.map(p => <Link key={p.id} to={`/?profesija=${p.id}`}>{p.name}</Link>)}
          </nav>
        )}
      </div>
      <p className="foot-end">© {new Date().getFullYear()} Majstor Dom. Podaci o adresama i putevima: © <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">OpenStreetMap</a> saradnici.</p>
    </footer>
  )
}
