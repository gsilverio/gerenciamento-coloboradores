import { Loader2 } from 'lucide-react'
import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '../hooks/useAuth'
import type { TenantRole } from '../types'

/** Rota para onde o login (ou a escolha de empresa) devolve a pessoa (apenas caminhos internos). */
export interface LoginRedirectState {
  from?: string
}

interface RequireAuthProps {
  /** Permite a rota com a troca da senha inicial pendente. */
  allowPendingPasswordChange?: boolean
  /** Exige empresa ativa (padrão); sem ela, leva à escolha de empresa. */
  requireTenant?: boolean
  /** Papéis aceitos na empresa ativa; os demais voltam ao início. */
  roles?: TenantRole[]
  /** Exige administrador da plataforma. */
  requirePlatformAdmin?: boolean
}

/**
 * Guarda das rotas internas: aguarda a recuperação da sessão, leva ao login sem sessão, à troca de senha enquanto a
 * senha inicial estiver pendente e à escolha de empresa quando a rota exige empresa ativa. Papéis e plataforma só
 * orientam a navegação: a proteção real está na API, que confere vínculo e papel a cada requisição.
 */
export function RequireAuth({ allowPendingPasswordChange = false, requireTenant = true, roles, requirePlatformAdmin = false }: RequireAuthProps) {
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
  const redirect: LoginRedirectState = { from: `${location.pathname}${location.search}` }
  if (state.status === 'anonymous') return <Navigate to="/login" replace state={redirect} />

  const { user } = state
  if (user.mustChangePassword && !allowPendingPasswordChange) return <Navigate to="/change-password" replace />
  if (requirePlatformAdmin && !user.isPlatformAdmin) return <Navigate to="/" replace />
  if (requireTenant && !user.activeTenant) {
    // Administrador só da plataforma (sem empresa) não tem o que escolher: vai para a administração de empresas.
    if (user.isPlatformAdmin && user.tenants.length === 0) return <Navigate to="/platform/tenants" replace />
    return <Navigate to="/select-tenant" replace state={redirect} />
  }
  if (roles && (!user.activeTenant || !roles.includes(user.activeTenant.role))) return <Navigate to="/" replace />
  return <Outlet />
}
