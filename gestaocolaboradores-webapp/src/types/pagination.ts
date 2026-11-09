/** Envelope de listagens paginadas da API (`Page<T>` do backend). */
export interface Page<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  hasPreviousPage: boolean
  hasNextPage: boolean
}

/** Parâmetros de paginação aceitos pela API (`PaginationRequest`). */
export interface PaginationParams {
  page?: number
  pageSize?: number
}
