import { useEffect, useRef, useState } from 'react'
import type { ColumnDef, RowData, TableMeta } from '@tanstack/react-table'
import { DatabaseZap, Download, FileUp, LayoutList, Plus, RefreshCw, RotateCcw, Rows3, Search, StickyNote, Trash2 } from 'lucide-react'
import { useSearchParams } from 'react-router-dom'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { DataGridColumnHeader } from '../../../components/data-grid/data-grid-column-header'
import { clearGridLayout } from '../../../components/data-grid/grid-layout'
import { PagedDataGrid } from '../../../components/PagedDataGrid'
import { Button } from '../../../components/ui/button'
import { Input } from '../../../components/ui/input'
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
import { attendanceLabels, attendanceStatuses, type AttendanceStatus, type RoleFilter, type RoleOption, type RoomFilter, type StaffFilters, type StaffMember, type StaffRoom } from '../types'
import { AllocationControl } from './AllocationControl'
import { AttendanceControl } from './AttendanceControl'
import { EditableCell } from '../../../components/EditableCell'
import { LinkCollaboratorsDialog } from '../../collaborators/components/LinkCollaboratorsDialog'
import { ImportStaffDialog } from './ImportStaffDialog'
import { RoleSelect } from './RoleSelect'
import { StaffByRole } from './StaffByRole'
import { StaffLegend } from './StaffLegend'
import { StaffFormDialog } from './StaffFormDialog'

const ALL = '__all'
const NO_ROOM = '__none'
const NO_ROLE = '__none'
const STAFF_GRID_STORAGE_KEY = 'gestao-colaboradores:staff-grid-columns'
const DEFAULT_PAGE_SIZE = 50

type View = 'list' | 'board'

interface StaffPanelProps {
  eventId: string
  roles: RoleOption[]
  rooms: StaffRoom[]
  /** Chamado após qualquer alteração confirmada, para atualizar totais e salas do evento. */
  onChanged: () => void
}

/**
 * Gestão dos colaboradores do evento: filtros compartilhados entre a lista (DataGrid) e a visualização por função.
 * Na lista, edição direta nas células (nome, CPF, sala, observação, função, presença, alocação), salva campo a campo
 * pelo PUT do colaborador com a versão observada. No quadro, o cartão abre o formulário.
 */
export function StaffPanel({ eventId, roles, rooms, onChanged }: StaffPanelProps) {
  const [searchParams, setSearchParams] = useSearchParams()
  const view: View = searchParams.get('view') === 'board' ? 'board' : 'list'
  const changeView = (next: View) =>
    setSearchParams((params) => {
      if (next === 'board') params.set('view', 'board')
      else params.delete('view')
      return params
    })

  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const [role, setRole] = useState<RoleFilter>({ kind: 'all' })
  const [room, setRoom] = useState<RoomFilter>({ kind: 'all' })
  const [attendance, setAttendance] = useState<AttendanceStatus | null>(null)
  const [allocated, setAllocated] = useState<boolean | null>(null)
  const filters: StaffFilters = { search: debouncedSearch, role, room, attendance, allocated }

  const staff = usePagedRemote(`${eventId}|${JSON.stringify(filters)}`, (pagination, signal) => listStaff(eventId, filters, pagination, signal), DEFAULT_PAGE_SIZE)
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

  const [formOpen, setFormOpen] = useState(false)
  const [editing, setEditing] = useState<StaffMember | undefined>()
  const [removing, setRemoving] = useState<StaffMember | undefined>()
  const [actionError, setActionError] = useState<ApiError | null>(null)
  const [importOpen, setImportOpen] = useState(false)
  const [linkOpen, setLinkOpen] = useState(false)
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
  const refreshBoard = () => setBoardRefresh((value) => value + 1)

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

  /** Quadro por função: troca de função ao soltar o cartão; recarrega o quadro ao confirmar. */
  const moveToRole = (member: StaffMember, targetRoleId: string | null) => {
    setActionError(null)
    void mutate(member, withRoleName({ roleId: targetRoleId }), sendFields(member, { roleId: targetRoleId })).then((error) => {
      reportError(error)
      refreshBoard()
    })
  }

  const openEdit = (member?: StaffMember) => {
    setEditing(member)
    setFormOpen(true)
  }

  // Dados que mudam a cada render chegam às células pelo meta da tabela; as colunas ficam estáveis
  // (o TanStack trata cada `cell` como componente: recriá-las remontaria as células e perderia a edição em andamento).
  const tableMeta: TableMeta<StaffMember> = {
    staff: { pendingIds, roles, saveField, changeAttendance, changeAllocation, remove: setRemoving },
  }

  const hasFilters = search !== '' || role.kind !== 'all' || room.kind !== 'all' || attendance !== null || allocated !== null
  const [layoutVersion, setLayoutVersion] = useState(0)

  /** Limpa os filtros e volta a listagem ao padrão: larguras das colunas, itens por página e primeira página. */
  const resetListing = () => {
    setSearch('')
    setRole({ kind: 'all' })
    setRoom({ kind: 'all' })
    setAttendance(null)
    setAllocated(null)
    clearGridLayout(STAFF_GRID_STORAGE_KEY)
    setLayoutVersion((value) => value + 1)
    staff.setPageSize(DEFAULT_PAGE_SIZE)
  }
  const roomValue = room.kind === 'all' ? ALL : room.kind === 'none' ? NO_ROOM : room.room
  const roleValue = role.kind === 'all' ? ALL : role.kind === 'none' ? NO_ROLE : role.id

  return (
    <div className="flex flex-col gap-3">
      <div className="flex flex-wrap items-end justify-between gap-3 border-b border-line">
        <div role="tablist" aria-label="Visualização dos colaboradores" className="-mb-px flex">
          <ViewTab active={view === 'list'} onClick={() => changeView('list')} icon={<Rows3 aria-hidden="true" className="size-4" />} label="Lista" />
          <ViewTab active={view === 'board'} onClick={() => changeView('board')} icon={<LayoutList aria-hidden="true" className="size-4" />} label="Por função" />
        </div>
        <div className="flex flex-wrap items-center gap-2 pb-2">
          <Button type="button" variant="outline" onClick={() => setLinkOpen(true)}>
            <DatabaseZap /> Vincular da base
          </Button>
          <Button type="button" variant="outline" onClick={() => setImportOpen(true)}>
            <FileUp /> Importar planilha
          </Button>
          <Button type="button" variant="outline" disabled={exporting} onClick={() => void download()}>
            <Download /> {exporting ? 'Exportando…' : 'Exportar .xlsx'}
          </Button>
          <Button type="button" variant="primary" onClick={() => openEdit()}>
            <Plus /> Adicionar colaborador
          </Button>
        </div>
      </div>

      <section aria-label="Filtros dos colaboradores" className="rounded-xl border border-line bg-surface px-4 py-3 shadow-xs">
        <div className="grid items-end gap-3 sm:grid-cols-2 lg:grid-cols-[repeat(4,minmax(160px,1fr))_auto]">
          <ToolbarSelect
            id="staff-filter-role"
            label="Função"
            value={roleValue}
            onChange={(value) => setRole(value === ALL ? { kind: 'all' } : value === NO_ROLE ? { kind: 'none' } : { kind: 'role', id: value })}
            options={[[ALL, 'Todas'], [NO_ROLE, 'Sem função'], ...roles.map((r): [string, string] => [r.id, r.name])]}
          />
          <ToolbarSelect
            id="staff-filter-room"
            label="Sala"
            value={roomValue}
            onChange={(value) => setRoom(value === ALL ? { kind: 'all' } : value === NO_ROOM ? { kind: 'none' } : { kind: 'room', room: value })}
            options={[[ALL, 'Todas'], [NO_ROOM, 'Sem sala'], ...rooms.map((r): [string, string] => [r.room, `${r.room} (${r.staffCount})`])]}
          />
          <ToolbarSelect
            id="staff-filter-attendance"
            label="Presença"
            value={attendance ?? ALL}
            onChange={(value) => setAttendance(value === ALL ? null : (value as AttendanceStatus))}
            options={[[ALL, 'Todas'], ...attendanceStatuses.map((a): [string, string] => [a, attendanceLabels[a]])]}
          />
          <ToolbarSelect
            id="staff-filter-allocation"
            label="Alocação"
            value={allocated === null ? ALL : allocated ? 'yes' : 'no'}
            onChange={(value) => setAllocated(value === ALL ? null : value === 'yes')}
            options={[[ALL, 'Todas'], ['yes', 'Alocados'], ['no', 'Não alocados']]}
          />
          <Button
            type="button"
            variant="light"
            size="md"
            onClick={resetListing}
            title="Limpa os filtros e volta a listagem ao padrão (larguras das colunas e itens por página)"
          >
            <RotateCcw /> Limpar
          </Button>
        </div>
      </section>

      {actionError && <ErrorAlert error={actionError} />}

      {view === 'list' ? (
        <PagedDataGrid
          label="Colaboradores do evento"
          noun="colaboradores"
          columns={staffColumns}
          meta={tableMeta}
          storageKey={STAFF_GRID_STORAGE_KEY}
          layoutVersion={layoutVersion}
          data={pageData}
          loading={staff.status === 'loading'}
          error={staff.error}
          page={staff.page}
          pageSize={staff.pageSize}
          onPageChange={staff.setPage}
          onPageSizeChange={staff.setPageSize}
          onReload={staff.reload}
          rowClassName={staffToneClass}
          search={{ value: search, onChange: setSearch, placeholder: 'Buscar por nome ou CPF' }}
          legend={<StaffLegend />}
          emptyMessage={hasFilters ? 'Nenhum colaborador corresponde aos filtros.' : 'Nenhum colaborador neste evento. Use "Adicionar colaborador".'}
        />
      ) : (
        <div className="flex flex-col gap-3">
          <div className="flex flex-wrap items-start justify-between gap-3 rounded-xl border border-line bg-surface px-4 py-3 shadow-xs">
            <Button type="button" variant="light" size="md" onClick={refreshBoard}>
              <RefreshCw /> Atualizar
            </Button>
            <div className="flex w-full flex-col items-end gap-2 sm:w-auto">
              <div className="relative w-full sm:w-72">
                <Search aria-hidden="true" className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
                <Input aria-label="Buscar por nome ou CPF" placeholder="Buscar por nome ou CPF" className="h-9 pl-9" value={search} onChange={(e) => setSearch(e.target.value)} />
              </div>
              <StaffLegend />
            </div>
          </div>
          <StaffByRole
            eventId={eventId}
            roles={roles}
            filters={filters}
            refreshKey={boardRefresh}
            onEdit={openEdit}
            onRemove={setRemoving}
            onAttendance={(member, value) => void changeAttendance(member, value).then(refreshBoard)}
            onAllocation={(member, value) => void changeAllocation(member, value).then(refreshBoard)}
            onChangeRole={moveToRole}
          />
        </div>
      )}

      <ImportStaffDialog eventId={eventId} open={importOpen} onOpenChange={setImportOpen} onImported={afterChange} />
      <LinkCollaboratorsDialog eventId={eventId} roles={roles} open={linkOpen} onOpenChange={setLinkOpen} onLinked={afterChange} />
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

function ViewTab({ active, onClick, icon, label }: { active: boolean; onClick: () => void; icon: React.ReactNode; label: string }) {
  return (
    <button
      type="button"
      role="tab"
      aria-selected={active}
      onClick={onClick}
      className={`inline-flex min-h-11 items-center gap-2 border-b-2 px-4 text-sm font-medium transition-colors ${
        active ? 'border-primary text-primary' : 'border-transparent text-muted-foreground hover:border-line hover:text-ink'
      }`}
    >
      {icon}
      {label}
    </button>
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
    size: 90,
    cell: ({ row, table }) => {
      const ctx = contextOf(table.options.meta)
      return (
        <EditableCell
          label={`Sala de ${row.original.fullName}`}
          value={row.original.room ?? ''}
          maxLength={50}
          disabled={false}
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
