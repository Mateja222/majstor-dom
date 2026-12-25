import { createContext, useCallback, useContext, useEffect, useRef, useState, type ReactNode } from 'react'
import { api, configureApi, type ApiError, type AuthResult, type User } from './api'

// ---------- prijava ----------

interface Session { user: User | null; signIn: (r: AuthResult) => void; signOut: () => void; updateUser: (u: Partial<User>) => void }
const SessionContext = createContext<Session>(null!)
export const useSession = () => useContext(SessionContext)
const storageKey = 'majstorbooking.session'

function loadSession(): AuthResult | null {
  try {
    const saved = JSON.parse(localStorage.getItem(storageKey) ?? 'null') as AuthResult | null
    return saved && new Date(saved.expiresAtUtc) > new Date() ? saved : null
  } catch { return null }
}

export function SessionProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState(loadSession)
  const store = (r: AuthResult | null) => {
    try { r ? localStorage.setItem(storageKey, JSON.stringify(r)) : localStorage.removeItem(storageKey) } catch { /* privatni režim */ }
    configureApi(r?.token ?? null, () => store(null))
    setSession(r)
  }
  // Mora pre prvog prikaza dece, jer ona odmah šalju zahteve.
  const ready = useRef(false)
  if (!ready.current) { configureApi(session?.token ?? null, () => store(null)); ready.current = true }

  // Odjava ili prijava u drugom tabu važi i ovde.
  useEffect(() => {
    const sync = (e: StorageEvent) => {
      if (e.key !== storageKey) return
      const s = loadSession()
      configureApi(s?.token ?? null, () => store(null))
      setSession(s)
    }
    window.addEventListener('storage', sync)
    return () => window.removeEventListener('storage', sync)
  }, [])

  const updateUser = (u: Partial<User>) => { if (session) store({ ...session, user: { ...session.user, ...u } }) }

  return (
    <SessionContext.Provider value={{ user: session?.user ?? null, signIn: store, signOut: () => store(null), updateUser }}>
      {children}
    </SessionContext.Provider>
  )
}

// ---------- podaci ----------

/** Učitava putanju i po želji je osvežava. path = null znači "još ne učitavaj". */
export function useData<T>(path: string | null, pollMs = 0) {
  const [state, setState] = useState<{ path: string | null; data?: T; error?: string }>({ path })
  const current = useRef(path)
  current.current = path
  const latest = useRef(0)

  const reload = useCallback(async (quiet = false) => {
    if (!path) return
    const ticket = ++latest.current
    try {
      const data = await api.get<T>(path)
      // Zastareli odgovor ne sme da pregazi noviji.
      if (current.current === path && ticket === latest.current) setState({ path, data })
    } catch (e) {
      if (!quiet && current.current === path && ticket === latest.current) setState({ path, error: (e as Error).message })
    }
  }, [path])

  useEffect(() => {
    reload()
    if (!pollMs) return
    const timer = setInterval(() => { if (!document.hidden) reload(true) }, pollMs)
    return () => clearInterval(timer)
  }, [reload, pollMs])

  const fresh = state.path === path
  return {
    data: fresh ? state.data : undefined,
    error: fresh ? state.error : undefined,
    reload,
    set: (data: T) => { latest.current++; setState({ path, data }) },
  }
}

/** Izvršava akciju, pamti grešku i sprečava dvostruko slanje. */
export function useAction() {
  const [busy, setBusy] = useState(false)
  const [error, setErrorText] = useState('')
  const [code, setCode] = useState<string>()
  const setError = (text: string) => { setErrorText(text); setCode(undefined) }
  const running = useRef(false)
  const run = async (action: () => Promise<unknown>) => {
    if (running.current) return false
    running.current = true
    setBusy(true); setError('')
    try { await action(); return true }
    catch (e) { setErrorText((e as Error).message); setCode((e as ApiError).code); return false }
    finally { running.current = false; setBusy(false) }
  }
  return { busy, error, code, run, setError }
}

export function useMedia(query: string) {
  const [match, setMatch] = useState(() => matchMedia(query).matches)
  useEffect(() => {
    const m = matchMedia(query)
    const update = () => setMatch(m.matches)
    m.addEventListener('change', update)
    return () => m.removeEventListener('change', update)
  }, [query])
  return match
}
