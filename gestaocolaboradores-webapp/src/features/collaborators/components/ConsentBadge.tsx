import { Hourglass } from 'lucide-react'

/** Pessoa vinda de outra empresa que ainda não aceitou o uso dos dados por esta: contato e endereço ficam ocultos. */
export function ConsentBadge() {
  return (
    <span className="inline-flex items-center gap-1 whitespace-nowrap rounded-full bg-primary/10 px-2 py-0.5 text-xs font-medium text-primary ring-1 ring-primary/30">
      <Hourglass aria-hidden="true" className="size-3" /> Aguardando aceite
    </span>
  )
}
