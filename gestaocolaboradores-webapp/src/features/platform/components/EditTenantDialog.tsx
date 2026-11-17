import { useState, type FormEvent } from 'react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Checkbox } from '../../../components/ui/checkbox'
import { Dialog, DialogBody, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { Input } from '../../../components/ui/input'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { updatePlatformTenant, type PlatformTenant } from '../services/platformService'

interface EditTenantDialogProps {
  tenant: PlatformTenant | undefined
  onClose: () => void
  /** Recarrega a lista (após salvar ou para rever um conflito). */
  onSaved: () => void
}

/** Nome e situação de uma empresa; o identificador público não muda. */
export function EditTenantDialog({ tenant, onClose, onSaved }: EditTenantDialogProps) {
  return (
    <Dialog open={tenant !== undefined} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-w-lg">{tenant && <EditTenantForm key={tenant.id} tenant={tenant} onClose={onClose} onSaved={onSaved} />}</DialogContent>
    </Dialog>
  )
}

function EditTenantForm({ tenant, onClose, onSaved }: { tenant: PlatformTenant; onClose: () => void; onSaved: () => void }) {
  const [name, setName] = useState(tenant.name)
  const [isActive, setIsActive] = useState(tenant.isActive)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const nameError = name.trim() === '' ? 'Informe o nome da empresa.' : null
  const changed = name.trim() !== tenant.name || isActive !== tenant.isActive

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (nameError || !changed || busy) return
    setBusy(true)
    setError(null)
    try {
      await updatePlatformTenant(tenant, { name: name.trim(), isActive })
      onSaved()
      onClose()
    } catch (reason) {
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }

  return (
    <form onSubmit={(event) => void submit(event)} noValidate>
      <DialogHeader>
        <DialogTitle>Editar empresa</DialogTitle>
        <DialogDescription>
          Identificador público <span className="font-mono">{tenant.slug}</span> (não muda: é o link já divulgado).
        </DialogDescription>
      </DialogHeader>
      <DialogBody className="flex flex-col gap-4">
        {error && <ErrorAlert error={error} />}
        <FormField id="tenant-edit-name" label="Nome" required error={nameError}>
          {(control) => <Input {...control} value={name} maxLength={120} autoFocus onChange={(e) => setName(e.target.value)} />}
        </FormField>
        <div className="flex items-start gap-3 rounded-lg border border-line bg-canvas p-3">
          <Checkbox id="tenant-edit-active" size="md" className="mt-0.5" checked={isActive} onCheckedChange={(checked) => setIsActive(checked === true)} />
          <label htmlFor="tenant-edit-active" className="cursor-pointer text-sm text-ink">
            Empresa ativa
            <span className="block text-xs text-muted-foreground">
              Desmarcar bloqueia o acesso de todos os usuários a esta empresa e o Trabalhe Conosco dela. Os dados ficam preservados.
            </span>
          </label>
        </div>
      </DialogBody>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose} disabled={busy}>
          Cancelar
        </Button>
        {error?.status === 409 && (
          <Button
            type="button"
            variant="outline"
            onClick={() => {
              onSaved()
              onClose()
            }}
          >
            Recarregar lista
          </Button>
        )}
        <Button type="submit" variant="primary" disabled={busy || !changed || nameError !== null} aria-busy={busy}>
          {busy ? 'Salvando…' : 'Salvar'}
        </Button>
      </DialogFooter>
    </form>
  )
}
