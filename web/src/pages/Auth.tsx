import { useState, type FormEvent } from 'react'
import { Link, Navigate, useLocation, useSearchParams } from 'react-router-dom'
import { api, type AuthResult, type Profession, type Role } from '../api'
import { useAction, useData, useSession } from '../hooks'
import { ErrorNote, Field, Input } from '../ui'
import { Icon } from '../Icon'

const formValues = (e: FormEvent<HTMLFormElement>) => {
  e.preventDefault()
  return Object.fromEntries(new FormData(e.currentTarget)) as Record<string, string>
}

export function Login() {
  const { user, signIn } = useSession()
  const { busy, error, run } = useAction()
  const from = (useLocation().state as { from?: string } | null)?.from
  if (user) return <Navigate to={user.role === 'Admin' ? '/administracija' : from ?? (user.role === 'Craftsman' ? '/zahtevi' : '/')} replace />

  return (
    <form className="narrow block" onSubmit={e => { const v = formValues(e); run(async () => signIn(await api.post<AuthResult>('/auth/login', v))) }}>
      <h1><Icon name="key" />Prijavi se</h1>
      <Input label="Email" name="email" type="email" autoComplete="email" required />
      <Input label="Lozinka" name="password" type="password" autoComplete="current-password" required />
      <ErrorNote>{error}</ErrorNote>
      <button disabled={busy}>Prijavi se</button>
      <p>Nemate nalog? <Link to="/registracija" state={{ from }}>Napravite ga</Link></p>
    </form>
  )
}

export function Register() {
  const { user, signIn } = useSession()
  const { busy, error, run } = useAction()
  const from = (useLocation().state as { from?: string } | null)?.from
  const [params] = useSearchParams()
  const [role, setRole] = useState<Role>(params.get('kao') === 'majstor' ? 'Craftsman' : 'Client')
  const { data: professions } = useData<Profession[]>('/professions')
  if (user) return <Navigate to={user.role === 'Craftsman' ? '/moj-profil' : from ?? '/'} replace />

  const submit = (e: FormEvent<HTMLFormElement>) => {
    const v = formValues(e)
    run(async () => signIn(role === 'Client'
      ? await api.post<AuthResult>('/auth/register/client', v)
      : await api.post<AuthResult>('/auth/register/craftsman',
          { ...v, professionId: Number(v.professionId), yearsOfExperience: Number(v.yearsOfExperience) || 0 })))
  }

  return (
    <form className="narrow block" onSubmit={submit}>
      <h1><Icon name="person" />Napravi nalog</h1>
      <fieldset className="choice">
        <legend className="sr-only">Vrsta naloga</legend>
        <label><input type="radio" name="role" checked={role === 'Client'} onChange={() => setRole('Client')} /><span>Tražim majstora</span></label>
        <label><input type="radio" name="role" checked={role === 'Craftsman'} onChange={() => setRole('Craftsman')} /><span>Ja sam majstor</span></label>
      </fieldset>
      <Input label="Ime i prezime" name="fullName" autoComplete="name" maxLength={100} required />
      <Input label="Telefon" name="phone" type="tel" autoComplete="tel" maxLength={30} required hint="Druga strana ga vidi tek kad je termin odobren." />
      {role === 'Craftsman' && <>
        <Field label="Profesija">
          <select name="professionId" required defaultValue="">
            <option value="" disabled>Izaberite</option>
            {professions?.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
          </select>
        </Field>
        <Input label="Grad" name="city" autoComplete="address-level2" maxLength={100} required />
        <Input label="Godine iskustva" name="yearsOfExperience" type="number" min={0} max={70} defaultValue={0} />
      </>}
      <Input label="Email" name="email" type="email" autoComplete="email" maxLength={200} required />
      <Input label="Lozinka" name="password" type="password" autoComplete="new-password" minLength={8} maxLength={100} required hint="Najmanje 8 karaktera." />
      <ErrorNote>{error}</ErrorNote>
      <button disabled={busy}>Napravi nalog</button>
      <p>Već imate nalog? <Link to="/prijava" state={{ from }}>Prijavite se</Link></p>
    </form>
  )
}
