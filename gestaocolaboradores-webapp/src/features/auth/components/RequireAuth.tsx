import { Loader2 } from 'lucide-react'
import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '../hooks/useAuth'

/** Rota para onde o login devolve a pessoa (apenas caminhos internos). */
export interface LoginRedirectState {
  from?: string
}

/**
 * Guarda das rotas internas: aguarda a recuperação da sessão, leva ao login sem sessão e à troca de senha
 * enquanto a senha inicial estiver pendente. A proteção real está na API; esta guarda só orienta a navegação.
 */
export function RequireAuth({ allowPendingPasswordChange = false }: { allowPendingPasswordChange?: boolean }) {
  const { state } = useAuth()
  const location = useLocation()

  if (state.status === 'loading') {
    return (
      <div role="status" className="flex min-h-dvh items-center justify-center gap-2 text-sm text-muted-foreground">
        <Loader2 aria-hidden="true" className="size-4 animate-spin motion-reduce:animate-none" />
        Carregando sessão…
      </div>
    )
  }
  if (state.status === 'anonymous') {
    const redirect: LoginRedirectState = { from: `${location.pathname}${location.search}` }
    return <Navigate to="/login" replace state={redirect} />
  }
  if (state.user.mustChangePassword && !allowPendingPasswordChange) return <Navigate to="/change-password" replace />
  return <Outlet />
}
