/** Erro normalizado a partir de ProblemDetails, falha de rede, timeout ou cancelamento. */
export interface ApiError {
  kind: 'problem' | 'network' | 'timeout' | 'cancelled' | 'unknown'
  status: number | null
  /** Mensagem apresentável à pessoa usuária, em pt-BR. */
  message: string
  /** Erros por campo (ValidationProblemDetails), quando houver. */
  fieldErrors: Record<string, string[]>
  /** Identificador para diagnóstico com o backend. */
  traceId: string | null
}
