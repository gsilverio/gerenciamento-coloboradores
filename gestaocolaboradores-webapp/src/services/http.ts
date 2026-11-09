import axios, { AxiosError, type AxiosResponse } from 'axios'
import type { ApiError } from '../types/api-error'

/**
 * Cliente HTTP único da aplicação. Em desenvolvimento, `/api` é encaminhado pelo proxy do Vite.
 * Serviços das features usam esta instância; componentes e páginas não chamam axios/fetch diretamente.
 */
export const http = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? '/api/v1',
  timeout: 15_000,
  headers: { Accept: 'application/json' },
})

http.interceptors.response.use(
  (response) => response,
  (error: unknown) => Promise.reject(toApiError(error)),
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
