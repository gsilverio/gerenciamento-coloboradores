import { useState } from 'react'
import { ChevronDown, Pencil, StickyNote, Trash2 } from 'lucide-react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { Button } from '../../../components/ui/button'
import { Skeleton } from '../../../components/ui/skeleton'
import { useRemote } from '../../../hooks/useRemote'
import { formatCpf } from '../format'
import { listAllStaff } from '../services/eventsService'
import { staffToneClass } from '../staffTone'
import type { AttendanceStatus, RoleOption, StaffFilters, StaffMember } from '../types'
import { AllocationControl } from './AllocationControl'
import { AttendanceControl } from './AttendanceControl'
import { RoleSelect } from './RoleSelect'

interface StaffByRoleProps {
  eventId: string
  roles: RoleOption[]
  filters: StaffFilters
  /** Muda após cada alteração confirmada, forçando nova consulta. */
  refreshKey: number
  onEdit: (member: StaffMember) => void
  onRemove: (member: StaffMember) => void
  onAttendance: (member: StaffMember, value: AttendanceStatus) => void
  onAllocation: (member: StaffMember, value: boolean) => void
  /** Troca de função pelo select da linha (null = sem função). */
  onChangeRole: (member: StaffMember, roleId: string | null) => void
}

interface RoleGroup {
  key: string
  name: string
  members: StaffMember[]
}

/**
 * Visualização por função: uma seção por função **que tem colaboradores neste evento** (com os filtros atuais),
 * "Sem função" primeiro. Cada seção é uma lista compacta alinhada como tabela, recolhível, com totais no cabeçalho.
 */
export function StaffByRole(props: StaffByRoleProps) {
  const { eventId, filters, refreshKey } = props
  const dataKey = `${eventId}|${JSON.stringify(filters)}`
  const staff = useRemote(`${dataKey}|${refreshKey}`, (signal) => listAllStaff(eventId, filters, signal), dataKey)
  const [collapsed, setCollapsed] = useState<ReadonlySet<string>>(new Set())

  if (staff.status === 'error') return <ErrorAlert error={staff.error} onRetry={staff.reload} />
  if (!staff.data) return <Skeleton className="h-64 w-full rounded-xl" />

  const groups = groupByRole(staff.data)
  if (groups.length === 0) {
    return (
      <p className="rounded-xl border border-dashed border-line bg-surface px-4 py-10 text-center text-sm text-muted-foreground">
        Nenhum colaborador corresponde aos filtros.
      </p>
    )
  }

  const toggle = (key: string) =>
    setCollapsed((current) => {
      const next = new Set(current)
      if (next.has(key)) next.delete(key)
      else next.add(key)
      return next
    })

  return (
    <div className={`flex flex-col gap-3 ${staff.status === 'loading' ? 'opacity-70' : ''}`} aria-busy={staff.status === 'loading'}>
      {groups.map((group) => (
        <RoleSection key={group.key} group={group} open={!collapsed.has(group.key)} onToggle={() => toggle(group.key)} view={props} />
      ))}
    </div>
  )
}

function groupByRole(members: StaffMember[]): RoleGroup[] {
  const map = new Map<string, RoleGroup>()
  for (const member of members) {
    const key = member.roleId ?? '__none'
    const group = map.get(key) ?? { key, name: member.roleName ?? 'Sem função', members: [] }
    group.members.push(member)
    map.set(key, group)
  }
  return [...map.values()].sort((a, b) => {
    if (a.key === '__none') return -1
    if (b.key === '__none') return 1
    return a.name.localeCompare(b.name, 'pt-BR')
  })
}

function RoleSection({ group, open, onToggle, view }: { group: RoleGroup; open: boolean; onToggle: () => void; view: StaffByRoleProps }) {
  const present = group.members.filter((m) => m.attendance === 'Present').length
  const absent = group.members.filter((m) => m.attendance === 'Absent').length
  const allocated = group.members.filter((m) => m.allocated).length
  const headingId = `role-group-${group.key}`
  const unassigned = group.key === '__none'

  return (
    <section aria-labelledby={headingId} className="overflow-hidden rounded-xl border border-line bg-surface shadow-xs">
      <button
        type="button"
        onClick={onToggle}
        aria-expanded={open}
        className={`flex w-full flex-wrap items-center gap-x-4 gap-y-1 px-4 py-3 text-left hover:bg-canvas ${open ? 'border-b border-line' : ''}`}
      >
        <ChevronDown aria-hidden="true" className={`size-4 shrink-0 text-muted-foreground transition-transform ${open ? '' : '-rotate-90'}`} />
        <h3 id={headingId} className={`text-sm font-semibold ${unassigned ? 'text-warning' : 'text-ink'}`}>
          {group.name}
        </h3>
        <span className="rounded-full bg-canvas px-2 py-0.5 text-xs font-medium tabular-nums text-muted-foreground ring-1 ring-line">
          {group.members.length}
        </span>
        <span className="ml-auto flex flex-wrap items-center gap-3 text-xs tabular-nums text-muted-foreground">
          <span>
            <strong className="font-semibold text-success">{present}</strong> presentes
          </span>
          <span>
            <strong className="font-semibold text-danger">{absent}</strong> ausentes
          </span>
          <span>
            <strong className="font-semibold text-ink">{allocated}</strong> alocados
          </span>
        </span>
      </button>

      {open && (
        <div className="overflow-x-auto">
          <table className="w-full min-w-[860px] table-fixed text-sm">
            <colgroup>
              <col className="w-20" />
              <col />
              <col className="w-36" />
              <col className="w-48" />
              <col className="w-40" />
              <col className="w-32" />
              <col className="w-24" />
            </colgroup>
            <thead className="sr-only">
              <tr>
                <th>Sala</th>
                <th>Nome</th>
                <th>CPF</th>
                <th>Função</th>
                <th>Presença</th>
                <th>Alocado</th>
                <th>Ações</th>
              </tr>
            </thead>
            <tbody>
              {group.members.map((member) => (
                <tr key={member.id} className={`border-b border-line last:border-b-0 ${staffToneClass(member) ?? 'hover:bg-canvas/60'}`}>
                  <td className="px-4 py-2 text-center text-muted-foreground tabular-nums">{member.room ?? '—'}</td>
                  <td className="px-3 py-2">
                    <div className="flex min-w-0 items-center gap-1.5">
                      <span className="truncate font-medium text-ink" title={member.fullName}>
                        {member.fullName}
                      </span>
                      {member.notes && (
                        <span title={member.notes} className="shrink-0">
                          <StickyNote aria-label={`Observação: ${member.notes}`} className="size-3.5 text-warning" />
                        </span>
                      )}
                    </div>
                  </td>
                  <td className="px-3 py-2 text-center text-muted-foreground tabular-nums">{formatCpf(member.cpf)}</td>
                  <td className="px-3 py-2">
                    <RoleSelect member={member} roles={view.roles} onChange={(roleId) => view.onChangeRole(member, roleId)} />
                  </td>
                  <td className="px-3 py-2">
                    <AttendanceControl name={member.fullName} value={member.attendance} busy={false} onChange={(value) => view.onAttendance(member, value)} />
                  </td>
                  <td className="px-3 py-2 text-center">
                    <AllocationControl name={member.fullName} allocated={member.allocated} busy={false} onChange={(value) => view.onAllocation(member, value)} />
                  </td>
                  <td className="px-3 py-2">
                    <div className="flex items-center justify-center gap-1">
                      <Button type="button" variant="ghost" mode="icon" size="icon" className="size-8 text-muted-foreground" aria-label={`Editar ${member.fullName}`} onClick={() => view.onEdit(member)}>
                        <Pencil />
                      </Button>
                      <Button
                        type="button"
                        variant="ghost"
                        mode="icon"
                        size="icon"
                        className="size-8 text-muted-foreground hover:bg-danger/10 hover:text-danger"
                        aria-label={`Remover ${member.fullName} do evento`}
                        onClick={() => view.onRemove(member)}
                      >
                        <Trash2 />
                      </Button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}
