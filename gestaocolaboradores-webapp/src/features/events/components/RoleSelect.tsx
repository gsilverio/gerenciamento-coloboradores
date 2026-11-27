import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import type { RoleOption, StaffMember } from '../types'

const NO_ROLE = '__none'

interface RoleSelectProps {
  member: StaffMember
  roles: RoleOption[]
  disabled?: boolean
  onChange: (roleId: string | null) => void
}

/** Função editável na listagem: select padrão que salva ao escolher (inclui "Sem função"). */
export function RoleSelect({ member, roles, disabled, onChange }: RoleSelectProps) {
  const value = member.roleId ?? NO_ROLE
  return (
    <div onClick={(e) => e.stopPropagation()} onKeyDown={(e) => e.stopPropagation()}>
      <Select value={value} disabled={disabled} onValueChange={(next) => next !== value && onChange(next === NO_ROLE ? null : next)}>
        <SelectTrigger
          size="sm"
          aria-label={`Função de ${member.fullName}: ${member.roleName ?? 'sem função'}`}
          className={`h-8 w-full border-line bg-white ps-6 shadow-none hover:border-muted-foreground ${member.roleId ? '' : 'text-muted-foreground italic'}`}
        >
          {/* Texto centralizado; o recuo à esquerda compensa a seta, para o centro ficar no meio do campo. */}
          <span className="min-w-0 flex-1 truncate text-center">
            <SelectValue />
          </span>
        </SelectTrigger>
        <SelectContent>
          <SelectItem value={NO_ROLE}>Sem função</SelectItem>
          {roles.map((r) => (
            <SelectItem key={r.id} value={r.id}>
              {r.name}
            </SelectItem>
          ))}
          {member.roleId && !roles.some((r) => r.id === member.roleId) && <SelectItem value={member.roleId}>{member.roleName}</SelectItem>}
        </SelectContent>
      </Select>
    </div>
  )
}
