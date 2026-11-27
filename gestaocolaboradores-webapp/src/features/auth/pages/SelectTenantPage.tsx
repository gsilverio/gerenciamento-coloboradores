import { Building2, Check, ChevronRight, Loader2, LogOut, ShieldCheck } from 'lucide-react'
import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { Button } from '../../../components/ui/button'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { AuthShell } from '../components/AuthShell'
import { useAuth } from '../hooks/useAuth'
import { tenantRoleLabels } from '../roles'

/** Caminho interno para onde voltar depois da escolha (nunca a própria escolha nem outra origem). */
function returnPath(state: unknown): string {
  const from: unknown = typeof state === 'object' && state !== null && 'from' in state ? state.from : null
  return typeof from === 'string' && from.startsWith('/') && !from.startsWith('//') && !from.startsWith('/select-tenant') ? from : '/events'
}

/**
 * Escolha da empresa da aba: aparece depois do login de quem acessa várias empresas (ou nenhuma) e quando a empresa
 * da aba deixou de estar acessível. Cada aba pode trabalhar em uma empresa diferente.
 */
export function SelectTenantPage() {
  const { state, switchTenant, signOut } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [choosing, setChoosing] = useState<string | null>(null)
  const [error, setError] = useState<ApiError | null>(null)
  if (state.status !== 'authenticated') return null
  const { user } = state

  const choose = async (tenantId: string) => {
    if (choosing) return
    setChoosing(tenantId)
    setError(null)
    try {
      await switchTenant(tenantId)
      navigate(returnPath(location.state), { replace: true })
    } catch (reason) {
      setError(toApiError(reason))
      setChoosing(null)
    }
  }

  const empty = user.tenants.length === 0
  return (
    <AuthShell
      title={empty ? 'Nenhuma empresa disponível' : 'Escolha a empresa'}
      description={
        empty
          ? user.isPlatformAdmin
            ? 'Seu usuário administra a plataforma, mas não tem acesso aos dados de nenhuma empresa.'
            : 'Seu usuário não tem acesso ativo a nenhuma empresa. Fale com o responsável pela sua empresa.'
          : 'Você acessa mais de uma empresa. Cada aba do navegador pode trabalhar em uma delas.'
      }
    >
      <div className="flex flex-col gap-4">
        {error && <ErrorAlert error={error} />}
        {!empty && (
          <ul aria-label="Empresas" className="divide-y divide-line overflow-hidden rounded-lg border border-line">
            {user.tenants.map((tenant) => {
              const active = user.activeTenant?.id === tenant.id
              return (
                <li key={tenant.id}>
                  <button
                    type="button"
                    disabled={choosing !== null}
                    aria-busy={choosing === tenant.id}
                    onClick={() => void choose(tenant.id)}
                    className="flex min-h-14 w-full items-center gap-3 px-4 py-2.5 text-left hover:bg-soft focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-focus disabled:cursor-wait disabled:opacity-70"
                  >
                    <Building2 aria-hidden="true" className="size-5 shrink-0 text-brand" />
                    <span className="min-w-0 flex-1">
                      <span className="block truncate text-sm font-semibold text-ink">{tenant.name}</span>
                      <span className="block text-xs text-muted-foreground">
                        {user.isPlatformAdmin ? 'Acesso da plataforma' : tenantRoleLabels[tenant.role]}
                        {active && ' · empresa atual'}
                      </span>
                    </span>
                    {choosing === tenant.id ? (
                      <Loader2 aria-hidden="true" className="size-4 shrink-0 animate-spin text-muted-foreground motion-reduce:animate-none" />
                    ) : active ? (
                      <Check aria-hidden="true" className="size-4 shrink-0 text-success" />
                    ) : (
                      <ChevronRight aria-hidden="true" className="size-4 shrink-0 text-muted-foreground" />
                    )}
                  </button>
                </li>
              )
            })}
          </ul>
        )}
        {user.isPlatformAdmin && (
          <Button asChild variant="outline" size="lg" className="h-11 gap-2">
            <Link to="/platform/tenants">
              <ShieldCheck aria-hidden="true" className="size-4" /> Administrar empresas (plataforma)
            </Link>
          </Button>
        )}
        <Button type="button" variant="ghost" size="lg" className="h-11 gap-2" onClick={() => void signOut()}>
          <LogOut aria-hidden="true" className="size-4" /> Sair
        </Button>
      </div>
    </AuthShell>
  )
}
