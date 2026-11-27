import type { ColumnDef, RowData, TableMeta } from '@tanstack/react-table'
import { Accessibility, ListPlus, Pencil, Plus, Settings2, Trash2 } from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { DataGridColumnHeader } from '../../../components/data-grid/data-grid-column-header'
import { PagedDataGrid } from '../../../components/PagedDataGrid'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { usePagedRemote } from '../../../hooks/useRemote'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { Button } from '../../../components/ui/button'
import { Skeleton } from '../../../components/ui/skeleton'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { createRoomsFromStaff, deleteEventRoom, listAllStaff, listEventRoomsPage, updateStaffMember } from '../services/eventsService'
import type { EventPositions, EventRoom, RoleOption, RoomPosition, StaffRoom } from '../types'
import { AssignToRoomDialog } from './AssignToRoomDialog'
import { EventPositionsDialog } from './EventPositionsDialog'
import { RoomDetailsDialog } from './RoomDetailsDialog'
import { EventRoomFormDialog } from './EventRoomFormDialog'

interface EventRoomsPanelProps {
  eventId: string
  roles: RoleOption[]
  rooms: EventRoom[] | undefined
  /** Vagas do evento fora de salas; indefinido enquanto carrega. */
  positions: EventPositions | undefined
  /** Salas digitadas nas pessoas do evento. */
  typedRooms: StaffRoom[]
  onChanged: () => void
  /** Monta a barra das abas. */
  renderToolbar: () => ReactNode
  /** Muda quando a tela pede "Atualizar": a grade consulta de novo. */
  refreshToken: number
}

/**
 * Salas do evento na listagem padrão (DataGrid), com busca e paginação da API; a linha abre os detalhes (vagas e pessoas) e o
 * histórico. A pessoa pertence à sala pelo número; preencher uma vaga grava número e função na alocação dela.
 */
export function EventRoomsPanel({ eventId, roles, rooms, positions, typedRooms, onChanged, renderToolbar, refreshToken }: EventRoomsPanelProps) {
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const grid = usePagedRemote(`${eventId}|${debouncedSearch}`, (pagination, signal) => listEventRoomsPage(eventId, debouncedSearch, pagination, signal), 25, refreshToken)
  const [openRoomId, setOpenRoomId] = useState<string | undefined>()
  // Sempre a versão mais recente da sala aberta; some (fecha) se a sala for excluída.
  const openRoom = grid.data?.items.find((room) => room.id === openRoomId) ?? rooms?.find((room) => room.id === openRoomId)
  const [formOpen, setFormOpen] = useState(false)
  const [editing, setEditing] = useState<EventRoom | undefined>()
  const [deleting, setDeleting] = useState<EventRoom | undefined>()
  const [assigning, setAssigning] = useState<{ room: EventRoom | null; position: RoomPosition } | undefined>()
  const [positionsOpen, setPositionsOpen] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)

  /** Recarrega a listagem e o restante do evento (totais, sugestões de sala). */
  const changed = () => {
    grid.reload()
    onChanged()
  }

  if (!rooms) return <Skeleton className="h-64 w-full rounded-xl" />
  const unregistered = typedRooms.filter((room) => !room.registered)

  const run = async (action: () => Promise<unknown>) => {
    if (busy) return
    setBusy(true)
    setError(null)
    try {
      await action()
    } catch (reason) {
      setError(toApiError(reason))
    } finally {
      setBusy(false)
      changed()
    }
  }

  const openForm = (room?: EventRoom) => {
    setEditing(room)
    setFormOpen(true)
  }

  const removeFromRoom = (room: EventRoom, memberId: string) =>
    run(async () => {
      const filters = { search: '', role: { kind: 'all' }, room: { kind: 'room', room: room.number }, attendance: null, allocated: null } as const
      const member = (await listAllStaff(eventId, filters, new AbortController().signal)).find((item) => item.id === memberId)
      if (!member) return
      const { fullName, cpf, roleId, notes, version } = member
      await updateStaffMember(eventId, memberId, { fullName, cpf, roleId, notes, room: null }, version)
    })

  const tableMeta: TableMeta<EventRoom> = { rooms: { edit: openForm, remove: setDeleting } }
  const vacancies = rooms.reduce((total, room) => total + vacanciesOf(room), 0) + (positions ? vacanciesOf(positions) : 0)

  return (
    <div className="flex flex-col gap-3">
      {renderToolbar()}

      {error && <ErrorAlert error={error} />}

      {positions && (
        <section data-tour="rooms-positions" aria-labelledby="positions-title" className="overflow-hidden rounded-xl border border-line bg-surface shadow-xs">
          <header className="flex flex-wrap items-center justify-between gap-3 border-b border-line px-4 py-3">
            <div className="min-w-0">
              <h3 id="positions-title" className="text-sm font-semibold text-ink">
                Vagas sem sala
              </h3>
              <p className="text-xs text-muted-foreground">Funções que o evento precisa fora das salas, como Volante.</p>
            </div>
            <Button data-tour="rooms-configure-positions" type="button" variant="outline" size="md" onClick={() => setPositionsOpen(true)}>
              <Settings2 /> Configurar vagas
            </Button>
          </header>
          {positions.positions.length === 0 ? (
            <p className="px-4 py-4 text-sm text-muted-foreground">Nenhuma vaga sem sala configurada.</p>
          ) : (
            <ul aria-label="Vagas sem sala configuradas" className="grid gap-3 p-4 sm:grid-cols-2 lg:grid-cols-4">
              {positions.positions.map((position) => {
                const filled = Math.min(position.filled, position.quantity)
                const complete = position.filled >= position.quantity
                return (
                  <li key={position.roleId} className="rounded-lg border border-line px-3 py-2.5">
                    <div className="flex items-baseline justify-between gap-2">
                      <span className="truncate text-sm font-medium text-ink" title={position.roleName}>
                        {position.roleName}
                      </span>
                      <span className="shrink-0 text-xs tabular-nums text-muted-foreground">
                        {position.filled} de {position.quantity}
                      </span>
                    </div>
                    <div
                      className="mt-2 h-1.5 overflow-hidden rounded-full bg-muted"
                      role="img"
                      aria-label={`${position.filled} de ${position.quantity} vagas preenchidas`}
                    >
                      <div className={`h-full rounded-full ${complete ? 'bg-success' : 'bg-warning'}`} style={{ width: `${(filled / position.quantity) * 100}%` }} />
                    </div>
                  </li>
                )
              })}
            </ul>
          )}
        </section>
      )}

      <PagedDataGrid
        storageKey="gestao-colaboradores:rooms-grid-columns"
        label="Salas do evento"
        noun="salas"
        columns={roomColumns}
        meta={tableMeta}
        data={grid.data}
        loading={grid.status === 'loading'}
        error={grid.error}
        page={grid.page}
        pageSize={grid.pageSize}
        onPageChange={grid.setPage}
        onPageSizeChange={grid.setPageSize}
        onReload={grid.reload}
        hideReload
        actions={
          <>
            <Button data-tour="new-room" type="button" variant="primary" size="md" onClick={() => openForm()}>
              <Plus /> Nova sala
            </Button>
            {unregistered.length > 0 && (
              <Button data-tour="rooms-from-staff" type="button" variant="outline" size="md" disabled={busy} title={unregistered.map((room) => room.room).join(', ')} onClick={() => void run(() => createRoomsFromStaff(eventId))}>
                <ListPlus /> Cadastrar {unregistered.length} {unregistered.length === 1 ? 'sala digitada' : 'salas digitadas'}
              </Button>
            )}
          </>
        }
        onRowClick={(room) => setOpenRoomId(room.id)}
        search={{ value: search, onChange: setSearch, placeholder: 'Buscar pelo número da sala' }}
        legend={
          rooms.length > 0 && (
            <p role="status" className="text-xs text-muted-foreground">
              {vacancies === 0 ? 'Todas as vagas preenchidas' : `${vacancies} ${vacancies === 1 ? 'vaga aberta' : 'vagas abertas'} no evento`}
            </p>
          )
        }
        emptyMessage={search ? 'Nenhuma sala com este número.' : 'Nenhuma sala cadastrada. Use "Nova sala".'}
      />

      <RoomDetailsDialog
        eventId={eventId}
        room={openRoom}
        busy={busy}
        onClose={() => setOpenRoomId(undefined)}
        onFill={(room, position) => setAssigning({ room, position })}
        onRemovePerson={(room, memberId) => void removeFromRoom(room, memberId)}
      />
      <EventRoomFormDialog eventId={eventId} roles={roles} open={formOpen} onOpenChange={setFormOpen} room={editing} onSaved={changed} />
      {positions && (
        <EventPositionsDialog
          eventId={eventId}
          roles={roles}
          current={positions}
          open={positionsOpen}
          addRow={positions.positions.length === 0}
          onOpenChange={setPositionsOpen}
          onSaved={changed}
        />
      )}
      <AssignToRoomDialog eventId={eventId} target={assigning} onClose={() => setAssigning(undefined)} onAssigned={changed} />
      <ConfirmDialog
        open={deleting !== undefined}
        onOpenChange={(next) => !next && setDeleting(undefined)}
        title="Excluir sala"
        description={deleting ? `A sala ${deleting.number} e suas vagas serão excluídas. As pessoas continuam no evento, com a sala marcada como não cadastrada.` : ''}
        confirmLabel="Excluir sala"
        onConfirm={async () => {
          if (!deleting) return
          await deleteEventRoom(eventId, deleting.id)
          setOpenRoomId(undefined)
          changed()
        }}
      />
    </div>
  )
}

interface RoomsTableContext {
  edit: (room: EventRoom) => void
  remove: (room: EventRoom) => void
}

declare module '@tanstack/react-table' {
  interface TableMeta<TData extends RowData> {
    rooms?: RoomsTableContext
  }
}

function vacanciesOf(room: { positions: RoomPosition[] }) {
  return room.positions.reduce((total, position) => total + Math.max(0, position.quantity - position.filled), 0)
}

function Cell({ children }: { children: React.ReactNode }) {
  return <span className="text-muted-foreground">{children}</span>
}

const roomColumns: ColumnDef<EventRoom>[] = [
  {
    id: 'number',
    header: ({ column }) => <DataGridColumnHeader title="Sala" column={column} />,
    meta: { headerTitle: 'Sala' },
    size: 110,
    cell: ({ row }) => <span className="font-medium">{row.original.number}</span>,
  },
  {
    id: 'participants',
    header: ({ column }) => <DataGridColumnHeader title="Participantes" column={column} />,
    meta: { headerTitle: 'Participantes', cellClassName: 'tabular-nums' },
    size: 130,
    cell: ({ row }) => row.original.participants ?? <Cell>—</Cell>,
  },
  {
    id: 'block',
    header: ({ column }) => <DataGridColumnHeader title="Bloco" column={column} />,
    meta: { headerTitle: 'Bloco', headerClassName: 'hidden md:table-cell', cellClassName: 'hidden md:table-cell' },
    size: 120,
    cell: ({ row }) => row.original.block ?? <Cell>—</Cell>,
  },
  {
    id: 'floor',
    header: ({ column }) => <DataGridColumnHeader title="Andar" column={column} />,
    meta: { headerTitle: 'Andar', headerClassName: 'hidden md:table-cell', cellClassName: 'hidden md:table-cell' },
    size: 100,
    cell: ({ row }) => row.original.floor ?? <Cell>—</Cell>,
  },
  {
    id: 'serviceType',
    header: ({ column }) => <DataGridColumnHeader title="Atendimento" column={column} />,
    meta: { headerTitle: 'Atendimento', headerClassName: 'hidden lg:table-cell', cellClassName: 'hidden lg:table-cell' },
    size: 160,
    cell: ({ row }) =>
      row.original.serviceType === 'Specialized' ? (
        <span className="inline-flex items-center gap-1 font-medium text-primary">
          <Accessibility aria-hidden="true" className="size-3.5" /> Especializado
        </span>
      ) : (
        'Regular'
      ),
  },
  {
    id: 'positions',
    header: ({ column }) => <DataGridColumnHeader title="Vagas" column={column} />,
    meta: { headerTitle: 'Vagas', cellClassName: 'tabular-nums' },
    size: 100,
    cell: ({ row }) => {
      const total = row.original.positions.reduce((sum, position) => sum + position.quantity, 0)
      return `${total - vacanciesOf(row.original)}/${total}`
    },
  },
  {
    id: 'status',
    header: ({ column }) => <DataGridColumnHeader title="Situação" column={column} />,
    meta: { headerTitle: 'Situação' },
    size: 150,
    cell: ({ row }) => {
      const openings = vacanciesOf(row.original)
      return openings > 0 ? (
        <span className="inline-flex items-center rounded-full bg-warning/10 px-2 py-0.5 text-xs font-medium text-warning ring-1 ring-warning/30">
          {openings === 1 ? '1 vaga aberta' : `${openings} vagas abertas`}
        </span>
      ) : (
        <span className="inline-flex items-center rounded-full bg-success/10 px-2 py-0.5 text-xs font-medium text-success ring-1 ring-success/30">Completa</span>
      )
    },
  },
  {
    id: 'staff',
    header: ({ column }) => <DataGridColumnHeader title="Pessoas" column={column} />,
    meta: { headerTitle: 'Pessoas', headerClassName: 'hidden sm:table-cell', cellClassName: 'hidden sm:table-cell tabular-nums' },
    size: 100,
    cell: ({ row }) => row.original.staff.length,
  },
  {
    id: 'actions',
    header: () => <span className="sr-only">Opções</span>,
    enableHiding: false,
    enablePinning: false,
    enableResizing: false,
    size: 96,
    meta: { headerTitle: 'Opções', cellClassName: 'text-center' },
    cell: ({ row, table }) => {
      const ctx = table.options.meta?.rooms
      if (!ctx) return null
      const room = row.original
      // O clique da linha abre os detalhes: os botões não deixam o evento subir.
      const act = (action: (room: EventRoom) => void) => (event: { stopPropagation: () => void }) => {
        event.stopPropagation()
        action(room)
      }
      return (
        <span className="inline-flex items-center gap-1" onKeyDown={(event) => event.stopPropagation()}>
          <Button
            type="button"
            variant="ghost"
            mode="icon"
            size="icon"
            className="size-9 text-muted-foreground hover:bg-primary/10 hover:text-primary"
            aria-label={`Editar sala ${room.number}`}
            title="Editar sala"
            onClick={act(ctx.edit)}
          >
            <Pencil />
          </Button>
          <Button
            type="button"
            variant="ghost"
            mode="icon"
            size="icon"
            className="size-9 text-muted-foreground hover:bg-danger/10 hover:text-danger"
            aria-label={`Excluir sala ${room.number}`}
            title="Excluir sala"
            onClick={act(ctx.remove)}
          >
            <Trash2 />
          </Button>
        </span>
      )
    },
  },
]
