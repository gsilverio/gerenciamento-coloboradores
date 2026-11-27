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

/** Confere tamanho e dígitos verificadores (a API valida de novo); devolve a mensagem de erro ou null. */
export function cpfError(value: string): string | null {
  const digits = cpfDigits(value)
  if (digits.length !== 11) return 'Informe os 11 dígitos do CPF.'
  const checkDigit = (length: number) => {
    let sum = 0
    for (let index = 0; index < length; index++) sum += Number(digits[index]) * (length + 1 - index)
    const remainder = sum % 11
    return remainder < 2 ? 0 : 11 - remainder
  }
  const valid = !/^(\d)\1{10}$/.test(digits) && checkDigit(9) === Number(digits[9]) && checkDigit(10) === Number(digits[10])
  return valid ? null : 'CPF inválido. Confira os números.'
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
