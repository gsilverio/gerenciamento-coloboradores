import { AlertCircle, ArrowRight, HandHeart, Info, Loader2, LogIn } from 'lucide-react'
import { useRef, useState, type FormEvent } from 'react'
import { Link, Navigate, useLocation } from 'react-router-dom'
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

/** Credenciais recusadas (401) ou excesso de tentativas (429): mensagem do servidor, sem código de suporte. */
function isExpectedRejection(error: ApiError): boolean {
  return error.kind === 'problem' && (error.status === 401 || error.status === 429)
}

/** Login por e-mail e senha. */
export function LoginPage() {
  const { state, signIn } = useAuth()
  const location = useLocation()
  const passwordRef = useRef<HTMLInputElement>(null)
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
      // Limpa a senha e devolve o foco a ela, sem acusar "campo vazio" junto com o erro do servidor.
      setPassword('')
      setTouched(false)
      passwordRef.current?.focus()
    } finally {
      setBusy(false)
    }
  }

  return (
    <AuthShell title="Entrar" description="Acesse com o e-mail e a senha fornecidos pelo responsável pelo sistema.">
      <form onSubmit={(event) => void submit(event)} noValidate className="flex flex-col gap-5">
        {error &&
          (isExpectedRejection(error) ? (
            <div role="alert" className="flex items-start gap-2 rounded-md border border-danger/30 bg-danger/5 px-3 py-2.5 text-sm text-danger">
              <AlertCircle aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
              <p className="font-medium">{error.message}</p>
            </div>
          ) : (
            <ErrorAlert error={error} />
          ))}
        <FormField id="login-email" label="E-mail" required error={emailError}>
          {(control) => (
            <Input
              {...control}
              type="email"
              size="lg"
              autoComplete="username"
              inputMode="email"
              autoCapitalize="none"
              spellCheck={false}
              autoFocus
              maxLength={256}
              placeholder="nome@empresa.com"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
          )}
        </FormField>
        <FormField id="login-password" label="Senha" required error={passwordError}>
          {(control) => (
            <PasswordInput
              {...control}
              ref={passwordRef}
              autoComplete="current-password"
              maxLength={128}
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
          )}
        </FormField>
        <Button type="submit" variant="primary" size="lg" className="h-11 w-full gap-2" disabled={busy} aria-busy={busy}>
          {busy ? (
            <Loader2 aria-hidden="true" className="size-4 animate-spin motion-reduce:animate-none" />
          ) : (
            <LogIn aria-hidden="true" className="size-4" />
          )}
          {busy ? 'Entrando…' : 'Entrar'}
        </Button>
      </form>
      <p className="mt-8 flex items-start gap-2 border-t border-line pt-5 text-xs text-muted-foreground">
        <Info aria-hidden="true" className="mt-0.5 size-3.5 shrink-0" />
        Esqueceu a senha ou precisa de acesso? Fale com o responsável pelo sistema.
      </p>
      <Link
        to="/trabalhe-conosco"
        className="group mt-4 flex min-h-11 items-center gap-3 rounded-lg border border-line bg-canvas px-3 py-2.5 text-sm hover:border-brand/40 hover:bg-soft focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus"
      >
        <HandHeart aria-hidden="true" className="size-5 shrink-0 text-brand" />
        <span className="min-w-0 flex-1">
          <span className="block font-semibold text-ink">Trabalhe conosco</span>
          <span className="block text-xs text-muted-foreground">Quer atuar nos nossos eventos? Faça seu cadastro.</span>
        </span>
        <ArrowRight aria-hidden="true" className="size-4 shrink-0 text-muted-foreground transition-transform group-hover:translate-x-0.5 motion-reduce:transition-none" />
      </Link>
    </AuthShell>
  )
}
