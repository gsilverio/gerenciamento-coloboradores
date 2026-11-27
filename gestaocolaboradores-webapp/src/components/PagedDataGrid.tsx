import { useState, type ReactNode } from "react";
import {
  getCoreRowModel,
  useReactTable,
  type ColumnDef,
  type ColumnOrderState,
  type ColumnPinningState,
  type ColumnSizingState,
  type TableMeta,
  type VisibilityState,
} from "@tanstack/react-table";
import { RefreshCw, Search, Settings2 } from "lucide-react";
import type { ApiError } from "../types/api-error";
import type { Page } from "../types/pagination";
import { DataGrid } from "./data-grid/data-grid";
import { DataGridColumnVisibility } from "./data-grid/data-grid-column-visibility-select";
import { DataGridPagination } from "./data-grid/data-grid-pagination";
import { DataGridTable } from "./data-grid/data-grid-table";
import {
  LIST_BODY_ROW_CLASS,
  LIST_HEADER_ROW_CLASS,
} from "./data-grid/list-classes";
import { clearGridLayout } from "./data-grid/grid-layout";
import { ErrorAlert } from "./ErrorAlert";
import { Button } from "./ui/button";
import { Input } from "./ui/input";

interface PagedDataGridProps<T extends { id: string }> {
  /** Nome acessível da tabela (ex.: "Colaboradores do evento"). */
  label: string;
  /** Substantivo no plural para os contadores (ex.: "colaboradores"). */
  noun: string;
  columns: ColumnDef<T>[];
  data: Page<T> | undefined;
  loading: boolean;
  error: ApiError | undefined;
  page: number;
  pageSize: number;
  onPageChange: (page: number) => void;
  onPageSizeChange: (pageSize: number) => void;
  onReload: () => void;
  /** Esconde o "Atualizar" da barra quando a tela já tem o seu. */
  hideReload?: boolean;
  emptyMessage: string;
  /** Ações à esquerda na barra superior da grade (ex.: "Adicionar"). */
  actions?: ReactNode;
  /** Controles à direita, antes do botão "Colunas". */
  toolbar?: ReactNode;
  /** Busca textual da listagem, na barra superior da grade. */
  search?: {
    value: string;
    onChange: (value: string) => void;
    placeholder: string;
  };
  /** Legenda exibida junto aos botões da barra (ex.: cores das linhas). */
  legend?: ReactNode;
  /** Filtros da listagem, em faixa própria logo abaixo da barra (mesmo card da grade). */
  filters?: ReactNode;
  onRowClick?: (row: T) => void;
  /** Classes adicionais por linha (ex.: destaque por situação). */
  rowClassName?: (row: T) => string | undefined;
  /** Contexto para as células (dados que mudam sem recriar as colunas). */
  meta?: TableMeta<T>;
  /** Chave para guardar neste navegador a configuração das colunas (largura, visibilidade, ordem, fixação). */
  storageKey: string;
  /** Ao mudar, descarta a configuração das colunas e volta ao padrão (o chamador limpa o armazenamento). */
  layoutVersion?: number;
  pageSizes?: number[];
}

interface GridLayout {
  columnSizing: ColumnSizingState;
  columnVisibility: VisibilityState;
  columnOrder: ColumnOrderState;
  columnPinning: ColumnPinningState;
}

const emptyLayout: GridLayout = {
  columnSizing: {},
  columnVisibility: {},
  columnOrder: [],
  columnPinning: {},
};

/**
 * Largura máxima ao redimensionar: até o dobro da padrão, entre 240px e 600px.
 * Fica no columnDef para valer no arraste e também para larguras já salvas (o TanStack limita no getSize).
 */
function withMaxSize<T>(column: ColumnDef<T>): ColumnDef<T> {
  if (column.maxSize !== undefined) return column;
  const defaultSize = column.size ?? 150;
  return { ...column, maxSize: Math.max(defaultSize, Math.min(600, Math.max(240, defaultSize * 2))) };
}

function readLayout(key: string): GridLayout {
  try {
    const raw = window.localStorage.getItem(key);
    const parsed: unknown = raw ? JSON.parse(raw) : null;
    return parsed && typeof parsed === "object"
      ? { ...emptyLayout, ...(parsed as Partial<GridLayout>) }
      : emptyLayout;
  } catch {
    return emptyLayout;
  }
}

function writeLayout(key: string, layout: GridLayout) {
  try {
    window.localStorage.setItem(key, JSON.stringify(layout));
  } catch {
    // Armazenamento indisponível (modo privado/bloqueado): mantém só na sessão.
  }
}

/**
 * DataGrid do Metronic na composição usada pelo EasyDFe: barra com busca, contagem, legenda, "Atualizar" e "Colunas",
 * tabela (linhas zebradas de altura fixa, colunas redimensionáveis, fixáveis e móveis) e paginação.
 * Paginação manual pela API (`Page<T>`); filtros e ordenação ficam no servidor.
 */
export function PagedDataGrid<T extends { id: string }>(
  props: PagedDataGridProps<T>,
) {
  "use no memo";
  const { data, loading, error, page, pageSize, storageKey } = props;
  const rows = !error ? (data?.items ?? []) : [];
  const totalCount = data?.totalCount ?? 0;

  const layoutVersion = props.layoutVersion ?? 0;
  const [layoutState, setLayoutState] = useState(() => ({
    version: layoutVersion,
    layout: readLayout(storageKey),
  }));
  if (layoutState.version !== layoutVersion) {
    setLayoutState({ version: layoutVersion, layout: emptyLayout });
  }
  const layout = layoutState.layout;
  const defaultColumnOrder = props.columns
    .map((column) => column.id ?? "")
    .filter(Boolean);
  const updateLayout = <K extends keyof GridLayout>(
    key: K,
    update: GridLayout[K] | ((old: GridLayout[K]) => GridLayout[K]),
  ) => {
    const value =
      typeof update === "function"
        ? (update as (old: GridLayout[K]) => GridLayout[K])(layout[key])
        : update;
    const next = { ...layout, [key]: value };
    setLayoutState({ version: layoutVersion, layout: next });
    writeLayout(storageKey, next);
  };
  const resetLayout = () => {
    clearGridLayout(storageKey);
    setLayoutState({ version: layoutVersion, layout: emptyLayout });
  };
  const defaultSizes = new Map(
    props.columns.map((column) => [column.id ?? "", column.size ?? 150]),
  );
  const isLayoutCustomized =
    Object.entries(layout.columnSizing).some(
      ([id, size]) => defaultSizes.get(id) !== size,
    ) ||
    Object.values(layout.columnVisibility).some((visible) => !visible) ||
    (layout.columnOrder.length > 0 &&
      layout.columnOrder.join("|") !== defaultColumnOrder.join("|")) ||
    (layout.columnPinning.left?.length ?? 0) > 0 ||
    (layout.columnPinning.right?.length ?? 0) > 0;

  const table = useReactTable({
    data: rows,
    columns: props.columns.map(withMaxSize),
    meta: props.meta,
    getRowId: (row) => row.id,
    getCoreRowModel: getCoreRowModel(),
    manualPagination: true,
    rowCount: totalCount,
    autoResetPageIndex: false,
    enableSorting: false,
    columnResizeMode: "onChange",
    state: {
      pagination: { pageIndex: page - 1, pageSize },
      columnSizing: layout.columnSizing,
      columnVisibility: layout.columnVisibility,
      // O "mover coluna" do cabeçalho do EasyDFe precisa da ordem completa; padrão = ordem declarada das colunas.
      columnOrder:
        layout.columnOrder.length > 0 ? layout.columnOrder : defaultColumnOrder,
      columnPinning: layout.columnPinning,
    },
    onColumnSizingChange: (update) => updateLayout("columnSizing", update),
    onColumnVisibilityChange: (update) =>
      updateLayout("columnVisibility", update),
    onColumnOrderChange: (update) => updateLayout("columnOrder", update),
    onColumnPinningChange: (update) => updateLayout("columnPinning", update),
    onPaginationChange: (update) => {
      if (loading) return;
      const next =
        typeof update === "function"
          ? update({ pageIndex: page - 1, pageSize })
          : update;
      if (next.pageSize !== pageSize) props.onPageSizeChange(next.pageSize);
      else props.onPageChange(next.pageIndex + 1);
    },
  });

  return (
    <section
      aria-label={props.label}
      data-tour="grid"
      aria-busy={loading}
      className="overflow-hidden rounded-xl border border-[#cbd5e1] bg-card shadow-xs [&_td]:!border-[#cbd5e1] [&_th]:!border-e-[#cbd5e1]"
    >
      <DataGrid
        table={table}
        recordCount={totalCount}
        isLoading={loading && rows.length === 0}
        loadingMode="skeleton"
        loadingMessage={`Carregando ${props.noun}…`}
        emptyMessage={
          error
            ? "Não foi possível carregar os dados. Atualize a consulta para tentar novamente."
            : props.emptyMessage
        }
        onRowClick={props.onRowClick}
        rowClassName={props.rowClassName}
        tableLayout={{
          dense: true,
          headerBackground: true,
          headerBorder: true,
          rowBorder: true,
          cellBorder: true,
          stripped: true,
          headerSticky: true,
          width: "fixed",
          fitContentWidth: true,
          columnsVisibility: true,
          columnsResizable: true,
          columnsPinnable: true,
          columnsMovable: true,
          columnsDraggable: false,
        }}
        tableClassNames={{
          base: "w-full [&>tbody[aria-hidden]]:hidden",
          headerRow: LIST_HEADER_ROW_CLASS,
          bodyRow: LIST_BODY_ROW_CLASS,
        }}
      >
        <div
          data-tour="grid-toolbar"
          className="flex w-full flex-wrap items-start justify-between gap-3 border-b border-[#cbd5e1] px-4 py-3"
        >
          <div className="flex flex-wrap items-center gap-2">
            {!props.hideReload && (
              <Button
                type="button"
                variant="light"
                size="md"
                onClick={props.onReload}
                disabled={loading}
                aria-label={`Atualizar listagem de ${props.noun}`}
              >
                <RefreshCw className={loading ? "animate-spin" : ""} /> Atualizar
              </Button>
            )}
            {props.actions}
            <span className="sr-only" role="status" aria-live="polite">
              {loading && !data
                ? `Carregando ${props.noun}…`
                : error
                  ? "Consulta indisponível"
                  : `${totalCount} ${props.noun}`}
            </span>
          </div>
          <div className="flex w-full flex-col items-end gap-2 sm:w-auto">
            <div className="flex w-full flex-wrap items-center justify-end gap-2 sm:w-auto">
              {props.toolbar}
              {props.search && (
                <div className="relative min-w-0 flex-1 sm:w-72 sm:flex-none">
                  <Search
                    aria-hidden="true"
                    className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
                  />
                  <Input
                    aria-label={props.search.placeholder}
                    placeholder={props.search.placeholder}
                    className="h-9 pl-9"
                    value={props.search.value}
                    onChange={(e) => props.search?.onChange(e.target.value)}
                  />
                </div>
              )}
              <DataGridColumnVisibility
                table={table}
                onReset={resetLayout}
                canReset={isLayoutCustomized}
                trigger={
                  <Button
                    data-tour="grid-columns"
                    type="button"
                    variant="light"
                    size="md"
                    className="relative"
                    aria-label={
                      isLayoutCustomized
                        ? "Colunas (personalizadas neste navegador)"
                        : "Colunas"
                    }
                    title={
                      isLayoutCustomized
                        ? "Colunas personalizadas. Restaure o padrão por aqui."
                        : undefined
                    }
                  >
                    <Settings2 /> Colunas
                    {isLayoutCustomized && (
                      <span
                        aria-hidden="true"
                        className="absolute -right-1 -top-1 size-2.5 rounded-full border-2 border-white bg-primary"
                      />
                    )}
                  </Button>
                }
              />
            </div>
            {props.legend}
          </div>
        </div>
        {props.filters && <div className="w-full border-b border-[#cbd5e1] bg-canvas px-4 py-3">{props.filters}</div>}
        {error && (
          <div className="p-3">
            <ErrorAlert error={error} onRetry={props.onReload} />
          </div>
        )}
        <div
          className="max-h-[65dvh] w-full min-w-0 overflow-auto [scrollbar-gutter:stable]"
          role="region"
          aria-label={`Tabela: ${props.label}`}
          tabIndex={0}
        >
          <DataGridTable />
        </div>
        <fieldset
          disabled={loading || !!error}
          className="flex min-h-[50px] min-w-0 border-t-2 border-line p-2"
        >
          <DataGridPagination
            sizes={props.pageSizes ?? [20, 50, 100]}
            info={totalCount ? "{from} - {to} de {count}" : `Nenhum registro`}
          />
        </fieldset>
      </DataGrid>
    </section>
  );
}
