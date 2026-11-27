import { useState } from 'react'
import { CircleCheck, CircleX, ChevronDown, CircleDashed, StickyNote, TriangleAlert } from 'lucide-react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { Skeleton } from '../../../components/ui/skeleton'
import { useRemote } from '../../../hooks/useRemote'
import { formatCpf } from '../format'
import { listAllStaff } from '../services/eventsService'
import { staffToneClass } from '../staffTone'
import { attendanceLabels, type StaffFilters, type StaffMember } from '../types'

interface StaffByRoleProps {
  eventId: string
  filters: StaffFilters
  /** Muda após cada alteração confirmada, forçando nova consulta. */
  refreshKey: number
}

interface RoleGroup {
  key: string
  name: string
  members: StaffMember[]
}

/**
 * Visualização por função, só para consulta (as alterações são feitas na Lista): uma seção por função **que tem colaboradores
 * neste evento** (com os filtros atuais), "Sem função" primeiro, com totais no cabeçalho. Todas começam fechadas.
 */
export function StaffByRole({ eventId, filters, refreshKey }: StaffByRoleProps) {
  const dataKey = `${eventId}|${JSON.stringify(filters)}`
  const staff = useRemote(`${dataKey}|${refreshKey}`, (signal) => listAllStaff(eventId, filters, signal), dataKey)
  const [expanded, setExpanded] = useState<ReadonlySet<string>>(new Set())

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
    setExpanded((current) => {
      const next = new Set(current)
      if (next.has(key)) next.delete(key)
      else next.add(key)
      return next
    })

  return (
    <div className={`flex flex-col gap-3 ${staff.status === 'loading' ? 'opacity-70' : ''}`} aria-busy={staff.status === 'loading'}>
      {groups.map((group) => (
        <RoleSection key={group.key} group={group} open={expanded.has(group.key)} onToggle={() => toggle(group.key)} />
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

function RoleSection({ group, open, onToggle }: { group: RoleGroup; open: boolean; onToggle: () => void }) {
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
          <table className="w-full min-w-[640px] table-fixed text-sm">
            <colgroup>
              <col className="w-20" />
              <col />
              <col className="w-36" />
              <col className="w-40" />
              <col className="w-36" />
            </colgroup>
            <thead className="bg-canvas text-xs font-semibold uppercase tracking-wide text-muted-foreground">
              <tr className="border-b border-line">
                <th scope="col" className="px-4 py-2 text-center font-semibold">Sala</th>
                <th scope="col" className="px-3 py-2 text-left font-semibold">Nome</th>
                <th scope="col" className="px-3 py-2 text-center font-semibold">CPF</th>
                <th scope="col" className="px-3 py-2 text-center font-semibold">Presença</th>
                <th scope="col" className="px-3 py-2 text-center font-semibold">Alocação</th>
              </tr>
            </thead>
            <tbody>
              {group.members.map((member) => (
                <tr key={member.id} className={`border-b border-line last:border-b-0 ${staffToneClass(member) ?? 'hover:bg-canvas/60'}`}>
                  <td className="px-4 py-2 text-center text-muted-foreground tabular-nums">
                    <span className={member.roomUnregistered ? 'inline-flex items-center gap-1 font-medium text-warning' : undefined}>
                      {member.room ?? '—'}
                      {member.roomUnregistered && <TriangleAlert aria-label="Sala não cadastrada neste evento" className="size-3.5 shrink-0" />}
                    </span>
                  </td>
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
                  <td className="px-3 py-2 text-center">
                    <AttendanceBadge value={member.attendance} />
                  </td>
                  <td className="px-3 py-2 text-center">
                    <span
                      className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ${
                        member.allocated ? 'bg-success/10 text-success ring-success/30' : 'bg-muted text-muted-foreground ring-line'
                      }`}
                    >
                      {member.allocated ? 'Alocado' : 'Não alocado'}
                    </span>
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

/** Presença em selo com ícone e texto (nunca só cor). */
function AttendanceBadge({ value }: { value: StaffMember['attendance'] }) {
  const style =
    value === 'Present'
      ? { tone: 'bg-success/10 text-success ring-success/30', icon: <CircleCheck aria-hidden="true" className="size-3.5" /> }
      : value === 'Absent'
        ? { tone: 'bg-danger/10 text-danger ring-danger/30', icon: <CircleX aria-hidden="true" className="size-3.5" /> }
        : { tone: 'bg-muted text-muted-foreground ring-line', icon: <CircleDashed aria-hidden="true" className="size-3.5" /> }
  return (
    <span className={`inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ${style.tone}`}>
      {style.icon}
      {attendanceLabels[value]}
    </span>
  )
}
