/** Aplica a máscara 000.000.000-00 a um CPF de 11 dígitos (outros valores são exibidos como vieram). */
export function formatCpf(digits: string): string {
  return /^\d{11}$/.test(digits) ? `${digits.slice(0, 3)}.${digits.slice(3, 6)}.${digits.slice(6, 9)}-${digits.slice(9)}` : digits
}

/** Máscara progressiva para digitação de CPF. */
export function maskCpfInput(value: string): string {
  const digits = value.replace(/\D/g, '').slice(0, 11)
  const parts = [digits.slice(0, 3), digits.slice(3, 6), digits.slice(6, 9)].filter(Boolean)
  const base = parts.join('.')
  return digits.length > 9 ? `${base}-${digits.slice(9)}` : base
}

export function cpfDigits(value: string): string {
  return value.replace(/\D/g, '')
}

/** Data de calendário YYYY-MM-DD → dd/mm/aaaa, sem conversão de fuso. */
export function formatDate(isoDate: string): string {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(isoDate)
  return match ? `${match[3]}/${match[2]}/${match[1]}` : isoDate
}

/** Texto aparado ou null quando vazio (campo opcional não informado). */
export function textOrNull(value: string): string | null {
  const trimmed = value.trim()
  return trimmed === '' ? null : trimmed
}
