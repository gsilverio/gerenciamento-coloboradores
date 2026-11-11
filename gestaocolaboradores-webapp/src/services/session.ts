import axios from 'axios'

/** URL base da API. Em desenvolvimento, `/api` é encaminhado pelo proxy do Vite. */
export const apiBaseUrl: string = import.meta.env.VITE_API_BASE_URL ?? '/api/v1'

/** Resposta de login, renovação e troca de senha. O refresh token nunca vem no corpo: fica no cookie HttpOnly. */
export interface AccessTokenResponse {
  accessToken: string
  tokenType: 'Bearer'
  expiresIn: number
}

/*
 * Sessão do navegador. O access token fica só nesta variável de módulo (memória): não vai para
 * localStorage/sessionStorage nem para cookie legível, então um script injetado não o encontra em armazenamento
 * persistente e ele some ao fechar a aba. A renovação usa o cookie HttpOnly, invisível ao JavaScript.
 */
let accessToken: string | null = null
let pendingRefresh: Promise<boolean> | null = null
const expiredListeners = new Set<() => void>()

// Cliente separado do `http` comum para que a renovação não dispare a própria interceptação de 401.
const refreshClient = axios.create({ baseURL: apiBaseUrl, timeout: 15_000, withCredentials: true })

/** Access token atual, ou `null` sem sessão. */
export function getAccessToken(): string | null {
  return accessToken
}

/** Guarda o token recebido do servidor (login, renovação ou troca de senha). */
export function setAccessToken(token: string | null): void {
  accessToken = token
}

/**
 * Renova a sessão pelo cookie de refresh. Chamadas simultâneas compartilham a mesma requisição,
 * evitando várias renovações quando muitas consultas recebem 401 ao mesmo tempo.
 */
export function refreshSession(): Promise<boolean> {
  pendingRefresh ??= refreshClient
    .post<AccessTokenResponse>('/auth/refresh')
    .then((response) => {
      accessToken = response.data.accessToken
      return true
    })
    .catch(() => {
      accessToken = null
      return false
    })
    .finally(() => {
      pendingRefresh = null
    })
  return pendingRefresh
}

/** Encerra a sessão local e avisa os interessados (a guarda de rotas leva ao login). */
export function expireSession(): void {
  accessToken = null
  expiredListeners.forEach((listener) => listener())
}

/** Inscreve um ouvinte para sessão expirada; devolve a função de cancelamento. */
export function onSessionExpired(listener: () => void): () => void {
  expiredListeners.add(listener)
  return () => {
    expiredListeners.delete(listener)
  }
}
