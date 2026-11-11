import { http } from '../../../services/http'
import { refreshSession, setAccessToken, type AccessTokenResponse } from '../../../services/session'
import type { CurrentUser } from '../types'

export async function login(email: string, password: string): Promise<void> {
  const response = await http.post<AccessTokenResponse>('/auth/login', { email, password }, { skipAuthRefresh: true })
  setAccessToken(response.data.accessToken)
}

export async function changePassword(currentPassword: string, newPassword: string): Promise<void> {
  const response = await http.post<AccessTokenResponse>('/auth/change-password', { currentPassword, newPassword })
  setAccessToken(response.data.accessToken)
}

/** Encerra a sessão no servidor (revoga os refresh tokens) e descarta o token local mesmo se a chamada falhar. */
export async function logout(): Promise<void> {
  try {
    await http.post('/auth/logout', null, { skipAuthRefresh: true })
  } finally {
    setAccessToken(null)
  }
}

export async function getCurrentUser(signal?: AbortSignal): Promise<CurrentUser> {
  return (await http.get<CurrentUser>('/auth/me', { signal })).data
}

/** Recupera a sessão ao abrir a aplicação a partir do cookie de refresh; `false` sem sessão válida. */
export function restoreSession(): Promise<boolean> {
  return refreshSession()
}
