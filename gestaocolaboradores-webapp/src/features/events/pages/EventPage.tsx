import { useState } from 'react'
import { ArrowLeft, CalendarDays, CircleCheck, CircleDashed, CircleX, DoorOpen, MapPin, Pencil, RefreshCw, Trash2, UserCheck, UserX, Users, type LucideIcon } from 'lucide-react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { Button } from '../../../components/ui/button'
import { Skeleton } from '../../../components/ui/skeleton'
import { useRemote } from '../../../hooks/useRemote'
import { RegistrationLinkDialog } from '../../event-registration/components/RegistrationLinkDialog'
import { EventFormDialog } from '../components/EventFormDialog'
import { StaffPanel } from '../components/StaffPanel'
import { formatDate } from '../format'
import { deleteEvent, getEvent, getEventPositions, listEventRooms, listRoleOptions, listStaffRooms } from '../services/eventsService'
import type { EventSummary } from '../types'

/** Gestão de um evento: resumo de presença e colaboradores alocados. */
export function EventPage() {
  const { eventId = '' } = useParams()
  const navigate = useNavigate()
  const event = useRemote(`event|${eventId}`, (signal) => getEvent(eventId, signal))
  const roles = useRemote('roles', (signal) => listRoleOptions(signal))
  const rooms = useRemote(`rooms|${eventId}`, (signal) => listStaffRooms(eventId, signal))
  const eventRooms = useRemote(`event-rooms|${eventId}`, (signal) => listEventRooms(eventId, signal))
  const positions = useRemote(`event-positions|${eventId}`, (signal) => getEventPositions(eventId, signal))
  const [linkOpen, setLinkOpen] = useState(false)
  const [editOpen, setEditOpen] = useState(false)
  const [deleteOpen, setDeleteOpen] = useState(false)
  const [refreshToken, setRefreshToken] = useState(0)

  const refresh = () => {
    event.reload()
    rooms.reload()
    eventRooms.reload()
    positions.reload()
  }

  if (event.status === 'error') {
    return (
      <div className="flex flex-col gap-4">
        <BackLink />
        <ErrorAlert error={event.error} onRetry={event.reload} />
      </div>
    )
  }

  /** "Atualizar" da tela: evento, totais, salas e as listagens. */
  const reloadAll = () => {
    refresh()
    setRefreshToken((value) => value + 1)
  }

  const summary = event.data
  return (
    <div className="flex flex-col gap-4">
      <section className="overflow-hidden rounded-xl border border-line bg-surface shadow-xs">
        <header className="flex flex-wrap items-start justify-between gap-4 px-5 py-4">
          <div className="flex min-w-0 items-start gap-3">
            <Button asChild variant="ghost" mode="icon" size="icon" className="mt-3 size-10 shrink-0 text-muted-foreground hover:text-ink">
              <Link to="/events" aria-label="Voltar para Eventos" title="Voltar para Eventos">
                <ArrowLeft />
              </Link>
            </Button>
            <div className="min-w-0">
            <p className="text-xs font-semibold uppercase tracking-wide text-primary">Evento</p>
            {summary ? (
              <>
                <h1 className="mt-0.5 text-2xl font-semibold text-ink">{summary.name}</h1>
                <p className="mt-1 flex flex-wrap items-center gap-x-4 gap-y-1 text-sm text-muted-foreground">
                  <span className="inline-flex items-center gap-1.5">
                    <CalendarDays aria-hidden="true" className="size-4" />
                    {formatDate(summary.date)}
                  </span>
                  {summary.location && (
                    <span className="inline-flex items-center gap-1.5">
                      <MapPin aria-hidden="true" className="size-4" />
                      {summary.location}
                    </span>
                  )}
                </p>
              </>
            ) : (
              <Skeleton className="mt-1 h-12 w-72" />
            )}
            </div>
          </div>
          {summary && (
            <div className="flex flex-wrap gap-2">
              <Button type="button" variant="light" size="md" disabled={event.status === 'loading'} onClick={reloadAll}>
                <RefreshCw className={event.status === 'loading' ? 'animate-spin' : ''} /> Atualizar
              </Button>
              <Button type="button" variant="light" size="md" onClick={() => setEditOpen(true)}>
                <Pencil /> Editar
              </Button>
              <Button type="button" variant="ghost" size="md" className="text-danger hover:bg-danger/10 hover:text-danger" onClick={() => setDeleteOpen(true)}>
                <Trash2 /> Excluir
              </Button>
            </div>
          )}
        </header>
        {summary && <EventSummaryPanel summary={summary} />}
      </section>

      {roles.status === 'error' && <ErrorAlert error={roles.error} onRetry={roles.reload} />}
      {rooms.status === 'error' && <ErrorAlert error={rooms.error} onRetry={rooms.reload} />}
      {eventRooms.status === 'error' && <ErrorAlert error={eventRooms.error} onRetry={eventRooms.reload} />}
      {positions.status === 'error' && <ErrorAlert error={positions.error} onRetry={positions.reload} />}
      <StaffPanel
        eventId={eventId}
        roles={roles.data ?? []}
        rooms={rooms.data ?? []}
        eventRooms={eventRooms.data}
        positions={positions.data}
        onChanged={refresh}
        refreshToken={refreshToken}
        onRegistrationLink={() => setLinkOpen(true)}
      />

      {summary && (
        <>
          <RegistrationLinkDialog open={linkOpen} onOpenChange={setLinkOpen} event={summary} onChanged={refresh} />
          <EventFormDialog
            open={editOpen}
            onOpenChange={setEditOpen}
            event={summary}
            onSaved={() => {
              setEditOpen(false)
              refresh()
            }}
          />
          <ConfirmDialog
            open={deleteOpen}
            onOpenChange={setDeleteOpen}
            title="Excluir evento"
            description="Somente eventos sem colaboradores alocados podem ser excluídos. As salas cadastradas são excluídas junto."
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
    <Link to="/events" className="inline-flex min-h-9 w-fit items-center gap-1 text-sm text-muted-foreground hover:text-ink">
      <ArrowLeft aria-hidden="true" className="size-4" /> Eventos
    </Link>
  )
}

function EventSummaryPanel({ summary }: { summary: EventSummary }) {
  const total = summary.staffCount
  const percent = (value: number) => (total > 0 ? (value / total) * 100 : 0)
  const rooms = summary.participantCount > 0 ? `${summary.roomCount} salas, ${summary.participantCount} participantes` : undefined
  const presentPercent = Math.round(percent(summary.presentCount))
  const stats: { label: string; hint?: string; value: number; icon: LucideIcon; tone: string }[] = [
    { label: 'Colaboradores', value: summary.staffCount, icon: Users, tone: 'bg-primary/10 text-primary' },
    { label: 'Presentes', value: summary.presentCount, icon: CircleCheck, tone: 'bg-success/10 text-success' },
    { label: 'Ausentes', value: summary.absentCount, icon: CircleX, tone: 'bg-danger/10 text-danger' },
    { label: 'Não informados', value: summary.pendingCount, icon: CircleDashed, tone: 'bg-muted text-muted-foreground' },
    { label: 'Alocados', value: summary.allocatedCount, icon: UserCheck, tone: 'bg-success/10 text-success' },
    { label: 'Sem função', value: summary.withoutRoleCount, icon: UserX, tone: summary.withoutRoleCount > 0 ? 'bg-warning/10 text-warning' : 'bg-muted text-muted-foreground' },
    { label: 'Salas', hint: rooms, value: summary.roomCount, icon: DoorOpen, tone: 'bg-muted text-muted-foreground' },
  ]

  return (
    <div data-tour="event-summary" className="border-t border-line bg-canvas/60 px-5 py-4">
      <div className="mb-4">
        <div className="mb-1.5 flex flex-wrap items-baseline justify-between gap-2 text-xs">
          <span className="font-medium text-ink">Presença</span>
          <span className="tabular-nums text-muted-foreground">
            {summary.presentCount} de {total} presentes ({presentPercent}%)
          </span>
        </div>
        <div
          className="flex h-2 overflow-hidden rounded-full bg-muted"
          role="img"
          aria-label={`${summary.presentCount} presentes, ${summary.absentCount} ausentes e ${summary.pendingCount} não informados de ${total}`}
        >
          <div className="bg-success" style={{ width: `${percent(summary.presentCount)}%` }} />
          <div className="bg-danger" style={{ width: `${percent(summary.absentCount)}%` }} />
        </div>
      </div>
      <dl className="grid grid-cols-2 gap-3 sm:grid-cols-4 xl:grid-cols-7">
        {stats.map((stat) => {
          const Icon = stat.icon
          return (
            <div key={stat.label} title={stat.hint} className="flex items-center gap-3 rounded-lg border border-line bg-surface px-3 py-2.5">
              <span className={`flex size-9 shrink-0 items-center justify-center rounded-lg ${stat.tone}`}>
                <Icon aria-hidden="true" className="size-4" />
              </span>
              <div className="min-w-0">
                <dt className="truncate text-xs text-muted-foreground">{stat.label}</dt>
                <dd className="text-lg font-semibold leading-tight tabular-nums text-ink">{stat.value}</dd>
                {stat.hint && <dd className="text-xs text-muted-foreground">{summary.participantCount} participantes</dd>}
              </div>
            </div>
          )
        })}
      </dl>
    </div>
  )
}
