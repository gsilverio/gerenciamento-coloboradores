import { CircleCheck, CircleDashed, CircleX, type LucideIcon } from 'lucide-react'
import { Select, SelectContent, SelectItem, SelectTrigger } from '../../../components/ui/select'
import type { AttendanceStatus } from '../types'

interface AttendanceControlProps {
  name: string
  value: AttendanceStatus
  busy: boolean
  onChange: (value: AttendanceStatus) => void
}

interface AttendanceStyle {
  label: string
  icon: LucideIcon
  /** Aparência do seletor fechado. */
  trigger: string
  /** Cor do ícone nas opções. */
  iconClass: string
}

/** Estilo por valor: "não informado" é neutro e tracejado; presença e falta têm cor própria (sempre com ícone e texto). */
const styles: Record<AttendanceStatus, AttendanceStyle> = {
  Pending: {
    label: 'Não informado',
    icon: CircleDashed,
    trigger: 'border-dashed border-line bg-white text-muted-foreground hover:border-muted-foreground',
    iconClass: 'text-muted-foreground',
  },
  Present: {
    label: 'Presente',
    icon: CircleCheck,
    trigger: 'border-success/40 bg-success/10 text-success hover:bg-success/15',
    iconClass: 'text-success',
  },
  Absent: {
    label: 'Ausente',
    icon: CircleX,
    trigger: 'border-danger/40 bg-danger/10 text-danger hover:bg-danger/15',
    iconClass: 'text-danger',
  },
}

const order: AttendanceStatus[] = ['Pending', 'Present', 'Absent']

/** Seletor de presença com ícone e estilo por estado; salva ao escolher. */
export function AttendanceControl({ name, value, busy, onChange }: AttendanceControlProps) {
  const current = styles[value]
  const Icon = current.icon
  return (
    // Impede que o clique/teclado chegue à linha ou ao cartão (que têm ações próprias).
    <div className="flex w-full justify-center" onClick={(e) => e.stopPropagation()} onKeyDown={(e) => e.stopPropagation()}>
      <Select value={value} disabled={busy} onValueChange={(next) => next !== value && onChange(next as AttendanceStatus)}>
        <SelectTrigger
          size="sm"
          aria-label={`Presença de ${name}: ${current.label}`}
          className={`h-8 w-full min-w-0 max-w-40 gap-1 rounded-full border ps-5 pe-2.5 text-xs font-medium shadow-none ${current.trigger}`}
        >
          {/* Conteúdo centralizado; o recuo à esquerda do campo compensa a seta. */}
          <div className="flex min-w-0 flex-1 items-center justify-center gap-1.5">
            <Icon aria-hidden="true" className="size-4 shrink-0" />
            <span className="truncate">{current.label}</span>
          </div>
        </SelectTrigger>
        <SelectContent>
          {order.map((option) => {
            const style = styles[option]
            const OptionIcon = style.icon
            return (
              <SelectItem key={option} value={option}>
                <div className="flex items-center gap-2">
                  <OptionIcon aria-hidden="true" className={`size-4 ${style.iconClass}`} />
                  {style.label}
                </div>
              </SelectItem>
            )
          })}
        </SelectContent>
      </Select>
    </div>
  )
}
