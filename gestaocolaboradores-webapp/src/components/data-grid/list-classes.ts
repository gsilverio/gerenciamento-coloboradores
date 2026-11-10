/**
 * Padrões visuais das listagens, trazidos de EasyDFe/easydfe-webapp/src/helpers/ListagemDFe/dfeListCells.tsx.
 * Cabeçalho cinza, linha de altura fixa e conteúdo que quebra até 2 linhas e corta com reticências.
 */

/** Texto de célula: quebra dentro da coluna e corta com reticências se ainda não couber (até 2 linhas). */
export const LIST_CLAMP_CLASS =
  'min-w-0 max-w-full max-h-[2.5em] overflow-hidden text-ellipsis text-center whitespace-normal break-words [overflow-wrap:anywhere] leading-tight [display:-webkit-box] [-webkit-box-orient:vertical] [-webkit-line-clamp:2]'

/** Cabeçalho das listagens: fundo claro neutro, texto escuro em caixa alta e borda na mesma cor da grade. */
export const LIST_HEADER_ROW_CLASS =
  'h-11 [&>th]:!h-11 [&>th]:!bg-[#F5F7FA] [&>th]:align-middle [&>th]:text-center [&>th]:!text-[#334155] [&>th]:!font-semibold [&>th]:text-xs [&>th]:uppercase [&>th]:tracking-wide [&>th]:!border-b [&>th]:!border-b-[#cbd5e1]'

/**
 * Linha de altura fixa. Sobrescreve o `truncate` (nowrap) do DataGrid nas tds para o conteúdo poder quebrar;
 * o overflow da célula faz o corte. Células com input (edição em linha) não recebem o corte.
 * `data-list-stack` / `data-list-nowrap` liberam blocos empilhados e textos de uma linha.
 */
export const LIST_BODY_ROW_CLASS = [
  'h-[56px] max-h-[56px] bg-white',
  // Grade completa: borda vertical entre colunas e horizontal entre linhas (o kit omite a horizontal com `stripped`).
  '[&>td]:border-e [&>td:last-child]:border-e-0 [&:not(:last-child)>td]:border-b',
  '[&>td]:min-w-0 [&>td]:align-middle [&>td]:overflow-hidden [&>td]:max-h-[56px] [&>td]:text-center',
  '[&>td]:whitespace-normal [&>td]:break-words [&>td]:[overflow-wrap:anywhere]',
  '[&>td:not(:has(input))>:not([data-list-stack])]:max-h-[2.5em]',
  '[&>td:not(:has(input))>:not([data-list-stack])]:overflow-hidden',
  '[&>td:not(:has(input))>:not([data-list-stack])]:text-ellipsis',
  '[&>td:not(:has(input))_*:not([data-list-nowrap])]:whitespace-normal',
  '[&>td:not(:has(input))_*:not([data-list-nowrap])]:break-words',
  '[&>td:not(:has(input))_*:not([data-list-nowrap])]:[overflow-wrap:anywhere]',
].join(' ')
