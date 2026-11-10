import type { StaffMember } from './types'

/**
 * Destaque visual do colaborador: falta (vermelho) tem prioridade sobre observação (amarelo).
 * A cor nunca é o único sinal: a falta aparece no controle de presença e a observação tem ícone e texto.
 */
export type StaffTone = 'absent' | 'notes' | null

export function staffTone(member: StaffMember): StaffTone {
  if (member.attendance === 'Absent') return 'absent'
  if (member.notes) return 'notes'
  return null
}

export const staffToneClasses: Record<Exclude<StaffTone, null>, string> = {
  // `!`: precisam vencer o zebrado (odd:bg-*) e o fundo padrão das linhas do DataGrid.
  absent: '!bg-danger-soft hover:!bg-danger-soft/80',
  notes: '!bg-warning-soft hover:!bg-warning-soft/80',
}

export function staffToneClass(member: StaffMember): string | undefined {
  const tone = staffTone(member)
  return tone ? staffToneClasses[tone] : undefined
}
