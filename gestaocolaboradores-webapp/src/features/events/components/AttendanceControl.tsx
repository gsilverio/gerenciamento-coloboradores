import { Check, X } from 'lucide-react'
import type { AttendanceStatus } from '../types'

interface AttendanceControlProps {
  name: string
  value: AttendanceStatus
  busy: boolean
  onChange: (value: AttendanceStatus) => void
}

/**
 * Marcação rápida de presença na grade: "Presente" e "Ausente" como botões alternáveis;
 * clicar no estado ativo volta para "Pendente".
 */
export function AttendanceControl({ name, value, busy, onChange }: AttendanceControlProps) {
  const toggle = (target: AttendanceStatus) => onChange(value === target ? 'Pending' : target)
  const base = 'inline-flex h-8 items-center gap-1 px-2.5 text-xs font-medium transition-colors disabled:opacity-60'
  return (
    <div role="group" aria-label={`Presença de ${name}`} className="inline-flex overflow-hidden rounded-md border border-line" onClick={(e) => e.stopPropagation()}>
      <button
        type="button"
        aria-pressed={value === 'Present'}
        disabled={busy}
        onClick={() => toggle('Present')}
        className={`${base} ${value === 'Present' ? 'bg-success text-white' : 'bg-white text-muted hover:bg-soft'}`}
      >
        <Check aria-hidden="true" className="size-3.5" />
        Presente
      </button>
      <button
        type="button"
        aria-pressed={value === 'Absent'}
        disabled={busy}
        onClick={() => toggle('Absent')}
        className={`${base} border-l border-line ${value === 'Absent' ? 'bg-danger text-white' : 'bg-white text-muted hover:bg-soft'}`}
      >
        <X aria-hidden="true" className="size-3.5" />
        Ausente
      </button>
    </div>
  )
}
