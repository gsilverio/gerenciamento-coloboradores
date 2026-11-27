import axios from 'axios'

/**
 * Consulta pública de CEP. Instância própria de propósito: o cliente comum anexaria o token da sessão, que não pode ir a terceiros.
 * Só o CEP é enviado.
 */
const viaCep = axios.create({ baseURL: 'https://viacep.com.br/ws', timeout: 8000 })

/** Endereço do CEP; em CEP geral de cidade, logradouro e bairro vêm vazios. */
export interface PostalAddress {
  street: string
  district: string
  city: string
  state: string
}

/** Endereço do CEP (8 dígitos), ou `null` quando não existe. Falha de rede lança erro. */
export async function findAddress(postalCode: string, signal: AbortSignal): Promise<PostalAddress | null> {
  const data: unknown = (await viaCep.get<unknown>(`/${postalCode}/json/`, { signal })).data
  if (typeof data !== 'object' || data === null || 'erro' in data) return null
  const text = (key: string, maxLength: number) => {
    const value = (data as Record<string, unknown>)[key]
    return typeof value === 'string' ? value.trim().slice(0, maxLength) : ''
  }
  return { street: text('logradouro', 150), district: text('bairro', 80), city: text('localidade', 80), state: text('uf', 2) }
}
