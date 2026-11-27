import { Check, ChevronDown } from 'lucide-react'
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuTrigger } from '../../../components/ui/dropdown-menu'
import type { StaffMember } from '../types'

interface InterestRolesProps {
  member: StaffMember
  onApply: (roleId: string) => void
}

/**
 * Funções de interesse em uma linha, como as demais colunas: a 1ª opção e quantas outras existem. O menu mostra a ordem
 * completa; enquanto a pessoa não tem função no evento, escolher uma opção a atribui.
 */
export function InterestRoles({ member, onApply }: InterestRolesProps) {
  const [first, ...others] = member.preferredRoles
  if (!first) return <span className="text-muted-foreground">—</span>
  const assignable = member.roleId === null
  const stop = (event: { stopPropagation: () => void }) => event.stopPropagation()

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <button
          type="button"
          aria-label={`Funções de interesse de ${member.fullName}: ${member.preferredRoles.map((role, index) => `${index + 1}ª ${role.name}`).join(', ')}`}
          title={member.preferredRoles.map((role, index) => `${index + 1}ª ${role.name}`).join('\n')}
          className="group mx-auto inline-flex min-h-9 max-w-full items-center gap-1.5 rounded-md px-2 text-sm text-ink transition-colors hover:bg-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus"
          onClick={stop}
          onKeyDown={stop}
        >
          <span className="truncate">{first.name}</span>
          {others.length > 0 && (
            <span className="shrink-0 rounded-full bg-muted px-1.5 text-xs font-medium tabular-nums text-muted-foreground group-hover:bg-surface">+{others.length}</span>
          )}
          <ChevronDown aria-hidden="true" className="size-3.5 shrink-0 text-muted-foreground" />
        </button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="center" className="w-56" onClick={stop} onKeyDown={stop}>
        <DropdownMenuLabel className="text-xs font-medium text-muted-foreground">
          {assignable ? 'Atribuir função no evento' : 'Ordem de preferência'}
        </DropdownMenuLabel>
        {member.preferredRoles.map((role, index) => {
          const current = role.id === member.roleId
          return (
            <DropdownMenuItem
              key={role.id}
              disabled={!assignable}
              className="min-h-9 cursor-pointer gap-2.5 data-[disabled]:opacity-100"
              onSelect={() => assignable && onApply(role.id)}
            >
              <span className="w-5 shrink-0 text-xs font-semibold tabular-nums text-muted-foreground">{index + 1}ª</span>
              <span className={`flex-1 truncate ${current ? 'font-semibold text-ink' : assignable ? 'text-ink' : 'text-muted-foreground'}`}>{role.name}</span>
              {current && <Check aria-label="Função atual" className="size-4 text-success" />}
            </DropdownMenuItem>
          )
        })}
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
