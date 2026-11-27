/** Inteiro maior que zero digitado, ou null. */
export function parsePositiveInt(text: string): number | null {
  const trimmed = text.trim()
  if (!/^\d+$/.test(trimmed)) return null
  const value = Number(trimmed)
  return value > 0 ? value : null
}

/** Linha de sala no cadastro do evento. */
export interface RoomRowDraft {
  key: number
  number: string
  participants: string
  block: string
  floor: string
}

/** Próxima linha: número seguinte ao da última e mesmos participantes, bloco e andar. */
export function nextRoomRow(rows: RoomRowDraft[]): RoomRowDraft {
  const last = rows.at(-1)
  const [, prefix, digits] = /^(.*?)(\d+)$/.exec(last?.number.trim() ?? '') ?? []
  return {
    key: Math.max(-1, ...rows.map((row) => row.key)) + 1,
    number: digits ? `${prefix ?? ''}${String(Number(digits) + 1).padStart(digits.length, '0')}` : '',
    participants: last?.participants ?? '',
    block: last?.block ?? '',
    floor: last?.floor ?? '',
  }
}

/** Linha de vagas de uma função. */
export interface PositionDraft {
  key: number
  roleId: string
  quantity: string
}
