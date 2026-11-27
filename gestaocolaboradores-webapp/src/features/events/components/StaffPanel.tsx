import { useEffect, useRef, useState } from 'react'
import type { ColumnDef, RowData, TableMeta } from '@tanstack/react-table'
import { Download, Link2, Plus, Star, StickyNote, Trash2, TriangleAlert } from 'lucide-react'
import { useSearchParams } from 'react-router-dom'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FilterCard } from '../../../components/ListPage'
import { DataGridColumnHeader } from '../../../components/data-grid/data-grid-column-header'
import { PagedDataGrid } from '../../../components/PagedDataGrid'
import { Button } from '../../../components/ui/button'
import { Label } from '../../../components/ui/label'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { usePagedRemote } from '../../../hooks/useRemote'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import type { Page } from '../../../types/pagination'
import { cpfDigits, formatCpf, maskCpfInput } from '../format'
import { exportStaff, listStaff, registerAllocation, registerAttendance, removeStaffMember, updateStaffMember } from '../services/eventsService'
import { staffToneClass } from '../staffTone'
import { attendanceLabels, attendanceStatuses, type AttendanceStatus, type RoleOption, type StaffFilters, type EventPositions, type EventRoom, type StaffMember, type StaffRoom } from '../types'
import { AllocationControl } from './AllocationControl'
import { AttendanceControl } from './AttendanceControl'
import { EditableCell } from '../../../components/EditableCell'
import { AddStaffDialog } from './AddStaffDialog'
import { EventRoomsPanel } from './EventRoomsPanel'
import { InterestRoles } from './InterestRoles'
import { RoleSelect } from './RoleSelect'
import { StaffByRole } from './StaffByRole'
import { StaffLegend } from './StaffLegend'
import { ViewToolbar, type StaffView } from './ViewToolbar'

const ALL = '__all'
const NO_ROOM = '__none'
const UNREGISTERED_ROOM = '__unregistered'
const NO_ROLE = '__none'
const STAFF_GRID_STORAGE_KEY = 'gestao-colaboradores:staff-grid-columns'
const DEFAULT_PAGE_SIZE = 50

type View = StaffView

interface StaffPanelProps {
  eventId: string
  roles: RoleOption[]
  rooms: StaffRoom[]
  /** Salas cadastradas; indefinido enquanto carrega. */
  eventRooms: EventRoom[] | undefined
  positions: EventPositions | undefined
  /** Chamado após qualquer alteração confirmada, para atualizar totais e salas do evento. */
  onChanged: () => void
  /** Muda quando a tela pede "Atualizar": as listagens consultam de novo. */
  refreshToken: number
  /** Abre o link de inscrição do evento. */
  onRegistrationLink: () => void
}

/** Filtros da lista escolhidos no card; só valem depois de "Pesquisar". */
type FilterChoice = Pick<StaffFilters, 'role' | 'room' | 'attendance' | 'allocated'>

const NO_FILTERS: FilterChoice = { role: { kind: 'all' }, room: { kind: 'all' }, attendance: null, allocated: null }

/**
 * Gestão dos colaboradores do evento: filtros compartilhados entre a lista (DataGrid) e a visualização por função.
 * Na lista, edição direta nas células (nome, CPF, sala, observação, função, presença, alocação), salva campo a campo
 * pelo PUT do colaborador com a versão observada. No quadro, o cartão abre o formulário.
 */
export function StaffPanel({ eventId, roles, rooms, eventRooms, positions, onChanged, refreshToken, onRegistrationLink }: StaffPanelProps) {
  const [searchParams, setSearchParams] = useSearchParams()
  const viewParam = searchParams.get('view')
  const view: View = viewParam === 'board' || viewParam === 'rooms' ? viewParam : 'list'
  const roomNumbers = (eventRooms ?? []).map((item) => item.number)
  const changeView = (next: View) =>
    setSearchParams((params) => {
      if (next === 'list') params.delete('view')
      else params.set('view', next)
      return params
    })

  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  // Rascunho no card de filtros; a lista usa os aplicados por "Pesquisar". A busca por nome ou CPF vale na hora.
  const [draft, setDraft] = useState<FilterChoice>(NO_FILTERS)
  const [applied, setApplied] = useState<FilterChoice>(NO_FILTERS)
  const filters: StaffFilters = { search: debouncedSearch, ...applied }

  const staff = usePagedRemote(
    `${eventId}|${JSON.stringify(filters)}`,
    (pagination, signal) => listStaff(eventId, filters, pagination, signal),
    DEFAULT_PAGE_SIZE,
    refreshToken,
  )
  const [boardRefresh, setBoardRefresh] = useState(0)

  // ---- Edição otimista -------------------------------------------------------------------------------------------
  // A grade mostra o valor novo na hora (optimistic) e depois a resposta da API (confirmed). Ambos valem sobre a página
  // carregada e são descartados quando uma nova consulta da página chega. Requisições da mesma linha entram numa fila e
  // cada uma usa a versão devolvida pela anterior, permitindo editar vários campos seguidos sem conflito.
  type RowMaps = { base: Page<StaffMember> | undefined; confirmed: ReadonlyMap<string, StaffMember>; optimistic: ReadonlyMap<string, StaffMember> }
  const [rowMaps, setRowMaps] = useState<RowMaps>({ base: undefined, confirmed: new Map(), optimistic: new Map() })
  const dataRef = useRef(staff.data)
  useEffect(() => {
    dataRef.current = staff.data
  })
  const queueRef = useRef(new Map<string, Promise<unknown>>())
  const latestRef = useRef(new Map<string, StaffMember>())
  const pendingRef = useRef(new Map<string, number>())

  const activeMaps = rowMaps.base === staff.data ? rowMaps : undefined
  const displayed = (item: StaffMember) => activeMaps?.optimistic.get(item.id) ?? activeMaps?.confirmed.get(item.id) ?? item
  const pageData: Page<StaffMember> | undefined =
    staff.data && activeMaps && (activeMaps.confirmed.size > 0 || activeMaps.optimistic.size > 0)
      ? { ...staff.data, items: staff.data.items.map(displayed) }
      : staff.data
  const pendingIds: ReadonlySet<string> = new Set(activeMaps?.optimistic.keys() ?? [])

  const setRow = (kind: 'confirmed' | 'optimistic', id: string, row: StaffMember | null) =>
    setRowMaps((previous) => {
      const sameBase = previous.base === dataRef.current
      const next = {
        base: dataRef.current,
        confirmed: new Map(sameBase ? previous.confirmed : []),
        optimistic: new Map(sameBase ? previous.optimistic : []),
      }
      if (row) next[kind].set(id, row)
      else next[kind].delete(id)
      return next
    })

  /**
   * Aplica `patch` na tela imediatamente e envia `send` na fila da linha (com a última versão confirmada).
   * Em erro, desfaz o valor otimista; em conflito (409), recarrega a página para obter a versão atual.
   */
  const mutate = async (member: StaffMember, patch: Partial<StaffMember>, send: (base: StaffMember) => Promise<StaffMember>): Promise<ApiError | null> => {
    const id = member.id
    setRow('optimistic', id, { ...displayed(member), ...patch })
    pendingRef.current.set(id, (pendingRef.current.get(id) ?? 0) + 1)
    const run = (queueRef.current.get(id) ?? Promise.resolve())
      .catch(() => undefined)
      .then(() => send(latestRef.current.get(id) ?? member))
    queueRef.current.set(id, run)
    try {
      const saved = await run
      latestRef.current.set(id, saved)
      setRow('confirmed', id, saved)
      return null
    } catch (reason) {
      const error = toApiError(reason)
      if (error.status === 409) {
        latestRef.current.delete(id)
        staff.reload()
      }
      return error
    } finally {
      const remaining = (pendingRef.current.get(id) ?? 1) - 1
      pendingRef.current.set(id, remaining)
      if (remaining === 0) {
        setRow('optimistic', id, null)
        queueRef.current.delete(id)
      }
      onChanged()
    }
  }

  const [removing, setRemoving] = useState<StaffMember | undefined>()
  const [actionError, setActionError] = useState<ApiError | null>(null)
  const [addOpen, setAddOpen] = useState(false)
  const [exporting, setExporting] = useState(false)

  const download = async () => {
    setExporting(true)
    setActionError(null)
    try {
      const { blob, fileName } = await exportStaff(eventId)
      const url = URL.createObjectURL(blob)
      const link = document.createElement('a')
      link.href = url
      link.download = fileName
      link.click()
      URL.revokeObjectURL(url)
    } catch (reason) {
      setActionError(toApiError(reason))
    } finally {
      setExporting(false)
    }
  }

  /** Recarga completa (inclusão, remoção, importação, edição pelo formulário). */
  const afterChange = () => {
    latestRef.current.clear()
    staff.reload()
    setBoardRefresh((value) => value + 1)
    onChanged()
  }

  const reportError = (error: ApiError | null) => {
    if (error) setActionError(error)
  }

  const changeAttendance = (member: StaffMember, value: AttendanceStatus) => {
    setActionError(null)
    return mutate(member, { attendance: value }, (base) => registerAttendance(eventId, member.id, value, base.version)).then(reportError)
  }
  const changeAllocation = (member: StaffMember, value: boolean) => {
    setActionError(null)
    return mutate(member, { allocated: value }, (base) => registerAllocation(eventId, member.id, value, base.version)).then(reportError)
  }

  type EditableFields = Partial<Pick<StaffMember, 'fullName' | 'cpf' | 'roleId' | 'room' | 'notes'>>
  /** Envia a linha completa (última versão confirmada + campo alterado). */
  const sendFields = (member: StaffMember, fields: EditableFields) => (base: StaffMember) =>
    updateStaffMember(
      eventId,
      member.id,
      { fullName: base.fullName, cpf: base.cpf, roleId: base.roleId, room: base.room, notes: base.notes, ...fields },
      base.version,
    )
  const withRoleName = (fields: EditableFields): Partial<StaffMember> =>
    fields.roleId === undefined ? fields : { ...fields, roleName: roles.find((r) => r.id === fields.roleId)?.name ?? null }

  /** Salva um campo editado na grade; retorna a mensagem para a célula (validação ou conflito) ou null. */
  const saveField = async (member: StaffMember, fields: EditableFields): Promise<string | null> => {
    setActionError(null)
    const error = await mutate(member, withRoleName(fields), sendFields(member, fields))
    return error?.message ?? null
  }

  // Dados que mudam a cada render chegam às células pelo meta da tabela; as colunas ficam estáveis
  // (o TanStack trata cada `cell` como componente: recriá-las remontaria as células e perderia a edição em andamento).
  const tableMeta: TableMeta<StaffMember> = {
    staff: { pendingIds, roles, saveField, changeAttendance, changeAllocation, remove: setRemoving },
  }

  const sameChoice = (a: FilterChoice, b: FilterChoice) => JSON.stringify(a) === JSON.stringify(b)
  const hasFilters = search !== '' || !sameChoice(applied, NO_FILTERS)
  const draftPending = !sameChoice(draft, applied)
  const update = (patch: Partial<FilterChoice>) => setDraft((current) => ({ ...current, ...patch }))

  /** Volta a lista a todos os colaboradores (filtros e busca). */
  const clearFilters = () => {
    setSearch('')
    setDraft(NO_FILTERS)
    setApplied(NO_FILTERS)
  }
  const { role, room, attendance, allocated } = draft
  const roomValue = room.kind === 'all' ? ALL : room.kind === 'none' ? NO_ROOM : room.kind === 'unregistered' ? UNREGISTERED_ROOM : room.room
  const roleValue = role.kind === 'all' ? ALL : role.kind === 'none' ? NO_ROLE : role.id

  const filterCard = (
    <FilterCard
      tour="staff-filters"
      label="Filtros dos colaboradores"
      fields={4}
      onSearch={() => setApplied(draft)}
      onClear={clearFilters}
      canClear={hasFilters || draftPending}
    >
      <ToolbarSelect
        id="staff-filter-role"
        label="Função"
        value={roleValue}
        onChange={(value) => update({ role: value === ALL ? { kind: 'all' } : value === NO_ROLE ? { kind: 'none' } : { kind: 'role', id: value } })}
        options={[[ALL, 'Todas'], [NO_ROLE, 'Sem função'], ...roles.map((r): [string, string] => [r.id, r.name])]}
      />
      <ToolbarSelect
        id="staff-filter-room"
        label="Sala"
        value={roomValue}
        onChange={(value) => update({ room: value === ALL ? { kind: 'all' } : value === NO_ROOM ? { kind: 'none' } : value === UNREGISTERED_ROOM ? { kind: 'unregistered' } : { kind: 'room', room: value } })}
        options={[[ALL, 'Todas'], [NO_ROOM, 'Sem sala'], [UNREGISTERED_ROOM, 'Salas não cadastradas'], ...rooms.map((r): [string, string] => [r.room, `${r.room} (${r.staffCount})`])]}
      />
      <ToolbarSelect
        id="staff-filter-attendance"
        label="Presença"
        value={attendance ?? ALL}
        onChange={(value) => update({ attendance: value === ALL ? null : (value as AttendanceStatus) })}
        options={[[ALL, 'Todas'], ...attendanceStatuses.map((a): [string, string] => [a, attendanceLabels[a]])]}
      />
      <ToolbarSelect
        id="staff-filter-allocation"
        label="Alocação"
        value={allocated === null ? ALL : allocated ? 'yes' : 'no'}
        onChange={(value) => update({ allocated: value === ALL ? null : value === 'yes' })}
        options={[[ALL, 'Todas'], ['yes', 'Alocados'], ['no', 'Não alocados']]}
      />
    </FilterCard>
  )

  return (
    <div className="flex flex-col gap-3">
      {view !== 'rooms' && <ViewToolbar view={view} onChange={changeView} />}
      {view === 'list' && filterCard}

      {actionError && <ErrorAlert error={actionError} />}

      {view === 'rooms' ? (
        <EventRoomsPanel
          eventId={eventId}
          roles={roles}
          rooms={eventRooms}
          positions={positions}
          typedRooms={rooms}
          onChanged={afterChange}
          refreshToken={refreshToken}
          renderToolbar={() => <ViewToolbar view={view} onChange={changeView} />}
        />
      ) : view === 'list' ? (
        <PagedDataGrid
          label="Colaboradores do evento"
          noun="colaboradores"
          columns={staffColumns}
          meta={tableMeta}
          storageKey={STAFF_GRID_STORAGE_KEY}
          data={pageData}
          loading={staff.status === 'loading'}
          error={staff.error}
          page={staff.page}
          pageSize={staff.pageSize}
          onPageChange={staff.setPage}
          onPageSizeChange={staff.setPageSize}
          onReload={staff.reload}
          hideReload
          actions={
            <>
              <Button data-tour="staff-add" type="button" variant="primary" size="md" onClick={() => setAddOpen(true)}>
                <Plus /> Adicionar colaborador
              </Button>
              <Button data-tour="registration-link" type="button" variant="primary" size="md" onClick={onRegistrationLink}>
                <Link2 /> Link de inscrição
              </Button>
              <Button type="button" variant="outline" size="md" disabled={exporting} onClick={() => void download()}>
                <Download /> {exporting ? 'Exportando…' : 'Exportar .xlsx'}
              </Button>
            </>
          }
          rowClassName={staffToneClass}
          search={{ value: search, onChange: setSearch, placeholder: 'Buscar por nome ou CPF' }}
          legend={<StaffLegend />}
          emptyMessage={hasFilters ? 'Nenhum colaborador corresponde aos filtros.' : 'Nenhum colaborador neste evento. Use "Adicionar colaborador".'}
        />
      ) : (
        // Só consulta: todas as pessoas do evento, sem filtros nem busca.
        <StaffByRole eventId={eventId} filters={{ search: '', role: { kind: 'all' }, room: { kind: 'all' }, attendance: null, allocated: null }} refreshKey={boardRefresh + refreshToken} />
      )}

      <AddStaffDialog eventId={eventId} roles={roles} roomNumbers={roomNumbers} open={addOpen} onOpenChange={setAddOpen} onSaved={afterChange} />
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

function ToolbarField({ id, label, children }: { id: string; label: string; children: React.ReactNode }) {
  return (
    <div className="flex min-w-0 flex-col gap-1">
      <Label htmlFor={id} className="text-xs font-medium text-muted-foreground">
        {label}
      </Label>
      {children}
    </div>
  )
}

interface ToolbarSelectProps {
  id: string
  label: string
  value: string
  onChange: (value: string) => void
  options: [string, string][]
}

function ToolbarSelect({ id, label, value, onChange, options }: ToolbarSelectProps) {
  return (
    <ToolbarField id={id} label={label}>
      <Select value={value} onValueChange={onChange}>
        <SelectTrigger id={id} className="h-9 w-full">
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
    </ToolbarField>
  )
}

/** Contexto da grade de colaboradores, lido pelas células via `table.options.meta.staff`. */
interface StaffTableContext {
  /** Linhas com alteração aguardando confirmação (indicador visual; não bloqueia a edição). */
  pendingIds: ReadonlySet<string>
  roles: RoleOption[]
  saveField: (member: StaffMember, patch: Partial<Pick<StaffMember, 'fullName' | 'cpf' | 'roleId' | 'room' | 'notes'>>) => Promise<string | null>
  changeAttendance: (member: StaffMember, value: AttendanceStatus) => Promise<void>
  changeAllocation: (member: StaffMember, value: boolean) => Promise<void>
  remove: (member: StaffMember) => void
}

declare module '@tanstack/react-table' {
  interface TableMeta<TData extends RowData> {
    staff?: StaffTableContext
  }
}

function contextOf(meta: TableMeta<StaffMember> | undefined): StaffTableContext {
  if (!meta?.staff) throw new Error('Grade de colaboradores sem contexto (meta.staff).')
  return meta.staff
}

/** Colunas estáveis da grade de colaboradores (definidas uma vez; estado das células preservado entre renders). */
const staffColumns: ColumnDef<StaffMember>[] = [
  {
    id: 'room',
    header: ({ column }) => <DataGridColumnHeader title="Sala" column={column} />,
    meta: { headerTitle: 'Sala' },
    size: 130,
    cell: ({ row, table }) => {
      const ctx = contextOf(table.options.meta)
      return (
        <EditableCell
          label={`Sala de ${row.original.fullName}`}
          value={row.original.room ?? ''}
          maxLength={50}
          disabled={false}
          display={
            row.original.roomUnregistered ? (
              <span className="text-warning" title="Esta sala não está cadastrada no evento. Corrija o número ou cadastre a sala.">
                <span className="flex items-center justify-center gap-1 font-medium">
                  <TriangleAlert aria-hidden="true" className="size-3.5 shrink-0" />
                  {row.original.room}
                </span>
                <span className="block text-xs">Não cadastrada</span>
              </span>
            ) : undefined
          }
          onSave={(value) => ctx.saveField(row.original, { room: value || null })}
        />
      )
    },
  },
  {
    id: 'fullName',
    header: ({ column }) => <DataGridColumnHeader title="Nome" column={column} />,
    meta: { headerTitle: 'Nome' },
    size: 260,
    cell: ({ row, table }) => {
      const ctx = contextOf(table.options.meta)
      return (
        <EditableCell
          label={`Nome de ${row.original.fullName}`}
          value={row.original.fullName}
          maxLength={150}
          lines={2}
          disabled={false}
          validate={(value) => (value === '' ? 'Informe o nome completo.' : null)}
          onSave={(value) => ctx.saveField(row.original, { fullName: value })}
          display={
            <span className="font-medium">
              {row.original.isFavorite && <Star aria-label="Favorito: " className="mr-1.5 inline-block size-3.5 align-[-0.15em] fill-warning text-warning" />}
              {row.original.fullName}
              {row.original.notes && <StickyNote aria-label="Possui observação" className="size-3.5 shrink-0 text-warning lg:hidden" />}
            </span>
          }
        />
      )
    },
  },
  {
    id: 'cpf',
    header: ({ column }) => <DataGridColumnHeader title="CPF" column={column} />,
    size: 140,
    meta: { headerTitle: 'CPF', headerClassName: 'hidden md:table-cell', cellClassName: 'hidden md:table-cell tabular-nums' },
    cell: ({ row, table }) => {
      const ctx = contextOf(table.options.meta)
      return (
        <EditableCell
          label={`CPF de ${row.original.fullName}`}
          value={formatCpf(row.original.cpf)}
          inputMode="numeric"
          mask={maskCpfInput}
          disabled={false}
          validate={(value) => (cpfDigits(value).length !== 11 ? 'Informe os 11 dígitos do CPF.' : null)}
          onSave={(value) => ctx.saveField(row.original, { cpf: cpfDigits(value) })}
        />
      )
    },
  },
  {
    id: 'role',
    header: ({ column }) => <DataGridColumnHeader title="Função" column={column} />,
    meta: { headerTitle: 'Função' },
    size: 200,
    cell: ({ row, table }) => {
      const ctx = contextOf(table.options.meta)
      return (
        <RoleSelect
          member={row.original}
          roles={ctx.roles}
          disabled={false}
          onChange={(roleId) => void ctx.saveField(row.original, { roleId })}
        />
      )
    },
  },
  {
    id: 'preferredRoles',
    header: ({ column }) => <DataGridColumnHeader title="Função de interesse" column={column} />,
    meta: { headerTitle: 'Função de interesse', headerClassName: 'hidden md:table-cell', cellClassName: 'hidden md:table-cell' },
    size: 190,
    cell: ({ row, table }) => {
      const ctx = contextOf(table.options.meta)
      return <InterestRoles member={row.original} onApply={(roleId) => void ctx.saveField(row.original, { roleId })} />
    },
  },
  {
    id: 'attendance',
    header: ({ column }) => <DataGridColumnHeader title="Presença" column={column} />,
    meta: { headerTitle: 'Presença' },
    size: 164,
    cell: ({ row, table }) => {
      const ctx = contextOf(table.options.meta)
      return (
        <AttendanceControl
          name={row.original.fullName}
          value={row.original.attendance}
          busy={false}
          onChange={(value) => void ctx.changeAttendance(row.original, value)}
        />
      )
    },
  },
  {
    id: 'allocated',
    header: ({ column }) => <DataGridColumnHeader title="Alocado" column={column} />,
    size: 118,
    meta: { headerTitle: 'Alocado', headerClassName: 'text-center', cellClassName: 'text-center' },
    cell: ({ row, table }) => {
      const ctx = contextOf(table.options.meta)
      return (
        <AllocationControl
          name={row.original.fullName}
          allocated={row.original.allocated}
          busy={false}
          onChange={(value) => void ctx.changeAllocation(row.original, value)}
        />
      )
    },
  },
  {
    id: 'notes',
    header: ({ column }) => <DataGridColumnHeader title="Observação" column={column} />,
    size: 260,
    meta: { headerTitle: 'Observação', headerClassName: 'hidden lg:table-cell', cellClassName: 'hidden lg:table-cell text-muted-foreground' },
    cell: ({ row, table }) => {
      const ctx = contextOf(table.options.meta)
      return (
        <EditableCell
          label={`Observação de ${row.original.fullName}`}
          value={row.original.notes ?? ''}
          maxLength={500}
          lines={2}
          multiline
          disabled={false}
          onSave={(value) => ctx.saveField(row.original, { notes: value || null })}
        />
      )
    },
  },
  {
    id: 'actions',
    header: () => <span className="sr-only">Remover</span>,
    enableHiding: false,
    enablePinning: false,
    size: 52,
    enableResizing: false,
    meta: { cellClassName: 'text-center' },
    cell: ({ row, table }) => {
      const ctx = contextOf(table.options.meta)
      return (
        <Button
          type="button"
          variant="ghost"
          mode="icon"
          size="icon"
          className="size-9 text-muted-foreground hover:bg-danger/10 hover:text-danger"
          aria-label={`Remover ${row.original.fullName} do evento`}
          onClick={(event) => {
            event.stopPropagation()
            ctx.remove(row.original)
          }}
          onKeyDown={(event) => event.stopPropagation()}
        >
          <Trash2 />
        </Button>
      )
    },
  },
]
