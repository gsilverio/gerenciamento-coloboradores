import type { ApiError } from '../types/api-error'
import { ErrorAlert } from './ErrorAlert'

/** Respostas cuja mensagem a API escreve para a pessoa (validação, não encontrado, conflito, limite de tentativas). */
const userFacingStatuses = [400, 404, 409, 429]

/**
 * Erro nas páginas públicas: só o que ajuda a pessoa a seguir, sem código de rastreio nem detalhe da API. Falhas inesperadas viram
 * uma mensagem genérica (o diagnóstico fica nos logs do servidor).
 */
export function PublicErrorAlert({ error }: { error: ApiError }) {
  const userFacing = error.kind === 'network' || error.kind === 'timeout' || (error.status !== null && userFacingStatuses.includes(error.status))
  const message = userFacing ? error.message : 'Não foi possível concluir agora. Tente novamente em alguns minutos.'
  return <ErrorAlert error={{ ...error, message, traceId: null }} />
}
