import { useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Plus, Search } from 'lucide-react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { PagedDataGrid } from '../../../components/PagedDataGrid'
import { RowActions } from '../../../components/RowActions'
import { Button } from '../../../components/ui/button'
import { Input } from '../../../components/ui/input'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { usePagedRemote } from '../../../hooks/useRemote'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { formatCpf } from '../format'
import { listStaff, registerAttendance, removeStaffMember } from '../services/eventsService'
import { attendanceLabels, attendanceStatuses, type AttendanceStatus, type RoleOption, type RoomFilter, type StaffFilters, type StaffMember, type StaffRoom } from '../types'
import { AttendanceControl } from './AttendanceControl'
import { StaffFormDialog } from './StaffFormDialog'

const ALL = '__all'
const NO_ROOM = '__none'

interface StaffPanelProps {
  eventId: string
  roles: RoleOption[]
  rooms: StaffRoom[]
  /** Chamado após qualquer alteração confirmada, para atualizar totais e salas do evento. */
  onChanged: () => void
}

/** Gestão dos colaboradores do evento: filtros, grade com presença rápida, inclusão, edição e remoção. */
export function StaffPanel({ eventId, roles, rooms, onChanged }: StaffPanelProps) {
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const [roleId, setRoleId] = useState<string | null>(null)
  const [room, setRoom] = useState<RoomFilter>({ kind: 'all' })
  const [attendance, setAttendance] = useState<AttendanceStatus | null>(null)
  const filters: StaffFilters = { search: debouncedSearch, roleId, room, attendance }

  const staff = usePagedRemote(`${eventId}|${JSON.stringify(filters)}`, (pagination, signal) => listStaff(eventId, filters, pagination, signal), 50)

  const [formOpen, setFormOpen] = useState(false)
  const [editing, setEditing] = useState<StaffMember | undefined>()
  const [removing, setRemoving] = useState<StaffMember | undefined>()
  const [busyIds, setBusyIds] = useState<ReadonlySet<string>>(new Set())
  const [actionError, setActionError] = useState<ApiError | null>(null)

  const afterChange = () => {
    staff.reload()
    onChanged()
  }

  const changeAttendance = async (member: StaffMember, value: AttendanceStatus) => {
    setBusyIds((ids) => new Set(ids).add(member.id))
    setActionError(null)
    try {
      await registerAttendance(eventId, member.id, value, member.version)
    } catch (reason) {
      setActionError(toApiError(reason))
    } finally {
      setBusyIds((ids) => {
        const next = new Set(ids)
        next.delete(member.id)
        return next
      })
      afterChange()
    }
  }

  // Colunas recriadas a cada render: dependem de busyIds e dos callbacks atuais.
  const columns: ColumnDef<StaffMember>[] = [
    { id: 'room', header: 'Sala', size: 90, cell: ({ row }) => row.original.room ?? <span className="text-muted">—</span> },
    { id: 'fullName', header: 'Nome', size: 260, cell: ({ row }) => <span className="font-medium">{row.original.fullName}</span> },
    {
      id: 'cpf',
      header: 'CPF',
      size: 140,
      meta: { headerClassName: 'hidden md:table-cell', cellClassName: 'hidden md:table-cell tabular-nums' },
      cell: ({ row }) => formatCpf(row.original.cpf),
    },
    { id: 'role', header: 'Função', size: 180, cell: ({ row }) => row.original.roleName },
    {
      id: 'attendance',
      header: 'Presença',
      size: 200,
      cell: ({ row }) => (
        <AttendanceControl
          name={row.original.fullName}
          value={row.original.attendance}
          busy={busyIds.has(row.original.id)}
          onChange={(value) => void changeAttendance(row.original, value)}
        />
      ),
    },
    {
      id: 'notes',
      header: 'Observação',
      size: 220,
      meta: { headerClassName: 'hidden lg:table-cell', cellClassName: 'hidden lg:table-cell text-muted' },
      cell: ({ row }) => row.original.notes,
    },
    {
      id: 'actions',
      header: () => <span className="sr-only">Ações</span>,
      size: 56,
      cell: ({ row }) => (
        <RowActions
          label={row.original.fullName}
          deleteLabel="Remover do evento"
          onEdit={() => {
            setEditing(row.original)
            setFormOpen(true)
          }}
          onDelete={() => setRemoving(row.original)}
        />
      ),
    },
  ]

  const hasFilters = search !== '' || roleId !== null || room.kind !== 'all' || attendance !== null
  const clearFilters = () => {
    setSearch('')
    setRoleId(null)
    setRoom({ kind: 'all' })
    setAttendance(null)
  }
  const roomValue = room.kind === 'all' ? ALL : room.kind === 'none' ? NO_ROOM : room.room

  return (
    <div className="flex flex-col gap-3">
      <div className="flex flex-wrap items-end gap-2">
        <div className="relative w-full sm:w-64">
          <Search aria-hidden="true" className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted" />
          <Input aria-label="Buscar por nome ou CPF" placeholder="Buscar por nome ou CPF" className="pl-9" value={search} onChange={(e) => setSearch(e.target.value)} />
        </div>
        <FilterSelect label="Função" value={roleId ?? ALL} onChange={(value) => setRoleId(value === ALL ? null : value)} options={[[ALL, 'Função: todas'], ...roles.map((r): [string, string] => [r.id, r.name])]} />
        <FilterSelect
          label="Sala"
          value={roomValue}
          onChange={(value) => setRoom(value === ALL ? { kind: 'all' } : value === NO_ROOM ? { kind: 'none' } : { kind: 'room', room: value })}
          options={[[ALL, 'Sala: todas'], [NO_ROOM, 'Sem sala'], ...rooms.map((r): [string, string] => [r.room, `Sala ${r.room} (${r.staffCount})`])]}
        />
        <FilterSelect
          label="Presença"
          value={attendance ?? ALL}
          onChange={(value) => setAttendance(value === ALL ? null : (value as AttendanceStatus))}
          options={[[ALL, 'Presença: todas'], ...attendanceStatuses.map((a): [string, string] => [a, attendanceLabels[a]])]}
        />
        {hasFilters && (
          <Button type="button" variant="ghost" onClick={clearFilters}>
            Limpar filtros
          </Button>
        )}
        <Button
          type="button"
          variant="primary"
          className="ml-auto"
          onClick={() => {
            setEditing(undefined)
            setFormOpen(true)
          }}
        >
          <Plus /> Adicionar colaborador
        </Button>
      </div>

      {actionError && <ErrorAlert error={actionError} />}

      <PagedDataGrid
        label="Colaboradores do evento"
        noun="colaboradores"
        columns={columns}
        data={staff.data}
        loading={staff.status === 'loading'}
        error={staff.error}
        page={staff.page}
        pageSize={staff.pageSize}
        onPageChange={staff.setPage}
        onPageSizeChange={staff.setPageSize}
        onReload={staff.reload}
        emptyMessage={hasFilters ? 'Nenhum colaborador corresponde aos filtros.' : 'Nenhum colaborador neste evento. Use "Adicionar colaborador".'}
      />

      <StaffFormDialog eventId={eventId} roles={roles} rooms={rooms} open={formOpen} onOpenChange={setFormOpen} member={editing} onSaved={afterChange} />
      <ConfirmDialog
        open={removing !== undefined}
        onOpenChange={(open) => !open && setRemoving(undefined)}
        title="Remover colaborador do evento"
        description={removing ? `${removing.fullName} será removido(a) deste evento.` : ''}
        confirmLabel="Remover"
        onConfirm={async () => {
          if (!removing) return
          await removeStaffMember(eventId, removing.id)
          afterChange()
        }}
      />
    </div>
  )
}

interface FilterSelectProps {
  label: string
  value: string
  onChange: (value: string) => void
  options: [string, string][]
}

function FilterSelect({ label, value, onChange, options }: FilterSelectProps) {
  return (
    <Select value={value} onValueChange={onChange}>
      <SelectTrigger aria-label={`Filtrar por ${label.toLowerCase()}`} className="w-full sm:w-44">
        <SelectValue />
      </SelectTrigger>
      <SelectContent>
        {options.map(([optionValue, optionLabel]) => (
          <SelectItem key={optionValue} value={optionValue}>
            {optionLabel}
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  )
}
