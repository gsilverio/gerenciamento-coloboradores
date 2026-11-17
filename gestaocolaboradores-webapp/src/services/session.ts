import axios from 'axios'

/** URL base da API. Em desenvolvimento, `/api` é encaminhado pelo proxy do Vite. */
export const apiBaseUrl: string = import.meta.env.VITE_API_BASE_URL ?? '/api/v1'

/** Resposta de login, renovação, troca de senha e troca de empresa. O refresh token nunca vem no corpo: fica no cookie HttpOnly. */
export interface AccessTokenResponse {
  accessToken: string
  tokenType: 'Bearer'
  expiresIn: number
  /** Empresa ativa da sessão; `null` quando é preciso escolher uma. */
  tenantId: string | null
  tenantRole: 'Owner' | 'Admin' | 'Member' | null
}

/*
 * Sessão do navegador. O access token fica só nesta variável de módulo (memória): não vai para
 * localStorage/sessionStorage nem para cookie legível, então um script injetado não o encontra em armazenamento
 * persistente e ele some ao fechar a aba. A renovação usa o cookie HttpOnly, invisível ao JavaScript.
 */
let accessToken: string | null = null
let pendingRefresh: Promise<boolean> | null = null
const expiredListeners = new Set<() => void>()

/*
 * Empresa ativa desta aba. Abas compartilham o cookie de refresh, então cada uma envia na renovação a empresa que está
 * usando (senão uma aba trocaria a empresa da outra). Só o id fica no sessionStorage (por aba, some ao fechar): não é
 * segredo e permite recarregar a página sem escolher a empresa de novo. O servidor confere o vínculo a cada renovação.
 */
const tenantStorageKey = 'gestao-colaboradores:tenant'

function readStoredTenant(): string | null {
  try {
    return sessionStorage.getItem(tenantStorageKey)
  } catch {
    return null
  }
}

let tenantId: string | null = readStoredTenant()

function storeTenant(value: string | null): void {
  tenantId = value
  try {
    if (value) sessionStorage.setItem(tenantStorageKey, value)
    else sessionStorage.removeItem(tenantStorageKey)
  } catch {
    // Sem armazenamento (modo privado restrito): a empresa vale só enquanto a página estiver aberta.
  }
}

// Cliente separado do `http` comum para que a renovação não dispare a própria interceptação de 401.
const refreshClient = axios.create({ baseURL: apiBaseUrl, timeout: 15_000, withCredentials: true })

/** Access token atual, ou `null` sem sessão. */
export function getAccessToken(): string | null {
  return accessToken
}

/** Empresa ativa desta aba, ou `null` sem empresa escolhida. */
export function getTenantId(): string | null {
  return tenantId
}

/** Guarda token e empresa recebidos do servidor (login, renovação, troca de senha ou de empresa). */
export function setSession(response: AccessTokenResponse): void {
  accessToken = response.accessToken
  storeTenant(response.tenantId)
}

/** Descarta a sessão local (saída). */
export function clearSession(): void {
  accessToken = null
  storeTenant(null)
}

/**
 * Renova a sessão pelo cookie de refresh, pedindo a empresa desta aba. Sem acesso a ela, o servidor devolve a sessão
 * sem empresa (a guarda de rotas leva à escolha). Chamadas simultâneas compartilham a mesma requisição,
 * evitando várias renovações quando muitas consultas recebem 401 ao mesmo tempo.
 */
export function refreshSession(): Promise<boolean> {
  pendingRefresh ??= refreshClient
    .post<AccessTokenResponse>('/auth/refresh', { tenantId })
    .then((response) => {
      setSession(response.data)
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
