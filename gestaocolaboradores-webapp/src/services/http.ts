import axios, { AxiosError, type AxiosResponse } from 'axios'
import type { ApiError } from '../types/api-error'
import { apiBaseUrl, expireSession, getAccessToken, refreshSession } from './session'

declare module 'axios' {
  interface AxiosRequestConfig {
    /** Não tentar renovar a sessão em 401 (login, logout e a própria renovação). */
    skipAuthRefresh?: boolean
    /** Marca a repetição feita após renovar, para nunca repetir duas vezes. */
    authRetried?: boolean
  }
}

/**
 * Cliente HTTP único da aplicação. Em desenvolvimento, `/api` é encaminhado pelo proxy do Vite.
 * Serviços das features usam esta instância; componentes e páginas não chamam axios/fetch diretamente.
 * Anexa o access token em memória e, em 401, renova a sessão uma vez e repete a requisição.
 */
export const http = axios.create({
  baseURL: apiBaseUrl,
  timeout: 15_000,
  withCredentials: true,
  headers: { Accept: 'application/json' },
})

http.interceptors.request.use((config) => {
  const token = getAccessToken()
  if (token) config.headers.set('Authorization', `Bearer ${token}`)
  return config
})

http.interceptors.response.use(
  (response) => response,
  async (error: unknown) => {
    const config = error instanceof AxiosError ? error.config : undefined
    if (error instanceof AxiosError && error.response?.status === 401 && config && !config.skipAuthRefresh && !config.authRetried) {
      if (await refreshSession()) return http.request({ ...config, authRetried: true })
      expireSession()
    }
    return Promise.reject(toApiError(error))
  },
)

const fallbackMessages: Record<ApiError['kind'], string> = {
  problem: 'Não foi possível concluir a operação.',
  network: 'Não foi possível conectar ao servidor. Verifique sua conexão e tente novamente.',
  timeout: 'O servidor demorou para responder. Tente novamente.',
  cancelled: 'Operação cancelada.',
  unknown: 'Ocorreu um erro inesperado.',
}

/** Indica se o valor já é um {@link ApiError} normalizado. */
export function isApiError(value: unknown): value is ApiError {
  return typeof value === 'object' && value !== null && 'kind' in value && 'fieldErrors' in value
}

/** Normaliza qualquer falha em {@link ApiError}, tratando o payload como desconhecido até conferir o formato. */
export function toApiError(error: unknown): ApiError {
  if (isApiError(error)) return error
  if (axios.isCancel(error)) return build('cancelled', null)
  if (!(error instanceof AxiosError)) return build('unknown', null)
  if (error.code === AxiosError.ECONNABORTED || error.code === AxiosError.ETIMEDOUT) return build('timeout', null)
  if (!error.response) return build('network', null)
  return fromResponse(error.response)
}

function fromResponse(response: AxiosResponse<unknown>): ApiError {
  const body = isRecord(response.data) ? response.data : {}
  const traceId = readString(body.traceId) ?? readHeader(response, 'x-trace-id')
  const message = readString(body.detail) ?? readString(body.title) ?? fallbackMessages.problem
  const apiError: ApiError = {
    ...build('problem', response.status, traceId),
    message,
    fieldErrors: readFieldErrors(body.errors),
  }
  if (response.status >= 500) {
    console.error('Falha na API', { status: response.status, traceId })
  }
  return apiError
}

function build(kind: ApiError['kind'], status: number | null, traceId: string | null = null): ApiError {
  return { kind, status, message: fallbackMessages[kind], fieldErrors: {}, traceId }
}

function readFieldErrors(value: unknown): Record<string, string[]> {
  if (!isRecord(value)) return {}
  const result: Record<string, string[]> = {}
  for (const [field, messages] of Object.entries(value)) {
    if (Array.isArray(messages)) {
      result[field] = messages.filter((message): message is string => typeof message === 'string')
    }
  }
  return result
}

function readHeader(response: AxiosResponse<unknown>, name: string): string | null {
  const value: unknown = response.headers[name]
  return typeof value === 'string' ? value : null
}

function readString(value: unknown): string | null {
  return typeof value === 'string' && value.length > 0 ? value : null
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}
