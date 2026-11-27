import { Lock } from 'lucide-react'
import type { ComponentProps } from 'react'
import { Input } from './ui/input'

/** Input que pode ficar bloqueado: fundo preenchido, sem destaque de foco de edição e com cadeado; o valor segue legível e selecionável. */
export function LockableInput({ locked, className = '', ...props }: ComponentProps<typeof Input> & { locked: boolean }) {
  return (
    <div className="relative">
      <Input
        {...props}
        readOnly={locked}
        className={`${className} ${locked ? 'cursor-not-allowed border-transparent bg-muted pr-10 font-medium text-ink shadow-none focus-visible:border-muted-foreground focus-visible:ring-0' : ''}`}
      />
      {locked && <Lock aria-hidden="true" className="pointer-events-none absolute right-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />}
    </div>
  )
}
