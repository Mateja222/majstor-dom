import type { InputHTMLAttributes, ReactNode, SelectHTMLAttributes } from 'react'
import type { Status } from './api'
import { fromMinutes, statusNames } from './format'

export function Field({ label, hint, children }: { label: string; hint?: string; children: ReactNode }) {
  return (
    <label className="field">
      <span>{label}</span>
      {children}
      {hint && <small>{hint}</small>}
    </label>
  )
}

export function Input({ label, hint, ...props }: { label: string; hint?: string } & InputHTMLAttributes<HTMLInputElement>) {
  return <Field label={label} hint={hint}><input {...props} /></Field>
}

const quarters = Array.from({ length: 96 }, (_, i) => fromMinutes(i * 15))

/** Izbor vremena na 24 sata; ugrađeno polje pregledača ume da prikaže AM/PM. */
export function TimeSelect({ current, ...props }: { current: string } & SelectHTMLAttributes<HTMLSelectElement>) {
  const options = quarters.includes(current) ? quarters : [...quarters, current].sort()
  return <select {...props}>{options.map(t => <option key={t}>{t}</option>)}</select>
}

export const ErrorNote = ({ children }: { children?: ReactNode }) =>
  children ? <p className="error" role="alert">{children}</p> : null

export const StatusTag = ({ status }: { status: Status }) =>
  <span className={`status ${status}`}>{statusNames[status]}</span>

/** Administrator je proverio ko je majstor. */
export const Verified = () => <span className="verified">Proveren</span>

/** Jedno mesto za "učitava se" i "nije uspelo". */
export function Loading({ error, retry }: { error?: string; retry?: () => void }) {
  if (!error) return <p className="loading" role="status">Učitavanje…</p>
  return (
    <div className="empty">
      <ErrorNote>{error}</ErrorNote>
      {retry && <button className="quiet" onClick={() => retry()}>Pokušaj ponovo</button>}
    </div>
  )
}
