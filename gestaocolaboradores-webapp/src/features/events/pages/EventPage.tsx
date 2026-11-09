import { useState } from 'react'
import { ArrowLeft, Pencil, Trash2 } from 'lucide-react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { Button } from '../../../components/ui/button'
import { Skeleton } from '../../../components/ui/skeleton'
import { useRemote } from '../../../hooks/useRemote'
import { EventFormDialog } from '../components/EventFormDialog'
import { StaffPanel } from '../components/StaffPanel'
import { formatDate } from '../format'
import { deleteEvent, getEvent, listRoleOptions, listStaffRooms } from '../services/eventsService'
import type { EventSummary } from '../types'

/** Gestão de um evento: resumo de presença e colaboradores alocados. */
export function EventPage() {
  const { eventId = '' } = useParams()
  const navigate = useNavigate()
  const event = useRemote(`event|${eventId}`, (signal) => getEvent(eventId, signal))
  const roles = useRemote('roles', (signal) => listRoleOptions(signal))
  const rooms = useRemote(`rooms|${eventId}`, (signal) => listStaffRooms(eventId, signal))
  const [editOpen, setEditOpen] = useState(false)
  const [deleteOpen, setDeleteOpen] = useState(false)

  const refresh = () => {
    event.reload()
    rooms.reload()
  }

  if (event.status === 'error') {
    return (
      <div className="flex flex-col gap-4">
        <BackLink />
        <ErrorAlert error={event.error} onRetry={event.reload} />
      </div>
    )
  }

  const summary = event.data
  return (
    <div className="flex flex-col gap-4">
      <BackLink />
      <header className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0">
          {summary ? (
            <>
              <h1 className="text-xl font-semibold">{summary.name}</h1>
              <p className="text-sm text-muted">
                {formatDate(summary.date)}
                {summary.location && ` · ${summary.location}`}
              </p>
            </>
          ) : (
            <Skeleton className="h-12 w-72" />
          )}
        </div>
        {summary && (
          <div className="flex gap-2">
            <Button type="button" variant="outline" onClick={() => setEditOpen(true)}>
              <Pencil /> Editar
            </Button>
            <Button type="button" variant="outline" className="text-danger" onClick={() => setDeleteOpen(true)}>
              <Trash2 /> Excluir
            </Button>
          </div>
        )}
      </header>

      {summary && <SummaryBar summary={summary} />}

      {roles.status === 'error' && <ErrorAlert error={roles.error} onRetry={roles.reload} />}
      {rooms.status === 'error' && <ErrorAlert error={rooms.error} onRetry={rooms.reload} />}
      <StaffPanel eventId={eventId} roles={roles.data ?? []} rooms={rooms.data ?? []} onChanged={refresh} />

      {summary && (
        <>
          <EventFormDialog
            open={editOpen}
            onOpenChange={setEditOpen}
            event={summary}
            onSaved={() => {
              setEditOpen(false)
              event.reload()
            }}
          />
          <ConfirmDialog
            open={deleteOpen}
            onOpenChange={setDeleteOpen}
            title="Excluir evento"
            description="Somente eventos sem colaboradores alocados podem ser excluídos."
            confirmLabel="Excluir evento"
            onConfirm={async () => {
              await deleteEvent(eventId)
              navigate('/events')
            }}
          />
        </>
      )}
    </div>
  )
}

function BackLink() {
  return (
    <Link to="/events" className="inline-flex min-h-9 w-fit items-center gap-1 text-sm text-muted hover:text-ink">
      <ArrowLeft aria-hidden="true" className="size-4" /> Eventos
    </Link>
  )
}

function SummaryBar({ summary }: { summary: EventSummary }) {
  const items = [
    { label: 'Colaboradores', value: summary.staffCount, className: 'text-ink' },
    { label: 'Presentes', value: summary.presentCount, className: 'text-success' },
    { label: 'Ausentes', value: summary.absentCount, className: 'text-danger' },
    { label: 'Pendentes', value: summary.pendingCount, className: 'text-warning' },
    { label: 'Salas', value: summary.roomCount, className: 'text-ink' },
  ]
  return (
    <dl className="grid grid-cols-2 divide-line overflow-hidden rounded-lg border border-line bg-surface sm:grid-cols-5 sm:divide-x">
      {items.map((item) => (
        <div key={item.label} className="flex items-baseline justify-between gap-2 px-4 py-2.5 sm:flex-col sm:items-start sm:gap-0">
          <dt className="text-xs text-muted">{item.label}</dt>
          <dd className={`text-lg font-semibold tabular-nums ${item.className}`}>{item.value}</dd>
        </div>
      ))}
    </dl>
  )
}
