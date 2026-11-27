import { Clock3 } from 'lucide-react'

/** Identifica cadastro importado que a pessoa ainda não concluiu. */
export function PendingBadge() {
  return (
    <span className="inline-flex items-center gap-1 whitespace-nowrap rounded-full bg-warning/10 px-2 py-0.5 text-xs font-medium text-warning ring-1 ring-warning/30">
      <Clock3 aria-hidden="true" className="size-3" /> Cadastro pendente
    </span>
  )
}
