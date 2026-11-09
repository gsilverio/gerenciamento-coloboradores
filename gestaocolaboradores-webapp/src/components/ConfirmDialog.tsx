import { useState } from 'react'
import { toApiError } from '../services/http'
import type { ApiError } from '../types/api-error'
import { ErrorAlert } from './ErrorAlert'
import { Button } from './ui/button'
import { Dialog, DialogBody, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from './ui/dialog'

interface ConfirmDialogProps {
  open: boolean
  title: string
  description: string
  confirmLabel: string
  onOpenChange: (open: boolean) => void
  /** Ação confirmada; erros da API são exibidos no próprio diálogo. */
  onConfirm: () => Promise<void>
}

/** Confirmação de ação destrutiva, com bloqueio de clique duplo e erro exibido no diálogo. */
export function ConfirmDialog({ open, title, description, confirmLabel, onOpenChange, onConfirm }: ConfirmDialogProps) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)

  const close = (next: boolean) => {
    if (busy) return
    if (!next) setError(null)
    onOpenChange(next)
  }

  const confirm = async () => {
    setBusy(true)
    setError(null)
    try {
      await onConfirm()
      onOpenChange(false)
    } catch (reason) {
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Dialog open={open} onOpenChange={close}>
      <DialogContent className="max-w-md">
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>{description}</DialogDescription>
        </DialogHeader>
        {error && (
          <DialogBody>
            <ErrorAlert error={error} />
          </DialogBody>
        )}
        <DialogFooter>
          <Button type="button" variant="outline" disabled={busy} onClick={() => close(false)}>
            Cancelar
          </Button>
          <Button type="button" variant="destructive" disabled={busy} onClick={confirm}>
            {busy ? 'Aguarde…' : confirmLabel}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
