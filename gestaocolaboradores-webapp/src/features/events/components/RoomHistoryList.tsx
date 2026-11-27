import { useState } from 'react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { Button } from '../../../components/ui/button'
import { Skeleton } from '../../../components/ui/skeleton'
import { useRemote } from '../../../hooks/useRemote'
import { formatCpf } from '../format'
import { listRoomHistory } from '../services/eventsService'
import type { RoomHistoryEntry } from '../types'

const PAGE_SIZE = 50
const dayFormatter = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric', timeZone: 'America/Sao_Paulo' })
const timeFormatter = new Intl.DateTimeFormat('pt-BR', { timeStyle: 'short', timeZone: 'America/Sao_Paulo' })

const roomFields: Record<string, string> = {
  Number: 'Número',
  Participants: 'Participantes',
  Block: 'Bloco',
  Floor: 'Andar',
  ServiceType: 'Tipo de atendimento',
  Notes: 'Observação da sala',
}

const staffFields: Record<string, string> = {
  FullName: 'Nome',
  Cpf: 'CPF',
  Role: 'Função',
  Attendance: 'Presença',
  Allocated: 'Alocação',
  Notes: 'Observação',
}

/** Histórico da sala, do mais recente ao mais antigo, só leitura. */
export function RoomHistoryList({ eventId, room }: { eventId: string; room: { id: string; number: string } }) {
  const [pages, setPages] = useState(1)
  const history = useRemote(`room-history|${room.id}|${pages}`, (signal) => listRoomHistory(eventId, room.id, pages * PAGE_SIZE, signal), `room-history|${room.id}`)
  const items = history.data?.items ?? []

  if (history.status === 'error') return <ErrorAlert error={history.error} onRetry={history.reload} />
  if (!history.data) return <Skeleton className="h-48 w-full" />

  return (
    <div className="flex flex-col gap-4">
      {/* Uma linha só, do mais recente ao mais antigo: cada registro é um ponto, com data e hora ao lado. */}
      <ol aria-label="Linha do tempo da sala">
        {items.map((entry, index) => {
          const first = index === 0
          const last = index === items.length - 1 && !history.data?.hasNextPage
          const at = new Date(entry.occurredAt)
          return (
            <li key={entry.id} className="grid grid-cols-[4.5rem_2rem_1fr] gap-x-2">
              <time dateTime={entry.occurredAt} className="flex flex-col items-end pt-px text-xs leading-tight tabular-nums">
                <span className="font-medium text-ink">{dayFormatter.format(at)}</span>
                <span className="text-muted-foreground">{timeFormatter.format(at)}</span>
              </time>
              <span className="relative flex justify-center pt-1">
                {/* Trecho da linha: emenda com o vizinho, sem começar antes do primeiro ponto nem passar do último. */}
                <span aria-hidden="true" className={`absolute left-1/2 w-0.5 -translate-x-1/2 bg-line ${first ? 'top-2.5' : 'top-0'} ${last ? 'h-2.5' : 'bottom-0'}`} />
                <span aria-hidden="true" className="relative size-3 rounded-full bg-success ring-4 ring-surface" />
              </span>
              <div className="min-w-0 pb-5">
                <p className="text-sm text-ink">{describe(entry)}</p>
                <p className="mt-0.5 text-xs text-muted-foreground">
                  por {entry.actorName}
                  {entry.roomNumber !== room.number && ` · sala ${entry.roomNumber} na época`}
                </p>
              </div>
            </li>
          )
        })}
      </ol>
      {history.data.hasNextPage && (
        <Button type="button" variant="outline" className="w-fit" disabled={history.status === 'loading'} onClick={() => setPages((value) => value + 1)}>
          Carregar mais
        </Button>
      )}
    </div>
  )
}

/** Frase do registro, com os valores do momento. */
function describe(entry: RoomHistoryEntry): string {
  const person = entry.staffName ? `${entry.staffName}${entry.staffCpf ? ` (CPF ${formatCpf(entry.staffCpf)})` : ''}` : ''
  const change = (label: string) => `${label}: ${entry.oldValue ?? '—'} → ${entry.newValue ?? '—'}`
  switch (entry.action) {
    case 'RoomCreated':
      return 'Sala criada.'
    case 'RoomDeleted':
      return 'Sala excluída.'
    case 'RoomChanged':
      return change(roomFields[entry.field ?? ''] ?? entry.field ?? 'Dado da sala')
    case 'PositionAdded':
      return `Vagas incluídas: ${entry.newValue} de ${entry.field}.`
    case 'PositionRemoved':
      return `Vagas retiradas: ${entry.oldValue} de ${entry.field}.`
    case 'PositionChanged':
      return `Vagas de ${entry.field}: ${entry.oldValue} → ${entry.newValue}.`
    case 'StaffEntered':
      return `${person} entrou na sala${entry.newValue ? ` como ${entry.newValue}` : ''}.`
    case 'StaffLeft':
      return `${person} saiu da sala.`
    case 'StaffChanged':
      return `${person}. ${change(staffFields[entry.field ?? ''] ?? entry.field ?? 'Dado')}`
  }
}
