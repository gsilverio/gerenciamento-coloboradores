import { RefreshCw, RotateCcw, Search } from 'lucide-react'
import type { CSSProperties, FormEvent, ReactNode } from 'react'
import { Button } from './ui/button'

/**
 * Cabeçalho padrão das telas de listagem: título e descrição à esquerda e "Atualizar" à direita, que recarrega a tela
 * inteira (as ações de cada listagem ficam na barra da própria grade).
 */
export function PageHeader({ title, description, onRefresh, refreshing = false }: { title: string; description?: ReactNode; onRefresh?: () => void; refreshing?: boolean }) {
  return (
    <header className="flex flex-wrap items-start justify-between gap-3">
      <div className="min-w-0">
        <h1 className="text-xl font-semibold">{title}</h1>
        {description && <p className="max-w-3xl text-sm text-muted-foreground">{description}</p>}
      </div>
      {onRefresh && (
        <Button type="button" variant="light" size="md" disabled={refreshing} onClick={onRefresh}>
          <RefreshCw className={refreshing ? 'animate-spin' : ''} /> Atualizar
        </Button>
      )}
    </header>
  )
}

interface FilterCardProps {
  /** Nome acessível do grupo de filtros. */
  label: string
  /** Quantidade de campos, para a grade da linha (os botões ficam na última coluna). */
  fields: number
  /** Aplica os filtros escolhidos ("Pesquisar" ou Enter). */
  onSearch: () => void
  /** Volta a listagem a todos os registros. */
  onClear: () => void
  /** Há algo para limpar (filtros aplicados, escolhidos ou busca). */
  canClear: boolean
  /** Alvo do tutorial. */
  tour?: string
  children: ReactNode
}

/**
 * Card de filtros das listagens, separado da grade: os campos só valem depois de "Pesquisar" (ou Enter); "Limpar" e
 * "Pesquisar" têm o mesmo tamanho. A busca textual continua na barra da grade e vale na hora.
 */
export function FilterCard({ label, fields, onSearch, onClear, canClear, tour, children }: FilterCardProps) {
  const submit = (event: FormEvent) => {
    event.preventDefault()
    onSearch()
  }
  return (
    <form
      data-tour={tour}
      aria-label={label}
      onSubmit={submit}
      style={{ '--filter-fields': fields } as CSSProperties}
      className="grid items-end gap-3 rounded-xl border border-line bg-surface px-4 py-3 shadow-xs sm:grid-cols-2 lg:grid-cols-[repeat(var(--filter-fields),minmax(140px,1fr))_auto]"
    >
      {children}
      <div className="flex gap-2 sm:col-span-2 lg:col-span-1">
        <Button type="button" variant="outline" size="md" className="flex-1 lg:w-32 lg:flex-none" disabled={!canClear} onClick={onClear}>
          <RotateCcw /> Limpar
        </Button>
        <Button type="submit" variant="primary" size="md" className="flex-1 lg:w-32 lg:flex-none">
          <Search /> Pesquisar
        </Button>
      </div>
    </form>
  )
}
