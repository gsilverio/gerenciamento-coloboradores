import { useId, useRef, useState, type KeyboardEvent, type ReactNode } from 'react'
import { Popover } from 'radix-ui'

/** Classes estáticas (o Tailwind não detecta classes montadas dinamicamente). */
const lineClamp = { 2: 'line-clamp-2', 3: 'line-clamp-3', 4: 'line-clamp-4' } as const

interface EditableCellProps {
  /** Nome acessível do campo, ex.: "Nome de Maria". */
  label: string
  /** Valor exibido e usado como rascunho inicial (texto já formatado para edição). */
  value: string
  /** Conteúdo exibido fora da edição (padrão: o próprio valor ou "—"). */
  display?: ReactNode
  disabled?: boolean
  maxLength?: number
  inputMode?: 'text' | 'numeric'
  placeholder?: string
  /** Exibe até N linhas com quebra e reticências; sem isso, uma linha com reticências. */
  lines?: 2 | 3 | 4
  /** Sugestões enquanto digita (campo de uma linha); o texto continua livre. */
  suggestions?: string[]
  /** Texto longo: edição em textarea num painel discreto sob a célula (Ctrl+Enter salva, Esc cancela). */
  multiline?: boolean
  /** Máscara aplicada enquanto digita. */
  mask?: (value: string) => string
  /** Validação local antes de enviar; retorna a mensagem de erro ou null. */
  validate?: (value: string) => string | null
  /** Salva o novo valor; retorna a mensagem de erro (mantém a edição aberta) ou null em caso de sucesso. */
  onSave: (value: string) => Promise<string | null>
}

/**
 * Célula editável na própria grade.
 * Abre com duplo clique, Enter ou F2 (teclado) e toque simples em telas de toque.
 * Campo de uma linha: Enter ou sair salva, Esc cancela. Multilinha: Ctrl+Enter ou clicar fora salva, Esc cancela.
 * Salvamento otimista: fecha na hora; se a API recusar, reabre com o texto digitado e a mensagem.
 */
export function EditableCell(props: EditableCellProps) {
  const { label, value, display, disabled, maxLength, inputMode, placeholder, lines, multiline, suggestions, mask, validate, onSave } = props
  const suggestionsId = useId()
  const [editing, setEditing] = useState(false)
  const [draft, setDraft] = useState(value)
  const [error, setError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)
  // Evita salvar duas vezes (Enter seguido do blur causado pelo fechamento do campo).
  const settling = useRef(false)
  // Último valor recusado pela API: sair do campo sem alterá-lo cancela em vez de reenviar.
  const rejected = useRef<string | null>(null)

  const open = () => {
    if (disabled) return
    setDraft(value)
    setError(null)
    settling.current = false
    rejected.current = null
    setEditing(true)
  }

  const cancel = () => {
    settling.current = true
    setEditing(false)
    setError(null)
  }

  const commit = async (fromBlur = false) => {
    if (settling.current) return
    const next = draft.trim()
    if (next === value.trim() || (fromBlur && next === rejected.current)) {
      cancel()
      return
    }
    const localError = validate?.(next) ?? null
    if (localError) {
      setError(localError)
      return
    }
    settling.current = true
    setEditing(false)
    setSaving(true)
    const saveError = await onSave(next)
    setSaving(false)
    if (saveError) {
      settling.current = false
      rejected.current = next
      setDraft(next)
      setError(saveError)
      setEditing(true)
    }
  }

  const errorId = `${label.replace(/\W+/g, '-')}-error`
  const changeDraft = (text: string) => {
    setDraft(mask ? mask(text) : text)
    setError(null)
  }

  const displayElement = (
    <div
      role="button"
      tabIndex={disabled ? -1 : 0}
      aria-label={`${label}: ${value || 'vazio'}. Pressione Enter para editar`}
      aria-disabled={disabled}
      aria-busy={saving}
      title={value ? `${value}\n\nDuplo clique para editar` : 'Duplo clique para editar'}
      // A célula controla o próprio corte; as regras de corte das linhas da listagem não se aplicam a ela.
      data-list-stack=""
      data-list-nowrap={lines ? undefined : ''}
      onDoubleClick={open}
      onClick={(event) => {
        // Telas de toque não têm duplo clique confiável: um toque já abre a edição.
        if (window.matchMedia('(pointer: coarse)').matches) open()
        event.stopPropagation()
      }}
      onKeyDown={(event) => {
        if (!editing && (event.key === 'Enter' || event.key === 'F2')) {
          event.preventDefault()
          event.stopPropagation()
          open()
        }
      }}
      className={`-mx-1.5 cursor-text rounded px-1.5 py-1 text-center outline-none hover:bg-black/5 focus-visible:ring-2 focus-visible:ring-focus ${
        lines ? `${lineClamp[lines]} whitespace-normal break-words ${multiline ? 'text-xs leading-snug' : 'leading-tight'}` : 'truncate'
      } ${saving ? 'text-muted-foreground' : ''} ${editing && multiline ? 'bg-primary/5 ring-1 ring-primary/30' : ''}`}
    >
      {display ?? (value || <span className="text-muted-foreground">—</span>)}
    </div>
  )

  if (multiline) {
    const onTextareaKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
      event.stopPropagation()
      if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) {
        event.preventDefault()
        void commit()
      }
    }
    return (
      <Popover.Root open={editing}>
        <Popover.Anchor asChild>{displayElement}</Popover.Anchor>
        <Popover.Portal>
          <Popover.Content
            side="bottom"
            align="center"
            sideOffset={4}
            collisionPadding={12}
            onOpenAutoFocus={(event) => event.preventDefault()}
            onEscapeKeyDown={(event) => {
              event.preventDefault()
              cancel()
            }}
            onInteractOutside={() => void commit(true)}
            className="z-50 w-80 rounded-lg border border-line bg-white p-2 shadow-lg outline-none"
          >
            <textarea
              autoFocus
              onFocus={(e) => e.currentTarget.setSelectionRange(e.currentTarget.value.length, e.currentTarget.value.length)}
              aria-label={label}
              aria-invalid={!!error}
              aria-describedby={error ? errorId : undefined}
              value={draft}
              maxLength={maxLength}
              placeholder={placeholder ?? 'Escreva a observação'}
              rows={4}
              onChange={(e) => changeDraft(e.target.value)}
              onKeyDown={onTextareaKeyDown}
              className={`block w-full resize-y rounded-md border px-2 py-1.5 text-sm leading-snug outline-none focus:ring-2 ${
                error ? 'border-danger focus:ring-danger/20' : 'border-line focus:border-primary focus:ring-primary/20'
              }`}
            />
            {error && (
              <p id={errorId} role="alert" className="mt-1 text-xs text-danger">
                {error}
              </p>
            )}
            <div className="mt-1.5 flex items-center justify-between gap-2 text-[11px] text-muted-foreground">
              <span>Ctrl+Enter salva · Esc cancela</span>
              {maxLength && (
                <span className="tabular-nums">
                  {draft.length}/{maxLength}
                </span>
              )}
            </div>
          </Popover.Content>
        </Popover.Portal>
      </Popover.Root>
    )
  }

  if (editing) {
    const onInputKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
      event.stopPropagation()
      if (event.key === 'Enter') {
        event.preventDefault()
        void commit()
      } else if (event.key === 'Escape') {
        event.preventDefault()
        cancel()
      }
    }
    return (
      <div className="relative min-w-0" data-list-stack="" onClick={(e) => e.stopPropagation()}>
        <input
          autoFocus
          onFocus={(e) => e.currentTarget.select()}
          aria-label={label}
          aria-invalid={!!error}
          aria-describedby={error ? errorId : undefined}
          value={draft}
          maxLength={maxLength}
          inputMode={inputMode}
          placeholder={placeholder}
          autoComplete="off"
          list={suggestions ? suggestionsId : undefined}
          onChange={(e) => changeDraft(e.target.value)}
          onKeyDown={onInputKeyDown}
          onBlur={() => void commit(true)}
          className={`h-8 w-full rounded-md border bg-white px-2 text-sm outline-none focus:ring-2 ${
            error ? 'border-danger focus:ring-danger/20' : 'border-primary focus:ring-primary/20'
          }`}
        />
        {suggestions && (
          <datalist id={suggestionsId}>
            {suggestions.map((option) => (
              <option key={option} value={option} />
            ))}
          </datalist>
        )}
        {error && (
          <p id={errorId} role="alert" className="mt-1 text-xs font-normal text-danger">
            {error}
          </p>
        )}
      </div>
    )
  }

  return displayElement
}
