import { LIST_CLAMP_CLASS } from './list-classes'

/** Texto de célula com quebra + corte; o conteúdo completo fica no `title`. */
export function ListTruncatedText({ value, className = 'text-xs text-ink', emptyLabel = '—' }: { value?: string | null; className?: string; emptyLabel?: string }) {
  const text = value?.trim() ?? ''
  return (
    <span className={`${LIST_CLAMP_CLASS} ${className}`} title={text || undefined}>
      {text || emptyLabel}
    </span>
  )
}
