import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { AuthShell } from '../components/AuthShell'
import { PasswordInput } from '../components/PasswordInput'
import { useAuth } from '../hooks/useAuth'

const minimumLength = 12

/**
 * Troca da própria senha: obrigatória no primeiro acesso (senha inicial) e disponível depois pelo menu.
 * As regras finais (senhas comuns, e-mail/nome na senha) são do servidor; aqui só o formato.
 */
export function ChangePasswordPage() {
  const { state, changePassword, signOut } = useAuth()
  const navigate = useNavigate()
  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [confirmation, setConfirmation] = useState('')
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const pending = state.status === 'authenticated' && state.user.mustChangePassword

  const currentError = touched && currentPassword === '' ? 'Informe a senha atual.' : null
  const newError = !touched
    ? null
    : newPassword.length < minimumLength
      ? `Use pelo menos ${minimumLength} caracteres.`
      : newPassword === currentPassword
        ? 'A nova senha deve ser diferente da atual.'
        : null
  const confirmationError = touched && confirmation !== newPassword ? 'As senhas não conferem.' : null

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setTouched(true)
    const invalid = currentPassword === '' || newPassword.length < minimumLength || newPassword === currentPassword || confirmation !== newPassword
    if (invalid || busy) return
    setBusy(true)
    setError(null)
    try {
      await changePassword(currentPassword, newPassword)
      navigate('/', { replace: true })
    } catch (reason) {
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }

  return (
    <AuthShell
      title={pending ? 'Defina sua senha' : 'Trocar senha'}
      description={
        pending
          ? 'No primeiro acesso, troque a senha recebida por uma só sua. As outras sessões abertas serão encerradas.'
          : 'As outras sessões abertas com sua conta serão encerradas.'
      }
    >
      <form onSubmit={(event) => void submit(event)} noValidate className="flex flex-col gap-4">
        {error && <ErrorAlert error={error} />}
        <FormField id="current-password" label={pending ? 'Senha recebida' : 'Senha atual'} required error={currentError}>
          {(control) => (
            <PasswordInput
              {...control}
              autoComplete="current-password"
              autoFocus
              maxLength={128}
              value={currentPassword}
              onChange={(e) => setCurrentPassword(e.target.value)}
            />
          )}
        </FormField>
        <FormField
          id="new-password"
          label="Nova senha"
          required
          error={newError}
          hint={`Mínimo de ${minimumLength} caracteres. Uma frase com várias palavras é fácil de lembrar e difícil de adivinhar.`}
        >
          {(control) => (
            <PasswordInput {...control} autoComplete="new-password" maxLength={128} value={newPassword} onChange={(e) => setNewPassword(e.target.value)} />
          )}
        </FormField>
        <FormField id="confirm-password" label="Confirme a nova senha" required error={confirmationError}>
          {(control) => (
            <PasswordInput {...control} autoComplete="new-password" maxLength={128} value={confirmation} onChange={(e) => setConfirmation(e.target.value)} />
          )}
        </FormField>
        <Button type="submit" variant="primary" size="lg" className="mt-1 h-11 w-full" disabled={busy}>
          {busy ? 'Salvando…' : 'Salvar nova senha'}
        </Button>
        {pending ? (
          <Button type="button" variant="outline" size="lg" className="h-11 w-full" disabled={busy} onClick={() => void signOut()}>
            Sair
          </Button>
        ) : (
          <Link to="/" className="inline-flex min-h-11 items-center justify-center text-sm font-medium text-brand underline">
            Voltar sem alterar
          </Link>
        )}
      </form>
    </AuthShell>
  )
}
