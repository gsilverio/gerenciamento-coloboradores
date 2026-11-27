import { useState } from 'react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { Dialog, DialogBody, DialogContent, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { Input } from '../../../components/ui/input'
import { Skeleton } from '../../../components/ui/skeleton'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { useRemote } from '../../../hooks/useRemote'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { listStaff, updateStaffMember } from '../services/eventsService'
import type { EventRoom, RoomPosition, StaffMember } from '../types'

const PAGE_SIZE = 50

interface Target {
  /** Nulo para vaga sem sala. */
  room: EventRoom | null
  position: RoomPosition
}

interface AssignToRoomDialogProps {
  eventId: string
  /** Vaga a preencher; indefinido fecha o diálogo. */
  target: Target | undefined
  onClose: () => void
  onAssigned: () => void
}

/** Escolha de uma pessoa do evento ainda sem sala para uma vaga; grava sala e função na alocação dela. */
export function AssignToRoomDialog({ eventId, target, onClose, onAssigned }: AssignToRoomDialogProps) {
  return (
    <Dialog open={target !== undefined} onOpenChange={(open) => !open && onClose()}>
      <DialogContent aria-describedby={undefined}>
        {target && <AssignContent eventId={eventId} target={target} onClose={onClose} onAssigned={onAssigned} />}
      </DialogContent>
    </Dialog>
  )
}

function interests(member: StaffMember) {
  return member.preferredRoles.length > 0 ? `Interesse: ${member.preferredRoles.map((role) => role.name).join(', ')}` : 'Sem função'
}

function AssignContent({ eventId, target, onClose, onAssigned }: { eventId: string; target: Target; onClose: () => void; onAssigned: () => void }) {
  const [search, setSearch] = useState('')
  const debounced = useDebouncedValue(search)
  const people = useRemote(`assign|${eventId}|${debounced}`, (signal) =>
    listStaff(eventId, { search: debounced, role: { kind: 'all' }, room: { kind: 'none' }, attendance: null, allocated: null }, { page: 1, pageSize: PAGE_SIZE }, signal),
  )
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const { room, position } = target

  const assign = async (member: StaffMember) => {
    if (busy) return
    setBusy(true)
    setError(null)
    try {
      const { fullName, cpf, notes } = member
      await updateStaffMember(eventId, member.id, { fullName, cpf, notes, roleId: position.roleId, room: room?.number ?? null }, member.version)
      onAssigned()
      onClose()
    } catch (reason) {
      setError(toApiError(reason))
      setBusy(false)
      people.reload()
    }
  }

  // Em vaga sem sala, quem já exerce a função sem sala já está contado nela.
  const items = (people.data?.items ?? []).filter((member) => room !== null || member.roleId !== position.roleId)
  return (
    <>
      <DialogHeader>
        <DialogTitle>
          {position.roleName}, {room ? `sala ${room.number}` : 'sem sala'}
        </DialogTitle>
      </DialogHeader>
      <DialogBody className="flex flex-col gap-3">
        {error && <ErrorAlert error={error} />}
        <Input aria-label="Buscar pessoa sem sala por nome ou CPF" placeholder="Buscar pessoa sem sala por nome ou CPF" value={search} autoFocus onChange={(e) => setSearch(e.target.value)} />
        {people.status === 'error' ? (
          <ErrorAlert error={people.error} onRetry={people.reload} />
        ) : !people.data ? (
          <Skeleton className="h-40 w-full" />
        ) : items.length === 0 ? (
          <p role="status" className="py-6 text-center text-sm text-muted-foreground">
            Nenhuma pessoa sem sala encontrada neste evento.
          </p>
        ) : (
          <ul className="max-h-80 divide-y divide-line overflow-y-auto">
            {items.map((member) => (
              <li key={member.id}>
                <button type="button" disabled={busy} onClick={() => void assign(member)} className="flex min-h-11 w-full flex-wrap items-center justify-between gap-x-3 px-2 py-2 text-left text-sm hover:bg-canvas disabled:opacity-60">
                  <span className="font-medium text-ink">{member.fullName}</span>
                  <span className="text-xs text-muted-foreground">
                    {member.roleId === null ? interests(member) : member.roleId === position.roleId ? member.roleName : `${member.roleName} (a função será trocada)`}
                  </span>
                </button>
              </li>
            ))}
          </ul>
        )}
        {people.data?.hasNextPage && <p className="text-xs text-muted-foreground">Mostrando as primeiras {PAGE_SIZE} pessoas. Use a busca para encontrar as demais.</p>}
      </DialogBody>
    </>
  )
}
