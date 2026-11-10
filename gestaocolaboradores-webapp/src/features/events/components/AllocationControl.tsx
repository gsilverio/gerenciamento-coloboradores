import { Check } from 'lucide-react'

interface AllocationControlProps {
  name: string
  allocated: boolean
  busy: boolean
  onChange: (allocated: boolean) => void
}

/**
 * Marcação rápida de alocação: alocado = check branco em círculo verde sólido;
 * não alocado = pílula neutra com o texto. Clique alterna.
 */
export function AllocationControl({ name, allocated, busy, onChange }: AllocationControlProps) {
  return (
    <button
      type="button"
      aria-pressed={allocated}
      aria-label={allocated ? `${name}: alocado. Clique para desfazer` : `${name}: não alocado. Clique para marcar como alocado`}
      title={allocated ? 'Alocado (clique para desfazer)' : 'Marcar como alocado'}
      disabled={busy}
      onClick={(event) => {
        event.stopPropagation()
        onChange(!allocated)
      }}
      onKeyDown={(event) => event.stopPropagation()}
      className={
        allocated
          ? 'inline-flex size-8 items-center justify-center rounded-full bg-success text-white transition-colors hover:bg-success/90 disabled:opacity-60'
          : 'inline-flex h-7 items-center rounded-full border border-slate-300 bg-slate-100 px-2.5 text-xs font-medium text-slate-600 transition-colors hover:border-success/50 hover:bg-success/10 hover:text-success disabled:opacity-60'
      }
    >
      {allocated ? (
        <Check aria-hidden="true" className="size-4" strokeWidth={3} />
      ) : (
        <span data-list-nowrap="">Não alocado</span>
      )}
    </button>
  )
}
