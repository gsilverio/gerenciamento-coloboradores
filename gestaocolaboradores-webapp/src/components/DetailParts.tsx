import type { ReactNode } from 'react'

/** Seção de um modal de detalhes: título discreto e conteúdo. */
export function DetailSection({ title, action, children }: { title: string; action?: ReactNode; children: ReactNode }) {
  return (
    <section className="flex flex-col gap-3">
      <div className="flex items-center justify-between gap-3">
        <h3 className="text-xs font-semibold uppercase tracking-wide text-muted-foreground">{title}</h3>
        {action}
      </div>
      {children}
    </section>
  )
}

/** Bloco com borda de um modal de detalhes: ícone e título no topo, conteúdo abaixo. */
export function DetailCard({ title, icon, className = '', children }: { title: string; icon: ReactNode; className?: string; children: ReactNode }) {
  return (
    <section className={`flex min-w-0 flex-col rounded-xl border border-line bg-surface ${className}`}>
      <h3 className="flex items-center gap-2 border-b border-line px-5 py-3 text-sm font-semibold text-ink">
        <span aria-hidden="true" className="flex size-7 items-center justify-center rounded-lg bg-primary/10 text-primary [&_svg]:size-4">
          {icon}
        </span>
        {title}
      </h3>
      <div className="flex-1 px-5 py-4">{children}</div>
    </section>
  )
}

/** Par rótulo/valor alinhado em grade; valor vazio aparece como travessão. */
export function DetailField({ label, children, wide }: { label: string; children: ReactNode; wide?: boolean }) {
  return (
    <div className={`min-w-0 ${wide ? 'sm:col-span-2' : ''}`}>
      <dt className="text-xs text-muted-foreground">{label}</dt>
      <dd className="mt-0.5 break-words text-sm font-medium text-ink">{children ?? <span className="font-normal text-muted-foreground">—</span>}</dd>
    </div>
  )
}

/** Iniciais para o avatar (primeiro e último nome). */
function initials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean)
  return ((parts[0]?.[0] ?? '') + (parts.length > 1 ? (parts.at(-1)?.[0] ?? '') : '')).toUpperCase()
}

export function Avatar({ name, size = 'md' }: { name: string; size?: 'sm' | 'md' | 'lg' }) {
  const classes = { sm: 'size-8 text-xs', md: 'size-10 text-sm', lg: 'size-12 text-base' }[size]
  return (
    <span aria-hidden="true" className={`inline-flex shrink-0 items-center justify-center rounded-full bg-primary/10 font-semibold text-primary ${classes}`}>
      {initials(name)}
    </span>
  )
}

/** Selo com texto e ícone (nunca só cor). */
export function Pill({ tone, icon, children }: { tone: 'success' | 'warning' | 'primary' | 'muted' | 'danger'; icon?: ReactNode; children: ReactNode }) {
  const tones = {
    success: 'bg-success/10 text-success ring-success/30',
    warning: 'bg-warning/10 text-warning ring-warning/30',
    primary: 'bg-primary/10 text-primary ring-primary/30',
    danger: 'bg-danger/10 text-danger ring-danger/30',
    muted: 'bg-muted text-muted-foreground ring-line',
  }[tone]
  return <span className={`inline-flex items-center gap-1 whitespace-nowrap rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ${tones}`}>{icon}{children}</span>
}

/** Número de destaque com rótulo, para o resumo no topo do modal. */
export function DetailStat({ label, value, children }: { label: string; value: ReactNode; children?: ReactNode }) {
  return (
    <div className="min-w-0 px-4 py-3">
      <p className="text-xs text-muted-foreground">{label}</p>
      <p className="mt-0.5 text-xl font-semibold leading-tight tabular-nums text-ink">{value}</p>
      {children}
    </div>
  )
}
