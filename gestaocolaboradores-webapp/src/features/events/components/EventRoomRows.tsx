import { Plus, Trash2 } from 'lucide-react'
import { Button } from '../../../components/ui/button'
import { Input } from '../../../components/ui/input'
import { nextRoomRow, type RoomRowDraft } from '../roomDraft'

const MAX_ROOMS = 200
const gridClass = 'grid grid-cols-[1fr_1fr_auto] items-center gap-2 sm:grid-cols-[1fr_1fr_1fr_1fr_auto]'

interface EventRoomRowsProps {
  rows: RoomRowDraft[]
  onChange: (rows: RoomRowDraft[]) => void
  error: string | null
}

/** Salas cadastradas junto com o evento (opcional): uma linha por sala, com as vagas padrão. */
export function EventRoomRows({ rows, onChange, error }: EventRoomRowsProps) {
  const update = (key: number, patch: Partial<RoomRowDraft>) => onChange(rows.map((row) => (row.key === key ? { ...row, ...patch } : row)))

  return (
    <section aria-labelledby="event-rooms-title" className="flex flex-col gap-2 border-t border-line pt-4">
      <h3 id="event-rooms-title" className="text-sm font-medium text-ink">
        Salas <span className="font-normal text-muted-foreground">(opcional)</span>
      </h3>
      <p className="text-xs text-muted-foreground">Cada sala nasce com 1 vaga de Chefe de sala e 1 de Fiscal de sala. Outras funções podem ser adicionadas depois, na aba Salas do evento.</p>
      {rows.length > 0 && (
        <div className="flex max-h-72 flex-col gap-2 overflow-y-auto p-0.5">
          <div aria-hidden="true" className={`${gridClass} text-xs font-medium text-muted-foreground`}>
            <span>
              Número real <span className="text-danger">*</span>
            </span>
            <span>
              Participantes <span className="text-danger">*</span>
            </span>
            <span className="hidden sm:block">Bloco</span>
            <span className="hidden sm:block">Andar</span>
            <span className="w-9" />
          </div>
          {rows.map((row, index) => (
            <div key={row.key} role="group" aria-label={`Sala ${index + 1}`} className={gridClass}>
              <Input aria-label="Número real" placeholder="Ex.: 101" value={row.number} maxLength={50} autoComplete="off" aria-invalid={error !== null && row.number.trim() === ''} onChange={(e) => update(row.key, { number: e.target.value })} />
              <Input aria-label="Participantes" placeholder="Ex.: 40" value={row.participants} inputMode="numeric" maxLength={5} autoComplete="off" onChange={(e) => update(row.key, { participants: e.target.value })} />
              <Input aria-label="Bloco" placeholder="Bloco" value={row.block} maxLength={50} className="order-last sm:order-none" onChange={(e) => update(row.key, { block: e.target.value })} />
              <Input aria-label="Andar" placeholder="Andar" value={row.floor} maxLength={50} className="order-last sm:order-none" onChange={(e) => update(row.key, { floor: e.target.value })} />
              <Button type="button" variant="ghost" mode="icon" size="icon" className="text-muted-foreground hover:text-danger" aria-label={`Retirar sala ${row.number || index + 1}`} onClick={() => onChange(rows.filter((item) => item.key !== row.key))}>
                <Trash2 />
              </Button>
            </div>
          ))}
        </div>
      )}
      {error && (
        <p role="alert" className="text-xs text-danger">
          {error}
        </p>
      )}
      <Button type="button" variant="outline" className="w-fit" disabled={rows.length >= MAX_ROOMS} onClick={() => onChange([...rows, nextRoomRow(rows)])}>
        <Plus /> Adicionar sala
      </Button>
    </section>
  )
}
