import { useState, type FormEvent } from 'react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Dialog, DialogBody, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { Input } from '../../../components/ui/input'
import { Textarea } from '../../../components/ui/textarea'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { createRole, updateRole } from '../services/rolesService'
import type { StaffRole } from '../types'

interface RoleFormDialogProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  role?: StaffRole
  onSaved: () => void
}

/** Cadastro e edição de função; no cadastro permite incluir várias em sequência. */
export function RoleFormDialog({ open, onOpenChange, role, onSaved }: RoleFormDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-lg" aria-describedby={undefined}>
        {open && <RoleForm role={role} onClose={() => onOpenChange(false)} onSaved={onSaved} />}
      </DialogContent>
    </Dialog>
  )
}

function RoleForm({ role, onClose, onSaved }: { role?: StaffRole; onClose: () => void; onSaved: () => void }) {
  const [name, setName] = useState(role?.name ?? '')
  const [description, setDescription] = useState(role?.description ?? '')
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const [lastSaved, setLastSaved] = useState<string | null>(null)

  const nameError = touched && name.trim() === '' ? 'Informe o nome da função.' : null

  const save = async (keepOpen: boolean) => {
    setTouched(true)
    if (name.trim() === '' || busy) return
    setBusy(true)
    setError(null)
    try {
      const input = { name: name.trim(), description: description.trim() || null }
      const saved = role ? await updateRole(role.id, input, role.version) : await createRole(input)
      onSaved()
      if (keepOpen) {
        setLastSaved(saved.name)
        setName('')
        setDescription('')
        setTouched(false)
      } else {
        onClose()
      }
    } catch (reason) {
      setLastSaved(null)
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }

  const submit = (event: FormEvent) => {
    event.preventDefault()
    void save(false)
  }

  return (
    <form onSubmit={submit} noValidate>
      <DialogHeader>
        <DialogTitle>{role ? 'Editar função' : 'Nova função'}</DialogTitle>
      </DialogHeader>
      <DialogBody className="flex flex-col gap-4">
        {error && <ErrorAlert error={error} />}
        {lastSaved && (
          <p role="status" className="rounded-md bg-soft px-3 py-2 text-sm text-brand-strong">
            Função "{lastSaved}" salva. Informe a próxima.
          </p>
        )}
        {role && role.staffCount > 0 && (
          <p className="text-sm text-muted-foreground">O novo nome vale para as {role.staffCount} alocação(ões) que já usam esta função.</p>
        )}
        <FormField id="role-name" label="Nome" required error={nameError} hint='Ex.: "Chefe de sala", "Ledor – Inglês".'>
          {(control) => <Input {...control} value={name} maxLength={80} autoFocus onChange={(e) => setName(e.target.value)} />}
        </FormField>
        <FormField id="role-description" label="Descrição">
          {(control) => <Textarea {...control} value={description} maxLength={300} rows={2} onChange={(e) => setDescription(e.target.value)} />}
        </FormField>
      </DialogBody>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose} disabled={busy}>
          {lastSaved ? 'Fechar' : 'Cancelar'}
        </Button>
        {!role && (
          <Button type="button" variant="outline" disabled={busy} onClick={() => void save(true)}>
            Salvar e incluir outra
          </Button>
        )}
        <Button type="submit" variant="primary" disabled={busy}>
          {busy ? 'Salvando…' : 'Salvar'}
        </Button>
      </DialogFooter>
    </form>
  )
}
