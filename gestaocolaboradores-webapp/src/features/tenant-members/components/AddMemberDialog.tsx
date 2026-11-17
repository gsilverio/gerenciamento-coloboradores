import { Info } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Dialog, DialogBody, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { Input } from '../../../components/ui/input'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { PasswordInput } from '../../auth/components/PasswordInput'
import { tenantRoleDescriptions, tenantRoleLabels } from '../../auth/roles'
import type { TenantRole } from '../../auth/types'
import type { NewMemberInput } from '../types'

const minimumPasswordLength = 12

interface AddMemberDialogProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  /** Empresa em que o usuário entra (exibida no texto). */
  tenantName: string
  /** Papéis que quem inclui pode conceder (o servidor confere de novo). */
  allowedRoles: TenantRole[]
  onSubmit: (input: NewMemberInput) => Promise<void>
  onSaved: () => void
}

/**
 * Inclusão de usuário em uma empresa, usada na gestão da empresa ativa e na plataforma. A senha inicial é entregue
 * à pessoa por fora e trocada no primeiro acesso; e-mail que já acessa outra empresa só ganha o vínculo.
 */
export function AddMemberDialog({ open, onOpenChange, ...props }: AddMemberDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-lg">{open && <AddMemberForm {...props} onClose={() => onOpenChange(false)} />}</DialogContent>
    </Dialog>
  )
}

function AddMemberForm({ tenantName, allowedRoles, onSubmit, onSaved, onClose }: Omit<AddMemberDialogProps, 'open' | 'onOpenChange'> & { onClose: () => void }) {
  const [email, setEmail] = useState('')
  const [displayName, setDisplayName] = useState('')
  const [password, setPassword] = useState('')
  const [role, setRole] = useState<TenantRole>(allowedRoles[0] ?? 'Member')
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)

  const errors = {
    email: /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim()) ? null : 'Informe um e-mail válido.',
    displayName: displayName.trim() === '' ? 'Informe o nome.' : null,
    password: password.length < minimumPasswordLength ? `Use pelo menos ${minimumPasswordLength} caracteres.` : null,
  }
  const shown = (field: keyof typeof errors) => (touched ? errors[field] : null)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setTouched(true)
    if (Object.values(errors).some((value) => value !== null) || busy) return
    setBusy(true)
    setError(null)
    try {
      await onSubmit({ email: email.trim(), displayName: displayName.trim(), initialPassword: password, role })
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
        <DialogTitle>Incluir usuário</DialogTitle>
        <DialogDescription>Acesso a {tenantName}. Entregue a senha inicial à pessoa: ela será trocada no primeiro acesso.</DialogDescription>
      </DialogHeader>
      <DialogBody className="flex flex-col gap-4">
        {error && <ErrorAlert error={error} />}
        <FormField id="member-email" label="E-mail" required error={shown('email')}>
          {(control) => <Input {...control} type="email" value={email} maxLength={256} autoComplete="off" autoFocus onChange={(e) => setEmail(e.target.value)} />}
        </FormField>
        <FormField id="member-name" label="Nome" required error={shown('displayName')}>
          {(control) => <Input {...control} value={displayName} maxLength={120} autoComplete="off" onChange={(e) => setDisplayName(e.target.value)} />}
        </FormField>
        <FormField id="member-password" label="Senha inicial" required error={shown('password')} hint="Mínimo de 12 caracteres; evite senhas comuns.">
          {(control) => <PasswordInput {...control} value={password} maxLength={128} autoComplete="new-password" onChange={(e) => setPassword(e.target.value)} />}
        </FormField>
        <FormField id="member-role" label="Papel" required hint={tenantRoleDescriptions[role]}>
          {(control) => (
            <Select value={role} onValueChange={(value) => setRole((current) => allowedRoles.find((option) => option === value) ?? current)} disabled={allowedRoles.length < 2}>
              <SelectTrigger {...control}>
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {allowedRoles.map((option) => (
                  <SelectItem key={option} value={option}>
                    {tenantRoleLabels[option]}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          )}
        </FormField>
        <p className="flex items-start gap-2 rounded-md bg-soft px-3 py-2 text-xs text-brand-strong">
          <Info aria-hidden="true" className="mt-0.5 size-3.5 shrink-0" />
          Se o e-mail já acessa outra empresa, a pessoa continua entrando com a senha que já usa e o nome atual é mantido.
        </p>
      </DialogBody>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose} disabled={busy}>
          Cancelar
        </Button>
        <Button type="submit" variant="primary" disabled={busy} aria-busy={busy}>
          {busy ? 'Incluindo…' : 'Incluir'}
        </Button>
      </DialogFooter>
    </form>
  )
}
