import { Accessibility, CircleAlert, CircleCheck, DoorOpen, History, MapPin, StickyNote, UserMinus, UserPlus, Users } from 'lucide-react'
import { useState } from 'react'
import { Avatar, DetailSection, DetailStat, Pill } from '../../../components/DetailParts'
import { Tab, TabList } from '../../../components/Tabs'
import { Button } from '../../../components/ui/button'
import { Dialog, DialogContent, DialogTitle } from '../../../components/ui/dialog'
import type { EventRoom, RoomPosition } from '../types'
import { RoomHistoryList } from './RoomHistoryList'

type Tab = 'details' | 'history'

interface RoomDetailsDialogProps {
  eventId: string
  /** Sala aberta (dados mais recentes da listagem); indefinido fecha. */
  room: EventRoom | undefined
  busy: boolean
  onClose: () => void
  onFill: (room: EventRoom, position: RoomPosition) => void
  onRemovePerson: (room: EventRoom, memberId: string) => void
}

/** Detalhes da sala: identificação e resumo no topo; vagas com as pessoas e o histórico em abas. */
export function RoomDetailsDialog({ room, onClose, ...props }: RoomDetailsDialogProps) {
  return (
    <Dialog open={room !== undefined} onOpenChange={(open) => !open && onClose()}>
      <DialogContent size="lg" className="flex h-[min(88vh,52rem)] flex-col gap-0 overflow-hidden p-0" aria-describedby={undefined}>
        {room && <RoomDetails key={room.id} room={room} onClose={onClose} {...props} />}
      </DialogContent>
    </Dialog>
  )
}

function RoomDetails({ eventId, room, busy, onClose, onFill, onRemovePerson }: Omit<RoomDetailsDialogProps, 'room'> & { room: EventRoom }) {
  const [tab, setTab] = useState<Tab>('details')
  const total = room.positions.reduce((sum, position) => sum + position.quantity, 0)
  const filled = room.positions.reduce((sum, position) => sum + Math.min(position.filled, position.quantity), 0)
  const open = total - filled
  const place = [room.block && `Bloco ${room.block}`, room.floor && `${room.floor} andar`].filter(Boolean).join(' · ')
  const others = room.staff.filter((member) => !room.positions.some((position) => position.roleId === member.roleId))

  return (
    <>
      <header data-tour="room-details" className="border-b border-line bg-canvas px-5 sm:px-8 pb-0 pt-5">
        <div className="flex items-start gap-4 pr-12">
          <span aria-hidden="true" className="flex size-12 shrink-0 items-center justify-center rounded-xl bg-primary/10 text-primary">
            <DoorOpen className="size-6" />
          </span>
          <div className="min-w-0">
            <p className="text-xs font-semibold uppercase tracking-wide text-primary">Sala</p>
            <DialogTitle className="text-2xl font-semibold leading-tight text-ink">{room.number}</DialogTitle>
            <div className="mt-2 flex flex-wrap items-center gap-2">
              {open > 0 ? (
                <Pill tone="warning" icon={<CircleAlert aria-hidden="true" className="size-3.5" />}>
                  {open === 1 ? '1 vaga aberta' : `${open} vagas abertas`}
                </Pill>
              ) : (
                <Pill tone="success" icon={<CircleCheck aria-hidden="true" className="size-3.5" />}>
                  Completa
                </Pill>
              )}
              {room.serviceType === 'Specialized' && (
                <Pill tone="primary" icon={<Accessibility aria-hidden="true" className="size-3.5" />}>
                  Atendimento especializado
                </Pill>
              )}
              {place && (
                <span className="inline-flex items-center gap-1 text-xs text-muted-foreground">
                  <MapPin aria-hidden="true" className="size-3.5" /> {place}
                </span>
              )}
            </div>
          </div>
        </div>

        <dl className="mt-4 grid grid-cols-3 divide-x divide-line rounded-lg border border-line bg-surface">
          <DetailStat label="Participantes" value={room.participants ?? '—'} />
          <DetailStat label="Vagas preenchidas" value={`${filled} de ${total}`}>
            <div className="mt-1.5 h-1.5 overflow-hidden rounded-full bg-muted" role="img" aria-label={`${filled} de ${total} vagas preenchidas`}>
              <div className={`h-full rounded-full ${open > 0 ? 'bg-warning' : 'bg-success'}`} style={{ width: `${total > 0 ? (filled / total) * 100 : 0}%` }} />
            </div>
          </DetailStat>
          <DetailStat label="Pessoas na sala" value={room.staff.length} />
        </dl>

        <TabList label="Conteúdo da sala" className="mt-5">
          <Tab active={tab === 'details'} onClick={() => setTab('details')} icon={<Users aria-hidden="true" />}>
            Vagas e pessoas
          </Tab>
          <Tab data-tour="room-history" active={tab === 'history'} onClick={() => setTab('history')} icon={<History aria-hidden="true" />}>
            Histórico
          </Tab>
        </TabList>
      </header>

      <div className="min-h-0 flex-1 overflow-y-auto px-5 sm:px-8 py-6">
        {tab === 'history' ? (
          <RoomHistoryList eventId={eventId} room={room} />
        ) : (
          <div className="flex flex-col gap-6">
            {room.notes && (
              <p className="flex gap-2 rounded-lg border border-warning/30 bg-warning/5 px-3 py-2.5 text-sm text-ink">
                <StickyNote aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-warning" />
                <span>{room.notes}</span>
              </p>
            )}
            <DetailSection title="Vagas por função">
              <div className="flex flex-col gap-3">
                {room.positions.map((position) => (
                  <PositionBlock key={position.roleId} room={room} position={position} busy={busy} onFill={onFill} onRemovePerson={onRemovePerson} />
                ))}
              </div>
            </DetailSection>
            {others.length > 0 && (
              <DetailSection title="Fora das vagas previstas">
                <ul className="divide-y divide-line overflow-hidden rounded-lg border border-warning/30">
                  {others.map((member) => (
                    <PersonRow key={member.id} name={member.fullName} detail={member.roleName ?? 'Sem função'} busy={busy} onRemove={() => onRemovePerson(room, member.id)} />
                  ))}
                </ul>
              </DetailSection>
            )}
          </div>
        )}
      </div>

      <footer className="flex flex-wrap items-center justify-end gap-2 border-t border-line bg-canvas px-5 sm:px-8 py-3">
        <Button type="button" variant="outline" onClick={onClose}>
          Fechar
        </Button>
      </footer>
    </>
  )
}

function PositionBlock({ room, position, busy, onFill, onRemovePerson }: {
  room: EventRoom
  position: RoomPosition
  busy: boolean
  onFill: (room: EventRoom, position: RoomPosition) => void
  onRemovePerson: (room: EventRoom, memberId: string) => void
}) {
  const people = room.staff.filter((member) => member.roleId === position.roleId)
  const empty = Math.max(0, position.quantity - people.length)
  const complete = empty === 0
  return (
    <div className="overflow-hidden rounded-lg border border-line">
      <div className="flex items-center justify-between gap-3 border-b border-line bg-canvas px-4 py-2">
        <h4 className="text-sm font-semibold text-ink">{position.roleName}</h4>
        <Pill tone={complete ? 'success' : 'muted'}>
          {people.length} de {position.quantity}
        </Pill>
      </div>
      <ul className="divide-y divide-line">
        {people.map((member) => (
          <PersonRow key={member.id} name={member.fullName} busy={busy} onRemove={() => onRemovePerson(room, member.id)} />
        ))}
        {Array.from({ length: empty }, (_, index) => (
          <li key={`empty-${index}`} className="flex min-h-14 items-center gap-3 px-4 py-2">
            <span aria-hidden="true" className="size-8 shrink-0 rounded-full border-2 border-dashed border-line" />
            <span className="flex-1 text-sm text-muted-foreground">Vaga aberta</span>
            {index === 0 && (
              <Button type="button" variant="outline" size="sm" disabled={busy} onClick={() => onFill(room, position)}>
                <UserPlus /> Preencher
              </Button>
            )}
          </li>
        ))}
      </ul>
    </div>
  )
}

function PersonRow({ name, detail, busy, onRemove }: { name: string; detail?: string; busy: boolean; onRemove: () => void }) {
  return (
    <li className="flex min-h-14 items-center gap-3 px-4 py-2">
      <Avatar name={name} size="sm" />
      <span className="min-w-0 flex-1">
        <span className="block truncate text-sm font-medium text-ink">{name}</span>
        {detail && <span className="block truncate text-xs text-muted-foreground">{detail}</span>}
      </span>
      <Button
        type="button"
        variant="ghost"
        mode="icon"
        size="icon"
        className="size-9 shrink-0 text-muted-foreground hover:bg-danger/10 hover:text-danger"
        aria-label={`Retirar ${name} da sala`}
        title="Retirar da sala"
        disabled={busy}
        onClick={onRemove}
      >
        <UserMinus />
      </Button>
    </li>
  )
}
