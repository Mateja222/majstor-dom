import '@fontsource-variable/archivo/wdth.css'
import './style.css'
import { StrictMode, useEffect, type ReactNode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter, Link, Navigate, NavLink, Route, Routes, useLocation } from 'react-router-dom'
import { Footer } from './Footer'
import { Logo } from './Logo'
import type { AdminSummary, BookingRequest, Role } from './api'
import { SessionProvider, useData, useSession } from './hooks'
import { Admin } from './pages/Admin'
import { Login, Register } from './pages/Auth'
import { CalendarPage } from './pages/Calendar'
import { CraftsmanPage } from './pages/Craftsman'
import { MyProfile } from './pages/MyProfile'
import { RequestPage } from './pages/Request'
import { Requests } from './pages/Requests'
import { Search } from './pages/Search'

function Header() {
  const { user, signOut } = useSession()
  const { data } = useData<BookingRequest[]>(user && user.role !== 'Admin' ? '/requests' : null, 15000)
  const { data: summary } = useData<AdminSummary>(user?.role === 'Admin' ? '/admin/summary' : null, 30000)
  const news = data?.filter(r =>
    r.unreadMessages > 0
    || (user!.role === 'Craftsman' && r.status === 'Pending')
    || (user!.role === 'Client' && r.status === 'InDiscussion' && r.proposedStartsAt)).length ?? 0
  return (
    <header className="top">
      <Link to="/" className="brand"><Logo /></Link>
      <nav aria-label="Glavni meni">
        {user?.role !== 'Craftsman' && <NavLink to="/" end>Majstori</NavLink>}
        {!user && <NavLink to="/prijava" className={({ isActive }) => (isActive ? 'only-phone active' : 'only-phone')}>Prijavi se</NavLink>}
        {user?.role === 'Admin' && (
          <NavLink to="/administracija">
            Administracija{!!summary?.reportedReviews && <span className="badge" aria-label={`${summary.reportedReviews} prijavljenih recenzija`}>{summary.reportedReviews}</span>}
          </NavLink>
        )}
        {user && user.role !== 'Admin' && (
          <NavLink to="/zahtevi">
            Zahtevi{news > 0 && <span className="badge" aria-label={`${news} traži pažnju`}>{news}</span>}
          </NavLink>
        )}
        {user?.role === 'Craftsman' && <><NavLink to="/kalendar">Kalendar</NavLink><NavLink to="/moj-profil">Profil</NavLink></>}
      </nav>
      <div className="account">
        {user
          ? <><span className="who">{user.fullName}</span><button className="link" onClick={signOut}>Odjavi se</button></>
          : <><NavLink to="/prijava" className="to-login">Prijavi se</NavLink><Link to="/registracija" className="button small">Napravi nalog</Link></>}
      </div>
    </header>
  )
}

/** Nova stranica počinje od vrha, a link sa # vodi do svog odeljka. */
function ScrollToPlace() {
  const { pathname, hash, key } = useLocation()
  useEffect(() => {
    if (hash) document.getElementById(hash.slice(1))?.scrollIntoView()
    else window.scrollTo(0, 0)
  }, [pathname, hash, hash && key])
  return null
}

/** Čuva stranicu od neprijavljenih i vraća ih na nju posle prijave. */
function Private({ role, children }: { role?: Role; children: ReactNode }) {
  const { user } = useSession()
  const location = useLocation()
  if (!user) return <Navigate to="/prijava" replace state={{ from: location.pathname + location.search }} />
  if (role && user.role !== role) return <Navigate to="/" replace />
  return children
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <SessionProvider>
        <ScrollToPlace />
        <Header />
        <main>
          <Routes>
            <Route path="/" element={<Search />} />
            <Route path="/majstor/:id" element={<CraftsmanPage />} />
            <Route path="/prijava" element={<Login />} />
            <Route path="/registracija" element={<Register />} />
            <Route path="/zahtevi" element={<Private><Requests /></Private>} />
            <Route path="/zahtevi/:id" element={<Private><RequestPage /></Private>} />
            <Route path="/administracija" element={<Private role="Admin"><Admin /></Private>} />
            <Route path="/kalendar" element={<Private role="Craftsman"><CalendarPage /></Private>} />
            <Route path="/moj-profil" element={<Private role="Craftsman"><MyProfile /></Private>} />
            <Route path="*" element={<div className="empty"><h1>Ova stranica ne postoji</h1><Link to="/">Nađi majstora</Link></div>} />
          </Routes>
        </main>
        <Footer />
      </SessionProvider>
    </BrowserRouter>
  </StrictMode>,
)
