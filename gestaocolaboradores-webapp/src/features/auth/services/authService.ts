import { http } from '../../../services/http'
import { clearSession, getTenantId, refreshSession, setSession, type AccessTokenResponse } from '../../../services/session'
import type { CurrentUser, Tutorial } from '../types'

/**
 * Entra e, quando o servidor não escolhe a empresa (acesso a várias), tenta voltar à empresa que esta aba usava;
 * sem acesso a ela, a sessão segue sem empresa e a guarda leva à escolha.
 */
export async function login(email: string, password: string): Promise<void> {
  const previousTenant = getTenantId()
  const response = await http.post<AccessTokenResponse>('/auth/login', { email, password }, { skipAuthRefresh: true })
  setSession(response.data)
  if (response.data.tenantId === null && previousTenant) {
    try {
      await switchTenant(previousTenant)
    } catch {
      // Sem acesso à empresa anterior: a pessoa escolhe na tela de seleção.
    }
  }
}

export async function changePassword(currentPassword: string, newPassword: string): Promise<void> {
  const response = await http.post<AccessTokenResponse>('/auth/change-password', { currentPassword, newPassword })
  setSession(response.data)
}

/** Troca a empresa ativa desta aba (o servidor confere o vínculo e emite tokens novos). */
export async function switchTenant(tenantId: string): Promise<void> {
  const response = await http.post<AccessTokenResponse>('/auth/switch-tenant', { tenantId })
  setSession(response.data)
}

/** Encerra a sessão no servidor (revoga os refresh tokens) e descarta a sessão local mesmo se a chamada falhar. */
export async function logout(): Promise<void> {
  try {
    await http.post('/auth/logout', null, { skipAuthRefresh: true })
  } finally {
    clearSession()
  }
}

export async function getCurrentUser(signal?: AbortSignal): Promise<CurrentUser> {
  return (await http.get<CurrentUser>('/auth/me', { signal })).data
}

/** Registra que o usuário concluiu ou dispensou o tutorial. */
export async function completeTutorial(tutorial: Tutorial): Promise<void> {
  await http.put(`/auth/me/tutorials/${tutorial}`)
}

/** Recupera a sessão ao abrir a aplicação a partir do cookie de refresh; `false` sem sessão válida. */
export function restoreSession(): Promise<boolean> {
  return refreshSession()
}
