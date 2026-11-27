import { useCallback, useEffect, useRef, useState } from 'react'
import { toApiError } from '../services/http'
import type { ApiError } from '../types/api-error'
import type { Page } from '../types/pagination'

export type RemoteState<T> =
  | { status: 'loading'; data: T | undefined; error: undefined }
  | { status: 'success'; data: T; error: undefined }
  | { status: 'error'; data: undefined; error: ApiError }

interface Settled<T> {
  /** Consulta (chave + recarga) que produziu este resultado. */
  requestKey: string
  /** Chave de dados (sem a recarga): dados de outra chave nunca são reaproveitados. */
  key: string
  data?: T
  error?: ApiError
}

/**
 * Consulta remota cancelável: refaz quando `key` muda ou em `reload()`, cancela a anterior
 * e descarta respostas antigas. Em `reload()` mantém o último dado da mesma chave com status `loading`;
 * ao trocar de `dataKey`, não exibe dados da chave anterior.
 *
 * @param key identifica a consulta (inclui tudo que muda o resultado, como a página).
 * @param dataKey identifica dados que podem continuar visíveis enquanto a consulta recarrega (padrão: `key`).
 */
export function useRemote<T>(
  key: string,
  load: (signal: AbortSignal) => Promise<T>,
  dataKey: string = key,
): RemoteState<T> & { reload: () => void } {
  const loadRef = useRef(load)
  const [reloadToken, setReloadToken] = useState(0)
  const [settled, setSettled] = useState<Settled<T> | null>(null)
  const requestKey = `${key}#${reloadToken}`

  useEffect(() => {
    loadRef.current = load
  })

  useEffect(() => {
    const controller = new AbortController()
    loadRef.current(controller.signal).then(
      (data) => {
        if (!controller.signal.aborted) setSettled({ requestKey, key: dataKey, data })
      },
      (reason: unknown) => {
        const error = toApiError(reason)
        if (controller.signal.aborted || error.kind === 'cancelled') return
        setSettled({ requestKey, key: dataKey, error })
      },
    )
    return () => controller.abort()
  }, [requestKey, dataKey])

  const reload = useCallback(() => setReloadToken((token) => token + 1), [])
  const sameKey = settled?.key === dataKey

  if (!settled || settled.requestKey !== requestKey) {
    return { status: 'loading', data: sameKey ? settled?.data : undefined, error: undefined, reload }
  }
  if (settled.error) return { status: 'error', data: undefined, error: settled.error, reload }
  return { status: 'success', data: settled.data as T, error: undefined, reload }
}

/**
 * Listagem paginada pela API. Volta à página 1 quando os filtros (`filterKey`) mudam.
 */
export function usePagedRemote<T>(
  filterKey: string,
  load: (pagination: { page: number; pageSize: number }, signal: AbortSignal) => Promise<Page<T>>,
  initialPageSize = 25,
  /** Muda para forçar nova consulta da mesma página, mantendo os dados visíveis (ex.: "Atualizar" da tela). */
  refreshToken = 0,
) {
  const [paging, setPaging] = useState({ filterKey, page: 1, pageSize: initialPageSize })
  if (paging.filterKey !== filterKey) {
    setPaging({ filterKey, page: 1, pageSize: paging.pageSize })
  }
  const { page, pageSize } = paging
  // Entre páginas do mesmo filtro, a página anterior continua visível (marcada como carregando) durante a troca.
  const remote = useRemote(`${filterKey}|${pageSize}|${page}|${refreshToken}`, (signal) => load({ page, pageSize }, signal), `${filterKey}|${pageSize}`)

  return {
    ...remote,
    page,
    pageSize,
    setPage: (next: number) => setPaging((current) => ({ ...current, page: next })),
    setPageSize: (next: number) => setPaging((current) => ({ ...current, page: 1, pageSize: next })),
  }
}
