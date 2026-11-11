import { useState, type FormEvent } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Input } from '../../../components/ui/input'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { AuthShell } from '../components/AuthShell'
import { PasswordInput } from '../components/PasswordInput'
import { useAuth } from '../hooks/useAuth'

/** Lê o `LoginRedirectState` deixado pela guarda e aceita só caminhos internos para o retorno pós-login (evita redirecionamento para outro site). */
function safeRedirect(state: unknown): string {
  const from = typeof state === 'object' && state !== null && 'from' in state ? state.from : null
  return typeof from === 'string' && from.startsWith('/') && !from.startsWith('//') && from !== '/login' ? from : '/'
}

/** Login por e-mail e senha. */
export function LoginPage() {
  const { state, signIn } = useAuth()
  const location = useLocation()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const redirectTo = safeRedirect(location.state)

  if (state.status === 'authenticated') return <Navigate to={redirectTo} replace />

  const emailError = touched && email.trim() === '' ? 'Informe o e-mail.' : null
  const passwordError = touched && password === '' ? 'Informe a senha.' : null

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setTouched(true)
    if (email.trim() === '' || password === '' || busy) return
    setBusy(true)
    setError(null)
    try {
      // Com a sessão autenticada, o próprio componente redireciona (ver o Navigate acima).
      await signIn(email.trim(), password)
    } catch (reason) {
      setError(toApiError(reason))
      // Limpa a senha para nova tentativa sem acusar "campo vazio" junto com o erro do servidor.
      setPassword('')
      setTouched(false)
    } finally {
      setBusy(false)
    }
  }

  return (
    <AuthShell title="Entrar" description="Use o e-mail e a senha fornecidos pelo responsável pelo sistema.">
      <form onSubmit={(event) => void submit(event)} noValidate className="flex flex-col gap-4">
        {error && <ErrorAlert error={error} />}
        <FormField id="login-email" label="E-mail" required error={emailError}>
          {(control) => (
            <Input
              {...control}
              type="email"
              size="lg"
              autoComplete="username"
              inputMode="email"
              autoFocus
              maxLength={256}
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
          )}
        </FormField>
        <FormField id="login-password" label="Senha" required error={passwordError}>
          {(control) => (
            <PasswordInput {...control} autoComplete="current-password" maxLength={128} value={password} onChange={(e) => setPassword(e.target.value)} />
          )}
        </FormField>
        <Button type="submit" variant="primary" size="lg" className="mt-1 h-11 w-full" disabled={busy}>
          {busy ? 'Entrando…' : 'Entrar'}
        </Button>
        <p className="text-xs text-muted-foreground">Esqueceu a senha ou precisa de acesso? Fale com o responsável pelo sistema.</p>
      </form>
    </AuthShell>
  )
}
