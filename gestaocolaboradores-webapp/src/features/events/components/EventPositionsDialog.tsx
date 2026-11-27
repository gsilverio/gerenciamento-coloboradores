import { useState, type FormEvent } from 'react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { Button } from '../../../components/ui/button'
import { Dialog, DialogBody, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { parsePositiveInt, type PositionDraft } from '../roomDraft'
import { updateEventPositions } from '../services/eventsService'
import type { EventPositions, RoleOption } from '../types'
import { PositionRows } from './PositionRows'

interface EventPositionsDialogProps {
  eventId: string
  roles: RoleOption[]
  current: EventPositions
  open: boolean
  /** Abre com uma linha nova em branco, pronta para escolher mais uma função. */
  addRow?: boolean
  onOpenChange: (open: boolean) => void
  onSaved: () => void
}

/** Vagas do evento que não pertencem a nenhuma sala. */
export function EventPositionsDialog({ open, onOpenChange, ...props }: EventPositionsDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent aria-describedby={undefined}>
        {open && <PositionsForm {...props} onClose={() => onOpenChange(false)} />}
      </DialogContent>
    </Dialog>
  )
}

function PositionsForm({ eventId, roles, current, addRow = false, onSaved, onClose }: Omit<EventPositionsDialogProps, 'open' | 'onOpenChange'> & { onClose: () => void }) {
  // Versão observada ao abrir: uma recarga em segundo plano não pode liberar a gravação sobre dados que a pessoa não viu.
  const [version] = useState(current.version)
  const [positions, setPositions] = useState<PositionDraft[]>(() => {
    const existing = current.positions.map((position, key) => ({ key, roleId: position.roleId, quantity: String(position.quantity) }))
    return addRow ? [...existing, { key: existing.length, roleId: '', quantity: '1' }] : existing
  })
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const total = positions.reduce((sum, position) => sum + (parsePositiveInt(position.quantity) ?? 0), 0)
  const invalid = positions.some((position) => position.roleId === '' || parsePositiveInt(position.quantity) === null)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setTouched(true)
    if (invalid || busy) return
    setBusy(true)
    setError(null)
    try {
      await updateEventPositions(eventId, positions.map((position) => ({ roleId: position.roleId, quantity: parsePositiveInt(position.quantity) ?? 0 })), version)
      onSaved()
      onClose()
    } catch (reason) {
      const apiError = toApiError(reason)
      setError(apiError)
      setBusy(false)
      if (apiError.status === 409) onSaved()
    }
  }

  return (
    <form onSubmit={(event) => void submit(event)} noValidate>
      <DialogHeader>
        <DialogTitle>Configurar vagas sem sala</DialogTitle>
        <p className="text-sm text-muted-foreground">Funções que o evento precisa fora das salas, como Volante ou Fiscal de banheiro, e quantas pessoas em cada uma.</p>
      </DialogHeader>
      <DialogBody className="flex flex-col gap-4">
        {error && <ErrorAlert error={error} />}
        <PositionRows roles={roles} positions={positions} onChange={setPositions} emptyText="Nenhuma vaga sem sala. Adicione as funções que o evento precisa." />
        <p className="flex items-center justify-between gap-3 rounded-lg bg-canvas px-3 py-2 text-sm">
          <span className="text-muted-foreground">Total de vagas sem sala</span>
          <span className="font-semibold tabular-nums text-ink">{total}</span>
        </p>
        <p className="text-xs text-muted-foreground">Favoritos que se inscrevem pelo link só são alocados automaticamente em funções com vaga definida aqui ou nas salas.</p>
        {touched && invalid && (
          <p role="alert" className="text-xs text-danger">
            Escolha a função e a quantidade de cada vaga.
          </p>
        )}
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
