import { useState, type FormEvent } from 'react'
import { DatePicker } from '../../../components/DatePicker'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Dialog, DialogBody, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { Input } from '../../../components/ui/input'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { textOrNull } from '../format'
import { parsePositiveInt, type RoomRowDraft } from '../roomDraft'
import { createEvent, updateEvent } from '../services/eventsService'
import type { EventSummary } from '../types'
import { EventRoomRows } from './EventRoomRows'

interface EventFormDialogProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  /** Evento em edição; ausente para cadastro. */
  event?: EventSummary
  onSaved: (event: EventSummary) => void
}

/** Cadastro (nome, data, local e, opcionalmente, salas) e edição (nome, data, local) de evento. */
export function EventFormDialog({ open, onOpenChange, event, onSaved }: EventFormDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent aria-describedby={undefined}>
        {open && <EventForm event={event} onCancel={() => onOpenChange(false)} onSaved={onSaved} />}
      </DialogContent>
    </Dialog>
  )
}

function EventForm({ event, onCancel, onSaved }: { event?: EventSummary; onCancel: () => void; onSaved: (event: EventSummary) => void }) {
  const [name, setName] = useState(event?.name ?? '')
  const [date, setDate] = useState(event?.date ?? '')
  const [location, setLocation] = useState(event?.location ?? '')
  const [rooms, setRooms] = useState<RoomRowDraft[]>([])
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)

  const nameError = touched && name.trim() === '' ? 'Informe o nome do evento.' : null
  const dateError = touched && date === '' ? 'Informe a data.' : null

  const invalidRooms = rooms.some((room) => room.number.trim() === '' || parsePositiveInt(room.participants) === null)
  const roomsError = touched && invalidRooms ? 'Informe o número e os participantes de cada sala.' : null

  const submit = async (formEvent: FormEvent) => {
    formEvent.preventDefault()
    setTouched(true)
    if (name.trim() === '' || date === '' || invalidRooms || busy) return
    setBusy(true)
    setError(null)
    try {
      const input = { name: name.trim(), date, location: textOrNull(location) }
      const saved = event ? await updateEvent(event.id, input, event.version) : await createEvent({
            ...input,
            rooms: rooms.map((room) => ({
              number: room.number.trim(),
              participants: parsePositiveInt(room.participants),
              block: textOrNull(room.block),
              floor: textOrNull(room.floor),
              serviceType: 'Regular',
              notes: null,
            })),
          })
      onSaved(saved)
    } catch (reason) {
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }

  return (
    <form onSubmit={submit} noValidate>
      <DialogHeader>
        <DialogTitle>{event ? 'Editar evento' : 'Novo evento'}</DialogTitle>
      </DialogHeader>
      <DialogBody className="flex flex-col gap-4">
        {error && <ErrorAlert error={error} />}
        <FormField id="event-name" label="Nome" required error={nameError} hint="Ex.: ENEM 2026 – Bloco B UNIFANAP">
          {(control) => <Input {...control} value={name} maxLength={150} autoFocus onChange={(e) => setName(e.target.value)} />}
        </FormField>
        <div className="grid gap-4 sm:grid-cols-2">
          <FormField id="event-date" label="Data" required error={dateError}>
            {(control) => <DatePicker {...control} value={date} onChange={setDate} />}
          </FormField>
          <FormField id="event-location" label="Local">
            {(control) => <Input {...control} value={location} maxLength={200} onChange={(e) => setLocation(e.target.value)} />}
          </FormField>
        </div>
        {!event && <EventRoomRows rows={rooms} onChange={setRooms} error={roomsError} />}
      </DialogBody>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onCancel} disabled={busy}>
          Cancelar
        </Button>
        <Button type="submit" variant="primary" disabled={busy}>
          {busy ? 'Salvando…' : 'Salvar'}
        </Button>
      </DialogFooter>
    </form>
  )
}
