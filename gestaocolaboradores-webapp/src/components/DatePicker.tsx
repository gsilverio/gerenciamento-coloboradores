import { CalendarDays, ChevronLeft, ChevronRight } from 'lucide-react'
import { Popover } from 'radix-ui'
import { useEffect, useRef, useState, type KeyboardEvent, type ReactNode } from 'react'
import { cn } from './libs/utils'

interface DatePickerProps {
  id?: string
  /** Data de calendário `YYYY-MM-DD` ou vazio. */
  value: string
  onChange: (value: string) => void
  placeholder?: string
  disabled?: boolean
  'aria-invalid'?: boolean
  'aria-describedby'?: string
}

const monthTitle = new Intl.DateTimeFormat('pt-BR', { month: 'long', year: 'numeric' })
const fullDate = new Intl.DateTimeFormat('pt-BR', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' })
const shortDate = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric' })
const shortWeekday = new Intl.DateTimeFormat('pt-BR', { weekday: 'short' })
// 1º de janeiro de 2023 foi domingo: base para os cabeçalhos da semana (domingo primeiro, como no calendário brasileiro).
const weekdays = Array.from({ length: 7 }, (_, index) => new Date(2023, 0, 1 + index)).map((day) => ({
  narrow: new Intl.DateTimeFormat('pt-BR', { weekday: 'narrow' }).format(day),
  long: new Intl.DateTimeFormat('pt-BR', { weekday: 'long' }).format(day),
}))

/** Datas de calendário em horário local (sem conversão para UTC, que deslocaria o dia). */
function parseIso(value: string): Date | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value)
  if (!match) return null
  const date = new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3]))
  return Number.isNaN(date.getTime()) ? null : date
}

function toIso(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
}

function addDays(date: Date, days: number): Date {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate() + days)
}

function addMonths(date: Date, months: number): Date {
  // Mantém o dia quando possível (31/jan + 1 mês → 28 ou 29/fev).
  const target = new Date(date.getFullYear(), date.getMonth() + months, 1)
  const lastDay = new Date(target.getFullYear(), target.getMonth() + 1, 0).getDate()
  return new Date(target.getFullYear(), target.getMonth(), Math.min(date.getDate(), lastDay))
}

function sameDay(a: Date | null, b: Date | null): boolean {
  return !!a && !!b && a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate()
}

function capitalize(text: string): string {
  return text.charAt(0).toUpperCase() + text.slice(1)
}

function today(): Date {
  const now = new Date()
  return new Date(now.getFullYear(), now.getMonth(), now.getDate())
}

/**
 * Seletor de data com calendário em pt-BR. O campo mostra a data (dd/mm/aaaa e dia da semana); o calendário abre
 * em painel com navegação por mês, destaque de hoje e da data escolhida. Teclado: setas mudam o dia, PageUp/PageDown
 * o mês, Home/End o início/fim da semana, Enter/Espaço escolhe e Esc fecha.
 */
export function DatePicker({ id, value, onChange, placeholder = 'Selecione a data', disabled, ...aria }: DatePickerProps) {
  const selected = parseIso(value)
  const [open, setOpen] = useState(false)
  const [focused, setFocused] = useState<Date>(() => selected ?? today())
  const gridRef = useRef<HTMLTableElement>(null)

  const changeOpen = (next: boolean) => {
    if (next) setFocused(selected ?? today())
    setOpen(next)
  }

  // Mantém o foco do teclado no dia destacado quando ele muda com o painel aberto (o foco inicial vem de onOpenAutoFocus).
  useEffect(() => {
    if (!open) return
    gridRef.current?.querySelector<HTMLButtonElement>(`[data-date="${toIso(focused)}"]`)?.focus()
  }, [open, focused])

  const choose = (date: Date) => {
    onChange(toIso(date))
    setOpen(false)
  }

  const onGridKeyDown = (event: KeyboardEvent<HTMLTableElement>) => {
    const moves: Record<string, () => Date> = {
      ArrowLeft: () => addDays(focused, -1),
      ArrowRight: () => addDays(focused, 1),
      ArrowUp: () => addDays(focused, -7),
      ArrowDown: () => addDays(focused, 7),
      PageUp: () => addMonths(focused, event.shiftKey ? -12 : -1),
      PageDown: () => addMonths(focused, event.shiftKey ? 12 : 1),
      Home: () => addDays(focused, -focused.getDay()),
      End: () => addDays(focused, 6 - focused.getDay()),
    }
    const move = moves[event.key]
    if (!move) return
    event.preventDefault()
    setFocused(move())
  }

  // Seis semanas a partir do domingo anterior ao dia 1º do mês exibido.
  const monthStart = new Date(focused.getFullYear(), focused.getMonth(), 1)
  const gridStart = addDays(monthStart, -monthStart.getDay())
  const weeks = Array.from({ length: 6 }, (_, week) => Array.from({ length: 7 }, (_, day) => addDays(gridStart, week * 7 + day)))
  const current = today()

  return (
    <Popover.Root open={open} onOpenChange={changeOpen} modal>
      <Popover.Trigger asChild>
        <button
          id={id}
          type="button"
          disabled={disabled}
          aria-haspopup="dialog"
          aria-invalid={aria['aria-invalid']}
          aria-describedby={aria['aria-describedby']}
          aria-label={selected ? `Data: ${fullDate.format(selected)}. Alterar data` : undefined}
          className={cn(
            'flex h-10 w-full items-center gap-2 rounded-md border border-line bg-light-light px-3 text-left text-sm transition-colors',
            'hover:border-gray-400 focus-visible:border-brand focus-visible:outline-2 focus-visible:outline-offset-0 focus-visible:outline-focus/30',
            'aria-[invalid=true]:border-danger data-[state=open]:border-brand disabled:cursor-not-allowed disabled:opacity-50',
          )}
        >
          <CalendarDays aria-hidden="true" className="size-4 shrink-0 text-muted-foreground" />
          {selected ? (
            <span className="flex min-w-0 items-baseline gap-1.5">
              <span className="tabular-nums text-ink">{shortDate.format(selected)}</span>
              <span className="truncate text-xs text-muted-foreground">{shortWeekday.format(selected)}</span>
            </span>
          ) : (
            <span className="text-muted-foreground">{placeholder}</span>
          )}
        </button>
      </Popover.Trigger>
      <Popover.Portal>
        <Popover.Content
          align="start"
          sideOffset={6}
          collisionPadding={12}
          onOpenAutoFocus={(event) => {
            // Ao abrir, o foco vai para o dia destacado (o painel já está montado neste momento).
            event.preventDefault()
            gridRef.current?.querySelector<HTMLButtonElement>('button[tabindex="0"]')?.focus()
          }}
          aria-label="Escolher data"
          className="z-50 w-[20rem] rounded-xl border border-line bg-surface p-3 shadow-xl shadow-ink/10 data-[state=open]:animate-in data-[state=open]:fade-in-0 data-[state=open]:zoom-in-95 motion-reduce:animate-none"
        >
          <div className="flex items-center justify-between gap-2 pb-2">
            <NavButton label="Mês anterior" onClick={() => setFocused(addMonths(focused, -1))}>
              <ChevronLeft aria-hidden="true" className="size-4" />
            </NavButton>
            <p aria-live="polite" className="text-sm font-semibold text-ink">
              {capitalize(monthTitle.format(monthStart))}
            </p>
            <NavButton label="Próximo mês" onClick={() => setFocused(addMonths(focused, 1))}>
              <ChevronRight aria-hidden="true" className="size-4" />
            </NavButton>
          </div>

          <table ref={gridRef} role="grid" aria-label={capitalize(monthTitle.format(monthStart))} className="w-full border-collapse" onKeyDown={onGridKeyDown}>
            <thead>
              <tr>
                {weekdays.map((day) => (
                  <th key={day.long} scope="col" abbr={day.long} className="pb-1 text-center text-xs font-medium uppercase text-muted-foreground">
                    {day.narrow}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {weeks.map((week) => (
                <tr key={toIso(week[0] ?? monthStart)}>
                  {week.map((day) => {
                    const isSelected = sameDay(day, selected)
                    const isToday = sameDay(day, current)
                    const outside = day.getMonth() !== monthStart.getMonth()
                    const isFocused = sameDay(day, focused)
                    return (
                      <td key={toIso(day)} role="gridcell" aria-selected={isSelected} className="p-0.5 text-center">
                        <button
                          type="button"
                          data-date={toIso(day)}
                          tabIndex={isFocused ? 0 : -1}
                          aria-label={`${fullDate.format(day)}${isToday ? ' (hoje)' : ''}`}
                          aria-current={isToday ? 'date' : undefined}
                          onClick={() => choose(day)}
                          onFocus={() => !isFocused && setFocused(day)}
                          className={cn(
                            'relative inline-flex size-10 items-center justify-center rounded-lg text-sm tabular-nums transition-colors',
                            'focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-focus',
                            isSelected
                              ? 'bg-brand font-semibold text-white shadow-sm hover:bg-brand-strong'
                              : outside
                                ? 'text-muted-foreground/50 hover:bg-canvas'
                                : 'text-ink hover:bg-soft hover:text-brand-strong',
                            isToday && !isSelected && 'font-semibold text-brand ring-1 ring-inset ring-brand/40',
                          )}
                        >
                          {day.getDate()}
                        </button>
                      </td>
                    )
                  })}
                </tr>
              ))}
            </tbody>
          </table>

          <div className="mt-2 flex items-center justify-between border-t border-line pt-2">
            <span className="text-xs text-muted-foreground">{selected ? capitalize(fullDate.format(selected)) : 'Nenhuma data escolhida'}</span>
            <button
              type="button"
              onClick={() => choose(current)}
              className="inline-flex min-h-9 items-center rounded-md px-3 text-sm font-medium text-brand hover:bg-soft focus-visible:outline-2 focus-visible:outline-focus"
            >
              Hoje
            </button>
          </div>
        </Popover.Content>
      </Popover.Portal>
    </Popover.Root>
  )
}

function NavButton({ label, onClick, children }: { label: string; onClick: () => void; children: ReactNode }) {
  return (
    <button
      type="button"
      aria-label={label}
      onClick={onClick}
      className="inline-flex size-9 items-center justify-center rounded-md text-muted-foreground hover:bg-canvas hover:text-ink focus-visible:outline-2 focus-visible:outline-focus"
    >
      {children}
    </button>
  )
}
