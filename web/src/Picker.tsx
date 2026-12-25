import { useEffect, useId, useRef, useState, type CSSProperties, type KeyboardEvent } from 'react'
import { plain } from './format'

export interface Option { value: string; label: string; count?: number }

/** Padajući meni sa kojim se radi mišem, prstom ili tastaturom (strelice, početna slova, Enter, Esc). */
export function Picker({ label, options, value, onChange }: {
  label: string; options: Option[]; value: string; onChange: (value: string) => void
}) {
  const id = useId()
  const root = useRef<HTMLDivElement>(null)
  const button = useRef<HTMLButtonElement>(null)
  const list = useRef<HTMLUListElement>(null)
  const [open, setOpen] = useState(false)
  const [active, setActive] = useState(0)
  const typed = useRef({ text: '', at: 0 })
  const selected = Math.max(0, options.findIndex(o => o.value === value))

  const show = () => { setActive(selected); setOpen(true) }
  const close = () => { setOpen(false); button.current?.focus() }
  const choose = (i: number) => { onChange(options[i].value); close() }

  useEffect(() => {
    if (!open) return
    list.current?.focus({ preventScroll: true })
    const outside = (e: PointerEvent) => { if (!root.current?.contains(e.target as Node)) setOpen(false) }
    document.addEventListener('pointerdown', outside)
    return () => document.removeEventListener('pointerdown', outside)
  }, [open])
  useEffect(() => { if (open) document.getElementById(`${id}-${active}`)?.scrollIntoView({ block: 'nearest' }) }, [open, active, id])

  const onKey = (e: KeyboardEvent) => {
    const last = options.length - 1
    if (e.key === 'ArrowDown') setActive(Math.min(active + 1, last))
    else if (e.key === 'ArrowUp') setActive(Math.max(active - 1, 0))
    else if (e.key === 'Home') setActive(0)
    else if (e.key === 'End') setActive(last)
    else if (e.key === 'Enter' || (e.key === ' ' && !typed.current.text)) choose(active)
    else if (e.key === 'Escape') close()
    else if (e.key === 'Tab') { setOpen(false); return }
    else if (e.key.length === 1 && !e.ctrlKey && !e.metaKey) {
      const now = Date.now()
      typed.current = { text: (now - typed.current.at < 700 ? typed.current.text : '') + plain(e.key), at: now }
      const hit = options.findIndex(o => plain(o.label).startsWith(typed.current.text))
      if (hit >= 0) setActive(hit)
    } else return
    e.preventDefault()
  }

  return (
    <div className="picker" ref={root}>
      <button ref={button} type="button" className="picker-button" aria-haspopup="listbox" aria-expanded={open}
        aria-label={`${label}: ${options[selected]?.label ?? ''}`}
        onClick={() => (open ? close() : show())}
        onKeyDown={e => { if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { e.preventDefault(); show() } }}>
        <span>{options[selected]?.label ?? '…'}</span>
        <svg viewBox="0 0 12 8" aria-hidden="true"><path d="m1.500 1.500 4.500 4.500 4.500-4.500" fill="none" stroke="currentColor" strokeWidth="2.200" /></svg>
      </button>
      {open && (
        <ul ref={list} className={options.length > 8 ? 'picker-list two' : 'picker-list'} role="listbox" tabIndex={-1} aria-label={label}
          style={{ '--rows': Math.ceil(options.length / 2) } as CSSProperties}
          aria-activedescendant={`${id}-${active}`} onKeyDown={onKey}>
          {options.map((o, i) => (
            <li key={o.value} id={`${id}-${i}`} role="option" aria-selected={i === selected}
              className={i === active ? 'active' : undefined} onPointerMove={() => i !== active && setActive(i)} onClick={() => choose(i)}>
              <span>{o.label}</span>
              {o.count !== undefined && <small aria-label={`majstora: ${o.count}`}>{o.count}</small>}
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
