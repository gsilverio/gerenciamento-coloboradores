import { useState, type FormEvent } from 'react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Dialog, DialogBody, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { PasswordInput } from '../../auth/components/PasswordInput'

const minimumPasswordLength = 12

/** Pessoa cuja senha será redefinida. */
export interface PasswordResetTarget {
  id: string
  displayName: string
  email: string
}

interface ResetPasswordDialogProps {
  member: PasswordResetTarget | undefined
  /** Grava a senha provisória (gestão da empresa ou plataforma). */
  onSubmit: (temporaryPassword: string) => Promise<void>
  onClose: () => void
  onSaved: () => void
}

/**
 * Senha provisória (sem e-mail de recuperação): entregue por fora e trocada no próximo acesso. Na gestão da empresa,
 * a API recusa (403) quem também acessa outra empresa; nesse caso o administrador da plataforma redefine.
 */
export function ResetPasswordDialog({ member, onSubmit, onClose, onSaved }: ResetPasswordDialogProps) {
  return (
    <Dialog open={member !== undefined} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-w-lg">
        {member && <ResetPasswordForm key={member.id} member={member} onSubmit={onSubmit} onClose={onClose} onSaved={onSaved} />}
      </DialogContent>
    </Dialog>
  )
}

function ResetPasswordForm({ member, onSubmit, onClose, onSaved }: Omit<ResetPasswordDialogProps, 'member'> & { member: PasswordResetTarget }) {
  const [password, setPassword] = useState('')
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const [done, setDone] = useState(false)
  const passwordError = touched && password.length < minimumPasswordLength ? `Use pelo menos ${minimumPasswordLength} caracteres.` : null

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setTouched(true)
    if (password.length < minimumPasswordLength || busy) return
    setBusy(true)
    setError(null)
    try {
      await onSubmit(password)
      setDone(true)
      onSaved()
    } catch (reason) {
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }

  if (done) {
    return (
      <>
        <DialogHeader>
          <DialogTitle>Senha redefinida</DialogTitle>
        </DialogHeader>
        <DialogBody>
          <p role="status" className="text-sm text-ink">
            Entregue a senha provisória a {member.displayName}. No próximo acesso a pessoa vai precisar trocá-la; as sessões abertas dela foram
            encerradas.
          </p>
        </DialogBody>
        <DialogFooter>
          <Button type="button" variant="primary" onClick={onClose} autoFocus>
            Fechar
          </Button>
        </DialogFooter>
      </>
    )
  }

  return (
    <form onSubmit={(event) => void submit(event)} noValidate>
      <DialogHeader>
        <DialogTitle>Redefinir senha</DialogTitle>
        <DialogDescription>
          {member.displayName} ({member.email}) recebe uma senha provisória, troca no próximo acesso e tem as sessões abertas encerradas.
        </DialogDescription>
      </DialogHeader>
      <DialogBody className="flex flex-col gap-4">
        {error && <ErrorAlert error={error} />}
        <FormField id="member-reset-password" label="Senha provisória" required error={passwordError} hint="Mínimo de 12 caracteres; evite senhas comuns.">
          {(control) => (
            <PasswordInput {...control} value={password} maxLength={128} autoComplete="new-password" autoFocus onChange={(e) => setPassword(e.target.value)} />
          )}
        </FormField>
      </DialogBody>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose} disabled={busy}>
          Cancelar
        </Button>
        <Button type="submit" variant="primary" disabled={busy} aria-busy={busy}>
          {busy ? 'Redefinindo…' : 'Redefinir senha'}
        </Button>
      </DialogFooter>
    </form>
  )
}
