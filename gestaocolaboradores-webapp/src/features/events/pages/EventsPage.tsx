import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Plus } from 'lucide-react'
import { Link, useNavigate } from 'react-router-dom'
import { DataGridColumnHeader } from '../../../components/data-grid/data-grid-column-header'
import { PageHeader } from '../../../components/ListPage'
import { PagedDataGrid } from '../../../components/PagedDataGrid'
import { Button } from '../../../components/ui/button'
import { EventFormDialog } from '../components/EventFormDialog'
import { formatDate } from '../format'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { usePagedRemote } from '../../../hooks/useRemote'
import { listEvents } from '../services/eventsService'
import type { EventSummary } from '../types'

/** Lista de eventos com cadastro. A gestão acontece na página do evento. */
export function EventsPage() {
  const navigate = useNavigate()
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const events = usePagedRemote(debouncedSearch, (pagination, signal) => listEvents(debouncedSearch, pagination, signal))
  const [formOpen, setFormOpen] = useState(false)

  const columns = useMemo<ColumnDef<EventSummary>[]>(
    () => [
      {
        id: 'name',
        header: ({ column }) => <DataGridColumnHeader title="Evento" column={column} />,
        meta: { headerTitle: 'Evento' },
        size: 300,
        cell: ({ row }) => (
          <Link to={`/events/${row.original.id}`} className="font-medium text-brand hover:underline" onClick={(e) => e.stopPropagation()}>
            {row.original.name}
          </Link>
        ),
      },
      { id: 'date', header: 'Data', size: 110, meta: { cellClassName: 'tabular-nums' }, cell: ({ row }) => formatDate(row.original.date) },
      {
        id: 'location',
        header: ({ column }) => <DataGridColumnHeader title="Local" column={column} />,
        size: 220,
        meta: { headerTitle: 'Local', headerClassName: 'hidden md:table-cell', cellClassName: 'hidden md:table-cell' },
        cell: ({ row }) => row.original.location ?? <span className="text-muted-foreground">—</span>,
      },
      { id: 'rooms', header: 'Salas', size: 80, meta: { cellClassName: 'tabular-nums' }, cell: ({ row }) => row.original.roomCount },
      { id: 'staff', header: 'Colaboradores', size: 120, meta: { cellClassName: 'tabular-nums' }, cell: ({ row }) => row.original.staffCount },
      {
        id: 'attendance',
        header: ({ column }) => <DataGridColumnHeader title="Presença" column={column} />,
        size: 200,
        meta: { headerTitle: 'Presença', headerClassName: 'hidden sm:table-cell', cellClassName: 'hidden sm:table-cell tabular-nums text-muted-foreground' },
        cell: ({ row }) => `${row.original.presentCount} presentes · ${row.original.absentCount} ausentes · ${row.original.pendingCount} pendentes`,
      },
    ],
    [],
  )

  return (
    <div className="flex flex-col gap-4">
      <PageHeader
        title="Eventos"
        description="Cadastre o evento e depois gerencie salas, colaboradores e presença."
        refreshing={events.status === 'loading'}
        onRefresh={events.reload}
      />

      <PagedDataGrid
        storageKey="gestao-colaboradores:events-grid-columns"
        label="Eventos"
        noun="eventos"
        columns={columns}
        data={events.data}
        loading={events.status === 'loading'}
        error={events.error}
        page={events.page}
        pageSize={events.pageSize}
        onPageChange={events.setPage}
        onPageSizeChange={events.setPageSize}
        onReload={events.reload}
        hideReload
        actions={
          <Button data-tour="new-event" type="button" variant="primary" size="md" onClick={() => setFormOpen(true)}>
            <Plus /> Novo evento
          </Button>
        }
        search={{ value: search, onChange: setSearch, placeholder: 'Buscar evento' }}
        onRowClick={(event) => navigate(`/events/${event.id}`)}
        emptyMessage={search ? 'Nenhum evento encontrado.' : 'Nenhum evento cadastrado. Use "Novo evento".'}
      />

      <EventFormDialog open={formOpen} onOpenChange={setFormOpen} onSaved={(event) => navigate(`/events/${event.id}`)} />
    </div>
  )
}
