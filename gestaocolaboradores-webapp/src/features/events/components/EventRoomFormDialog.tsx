import { useState, type FormEvent } from 'react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Dialog, DialogBody, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { Input } from '../../../components/ui/input'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import { Textarea } from '../../../components/ui/textarea'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { textOrNull } from '../format'
import { parsePositiveInt, type PositionDraft } from '../roomDraft'
import { createEventRoom, updateEventRoom } from '../services/eventsService'
import { roomServiceLabels, type EventRoom, type RoleOption, type RoomServiceType } from '../types'
import { PositionRows } from './PositionRows'

interface EventRoomFormDialogProps {
  eventId: string
  roles: RoleOption[]
  open: boolean
  onOpenChange: (open: boolean) => void
  /** Sala em edição; ausente para cadastro. */
  room?: EventRoom
  onSaved: () => void
}

/** Cadastro e edição de sala: dados e vagas por função. */
export function EventRoomFormDialog({ open, onOpenChange, ...props }: EventRoomFormDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent aria-describedby={undefined}>
        {open && <RoomForm {...props} onClose={() => onOpenChange(false)} />}
      </DialogContent>
    </Dialog>
  )
}

const MIN_POSITIONS = 2
/** Mesmo padrão aplicado pela API quando as vagas não são enviadas. */
const DEFAULT_ROLES = ['Chefe de sala', 'Fiscal de sala']

function initialPositions(room: EventRoom | undefined, roles: RoleOption[]): PositionDraft[] {
  if (room) return room.positions.map((position, key) => ({ key, roleId: position.roleId, quantity: String(position.quantity) }))
  return DEFAULT_ROLES.map((name, key) => ({
    key,
    roleId: roles.find((role) => role.name.localeCompare(name, 'pt-BR', { sensitivity: 'base' }) === 0)?.id ?? '',
    quantity: '1',
  }))
}

function RoomForm({ eventId, roles, room, onSaved, onClose }: Omit<EventRoomFormDialogProps, 'open' | 'onOpenChange'> & { onClose: () => void }) {
  const [number, setNumber] = useState(room?.number ?? '')
  const [participants, setParticipants] = useState(room?.participants?.toString() ?? '')
  const [block, setBlock] = useState(room?.block ?? '')
  const [floor, setFloor] = useState(room?.floor ?? '')
  const [serviceType, setServiceType] = useState<RoomServiceType>(room?.serviceType ?? 'Regular')
  const [notes, setNotes] = useState(room?.notes ?? '')
  const [positions, setPositions] = useState<PositionDraft[]>(() => initialPositions(room, roles))
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)

  const total = positions.reduce((sum, position) => sum + (parsePositiveInt(position.quantity) ?? 0), 0)
  // Sala vinda de texto digitado não tem participantes; editá-la não obriga a informar, mas o cadastro novo sim.
  const participantsError =
    participants.trim() === '' ? (room ? null : 'Informe os participantes.') : parsePositiveInt(participants) === null ? 'Informe um número maior que zero.' : null
  const numberError = number.trim() === '' ? 'Informe o número da sala.' : null
  const positionsError = positions.some((position) => position.roleId === '' || parsePositiveInt(position.quantity) === null)
    ? 'Escolha a função e a quantidade de cada vaga.'
    : total < MIN_POSITIONS
      ? `A sala precisa de pelo menos ${MIN_POSITIONS} vagas.`
      : null

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setTouched(true)
    if (numberError || participantsError || positionsError || busy) return
    setBusy(true)
    setError(null)
    try {
      const input = {
        number: number.trim(),
        participants: parsePositiveInt(participants),
        block: textOrNull(block),
        floor: textOrNull(floor),
        serviceType,
        notes: textOrNull(notes),
        positions: positions.map((position) => ({ roleId: position.roleId, quantity: parsePositiveInt(position.quantity) ?? 0 })),
      }
      if (room) await updateEventRoom(eventId, room.id, input, room.version)
      else await createEventRoom(eventId, input)
      onSaved()
      onClose()
    } catch (reason) {
      setError(toApiError(reason))
      setBusy(false)
    }
  }

  return (
    <form onSubmit={(event) => void submit(event)} noValidate>
      <DialogHeader>
        <DialogTitle>{room ? `Editar sala ${room.number}` : 'Nova sala'}</DialogTitle>
      </DialogHeader>
      <DialogBody className="flex flex-col gap-4">
        {error && <ErrorAlert error={error} />}
        <div className="grid gap-4 sm:grid-cols-2">
          <FormField id="room-number" label="Número real" required error={touched ? numberError : null} hint={room ? 'Se mudar, as pessoas da sala acompanham.' : 'Ex.: 101'}>
            {(control) => <Input {...control} value={number} maxLength={50} autoFocus autoComplete="off" onChange={(e) => setNumber(e.target.value)} />}
          </FormField>
          <FormField id="room-participants" label="Participantes" required={!room} error={touched ? participantsError : null} hint="Capacidade de alunos da sala.">
            {(control) => <Input {...control} value={participants} inputMode="numeric" maxLength={5} autoComplete="off" onChange={(e) => setParticipants(e.target.value)} />}
          </FormField>
          <FormField id="room-block" label="Bloco">
            {(control) => <Input {...control} value={block} maxLength={50} onChange={(e) => setBlock(e.target.value)} />}
          </FormField>
          <FormField id="room-floor" label="Andar">
            {(control) => <Input {...control} value={floor} maxLength={50} onChange={(e) => setFloor(e.target.value)} />}
          </FormField>
          <FormField id="room-service" label="Tipo de atendimento" className="sm:col-span-2">
            {(control) => (
              <Select value={serviceType} onValueChange={(value) => setServiceType(value as RoomServiceType)}>
                <SelectTrigger {...control}>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  {Object.entries(roomServiceLabels).map(([value, label]) => (
                    <SelectItem key={value} value={value}>
                      {label}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            )}
          </FormField>
        </div>

        <fieldset className="flex flex-col gap-2 border-t border-line pt-4">
          <legend className="float-left text-sm font-medium text-ink">Vagas por função</legend>
          <PositionRows roles={roles} positions={positions} onChange={setPositions} />
          {touched && positionsError && (
            <p role="alert" className="text-xs text-danger">
              {positionsError}
            </p>
          )}
        </fieldset>

        <FormField id="room-notes" label="Observação">
          {(control) => <Textarea {...control} value={notes} maxLength={500} rows={2} onChange={(e) => setNotes(e.target.value)} />}
        </FormField>
      </DialogBody>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose} disabled={busy}>
          Cancelar
        </Button>
        <Button type="submit" variant="primary" disabled={busy}>
          {busy ? 'Salvando…' : 'Salvar'}
        </Button>
      </DialogFooter>
    </form>
  )
}
