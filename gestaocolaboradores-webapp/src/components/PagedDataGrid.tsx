import type { ReactNode } from 'react'
import { getCoreRowModel, useReactTable, type ColumnDef } from '@tanstack/react-table'
import { RefreshCw } from 'lucide-react'
import type { ApiError } from '../types/api-error'
import type { Page } from '../types/pagination'
import { DataGrid } from './data-grid/data-grid'
import { DataGridPagination } from './data-grid/data-grid-pagination'
import { DataGridTable } from './data-grid/data-grid-table'
import { ErrorAlert } from './ErrorAlert'
import { Button } from './ui/button'

interface PagedDataGridProps<T extends { id: string }> {
  /** Nome acessível da tabela (ex.: "Colaboradores do evento"). */
  label: string
  /** Substantivo no plural para os contadores (ex.: "colaboradores"). */
  noun: string
  columns: ColumnDef<T>[]
  data: Page<T> | undefined
  loading: boolean
  error: ApiError | undefined
  page: number
  pageSize: number
  onPageChange: (page: number) => void
  onPageSizeChange: (pageSize: number) => void
  onReload: () => void
  emptyMessage: string
  toolbar?: ReactNode
  onRowClick?: (row: T) => void
}

/**
 * DataGrid do Metronic com paginação manual pela API (`Page<T>`).
 * Filtros e ordenação são feitos no servidor; a grade nunca reordena só a página atual.
 */
export function PagedDataGrid<T extends { id: string }>(props: PagedDataGridProps<T>) {
  'use no memo'
  const { data, loading, error, page, pageSize } = props
  const rows = !error ? (data?.items ?? []) : []
  const totalCount = data?.totalCount ?? 0

  const table = useReactTable({
    data: rows,
    columns: props.columns,
    getRowId: (row) => row.id,
    getCoreRowModel: getCoreRowModel(),
    manualPagination: true,
    rowCount: totalCount,
    autoResetPageIndex: false,
    enableSorting: false,
    state: { pagination: { pageIndex: page - 1, pageSize } },
    onPaginationChange: (update) => {
      const next = typeof update === 'function' ? update({ pageIndex: page - 1, pageSize }) : update
      if (next.pageSize !== pageSize) props.onPageSizeChange(next.pageSize)
      else props.onPageChange(next.pageIndex + 1)
    },
  })

  return (
    <section aria-label={props.label} aria-busy={loading} className="rounded-lg border border-line bg-surface">
      <DataGrid
        table={table}
        recordCount={totalCount}
        isLoading={loading && rows.length === 0}
        loadingMode="skeleton"
        emptyMessage={error ? 'Não foi possível carregar os dados.' : props.emptyMessage}
        onRowClick={props.onRowClick}
        tableLayout={{ dense: true, headerBackground: true, headerBorder: true, rowBorder: true, width: 'auto' }}
        tableClassNames={{ headerRow: '[&>th]:border-line [&>th]:bg-canvas', bodyRow: '[&>td]:border-line' }}
      >
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-line px-3 py-2">
          <div className="flex items-center gap-1">
            <Button type="button" variant="ghost" mode="icon" size="icon" className="size-9" disabled={loading} aria-label="Atualizar listagem" onClick={props.onReload}>
              <RefreshCw className={loading ? 'animate-spin' : ''} />
            </Button>
            <span className="text-sm text-muted" role="status" aria-live="polite">
              {loading ? 'Carregando…' : error ? 'Consulta indisponível' : `${totalCount} ${props.noun}`}
            </span>
          </div>
          {props.toolbar && <div className="flex flex-wrap items-center gap-2">{props.toolbar}</div>}
        </div>
        {error && (
          <div className="p-3">
            <ErrorAlert error={error} onRetry={props.onReload} />
          </div>
        )}
        <div className="max-h-[65dvh] overflow-auto" role="region" aria-label={`Tabela: ${props.label}`} tabIndex={0}>
          <DataGridTable />
        </div>
        <fieldset disabled={loading || !!error} className="min-w-0 border-t border-line px-3 py-2">
          <DataGridPagination sizes={[10, 25, 50, 100]} info={totalCount ? `{from}–{to} de {count} ${props.noun}` : `Nenhum registro`} />
        </fieldset>
      </DataGrid>
    </section>
  )
}
