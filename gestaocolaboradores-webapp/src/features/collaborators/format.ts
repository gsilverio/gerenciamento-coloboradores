/** Só os dígitos de um valor digitado. */
export function onlyDigits(value: string): string {
  return value.replace(/\D/g, '')
}

/** Máscara progressiva de telefone com DDD: (96) 99999-9999 ou (96) 3222-1111. */
export function maskPhoneInput(value: string): string {
  const digits = onlyDigits(value).slice(0, 11)
  if (digits.length <= 2) return digits.length ? `(${digits}` : ''
  const area = `(${digits.slice(0, 2)}) `
  const rest = digits.slice(2)
  const split = digits.length === 11 ? 5 : 4
  return rest.length > split ? `${area}${rest.slice(0, split)}-${rest.slice(split)}` : `${area}${rest}`
}

/** Telefone persistido (10 ou 11 dígitos) com máscara. */
export function formatPhone(digits: string): string {
  return /^\d{10,11}$/.test(digits) ? maskPhoneInput(digits) : digits
}

/** Máscara progressiva de CEP: 00000-000. */
export function maskPostalCodeInput(value: string): string {
  const digits = onlyDigits(value).slice(0, 8)
  return digits.length > 5 ? `${digits.slice(0, 5)}-${digits.slice(5)}` : digits
}

/** Link para conversar no WhatsApp (celular com DDD), ou null para telefone fixo. */
export function whatsAppUrl(digits: string): string | null {
  return /^\d{2}9\d{8}$/.test(digits) ? `https://wa.me/55${digits}` : null
}
