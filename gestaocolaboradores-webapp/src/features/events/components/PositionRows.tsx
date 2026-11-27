import { Minus, Plus, Trash2 } from 'lucide-react'
import { Button } from '../../../components/ui/button'
import { Input } from '../../../components/ui/input'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import { parsePositiveInt, type PositionDraft } from '../roomDraft'
import type { RoleOption } from '../types'

interface PositionRowsProps {
  roles: RoleOption[]
  positions: PositionDraft[]
  onChange: (positions: PositionDraft[]) => void
  /** Texto mostrado quando não há nenhuma função na lista. */
  emptyText?: string
}

/** Tabela de função e quantidade de vagas, sem repetir função; a quantidade tem botões de menos e mais. */
export function PositionRows({ roles, positions, onChange, emptyText = 'Nenhuma função adicionada.' }: PositionRowsProps) {
  const update = (key: number, patch: Partial<PositionDraft>) => onChange(positions.map((position) => (position.key === key ? { ...position, ...patch } : position)))
  const step = (position: PositionDraft, delta: number) => {
    const current = parsePositiveInt(position.quantity) ?? 0
    update(position.key, { quantity: String(Math.min(999, Math.max(1, current + delta))) })
  }
  const add = () => onChange([...positions, { key: Math.max(-1, ...positions.map((item) => item.key)) + 1, roleId: '', quantity: '1' }])
  const allUsed = roles.length > 0 && positions.length >= roles.length

  return (
    <div className="clear-both flex flex-col gap-2">
      <div className="overflow-hidden rounded-lg border border-line">
        <div aria-hidden="true" className="grid grid-cols-[1fr_8.5rem_2.25rem] gap-3 border-b border-line bg-canvas px-3 py-2 text-xs font-semibold uppercase tracking-wide text-muted-foreground">
          <span>Função</span>
          <span className="text-center">Vagas</span>
          <span />
        </div>
        {positions.length === 0 ? (
          <p className="px-3 py-4 text-center text-sm text-muted-foreground">{emptyText}</p>
        ) : (
          <ul className="divide-y divide-line">
            {positions.map((position, index) => {
              const quantity = parsePositiveInt(position.quantity) ?? 0
              return (
                <li key={position.key} className="grid grid-cols-[1fr_8.5rem_2.25rem] items-center gap-3 px-3 py-2">
                  <Select value={position.roleId} onValueChange={(roleId) => update(position.key, { roleId })}>
                    <SelectTrigger aria-label={`Função da linha ${index + 1}`}>
                      <SelectValue placeholder="Escolha a função" />
                    </SelectTrigger>
                    <SelectContent>
                      {roles
                        .filter((role) => role.id === position.roleId || !positions.some((other) => other.roleId === role.id))
                        .map((role) => (
                          <SelectItem key={role.id} value={role.id}>
                            {role.name}
                          </SelectItem>
                        ))}
                    </SelectContent>
                  </Select>
                  <div className="flex items-center rounded-md border border-input bg-surface">
                    <button
                      type="button"
                      aria-label="Diminuir vagas"
                      disabled={quantity <= 1}
                      onClick={() => step(position, -1)}
                      className="flex size-9 shrink-0 items-center justify-center rounded-l-md text-muted-foreground hover:bg-muted hover:text-ink focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus disabled:opacity-40"
                    >
                      <Minus className="size-4" />
                    </button>
                    <Input
                      aria-label={`Quantidade de vagas da linha ${index + 1}`}
                      inputMode="numeric"
                      maxLength={3}
                      value={position.quantity}
                      onChange={(e) => update(position.key, { quantity: e.target.value.replace(/\D/g, '') })}
                      className="h-9 min-w-0 rounded-none border-0 px-0 text-center tabular-nums shadow-none focus-visible:ring-0"
                    />
                    <button
                      type="button"
                      aria-label="Aumentar vagas"
                      disabled={quantity >= 999}
                      onClick={() => step(position, 1)}
                      className="flex size-9 shrink-0 items-center justify-center rounded-r-md text-muted-foreground hover:bg-muted hover:text-ink focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus disabled:opacity-40"
                    >
                      <Plus className="size-4" />
                    </button>
                  </div>
                  <Button
                    type="button"
                    variant="ghost"
                    mode="icon"
                    size="icon"
                    className="size-9 text-muted-foreground hover:bg-danger/10 hover:text-danger"
                    aria-label={`Retirar a função da linha ${index + 1}`}
                    title="Retirar função"
                    onClick={() => onChange(positions.filter((item) => item.key !== position.key))}
                  >
                    <Trash2 />
                  </Button>
                </li>
              )
            })}
          </ul>
        )}
      </div>
      <button
        type="button"
        disabled={allUsed}
        onClick={add}
        className="flex min-h-10 w-full items-center justify-center gap-2 rounded-lg border border-dashed border-line text-sm font-medium text-primary transition-colors hover:border-primary/50 hover:bg-primary/5 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus disabled:cursor-not-allowed disabled:text-muted-foreground disabled:hover:bg-transparent"
      >
        <Plus className="size-4" /> {allUsed ? 'Todas as funções já estão na lista' : 'Adicionar função'}
      </button>
    </div>
  )
}
