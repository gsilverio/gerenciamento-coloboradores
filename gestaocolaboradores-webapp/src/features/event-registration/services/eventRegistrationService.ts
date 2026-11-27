import { http } from '../../../services/http'
import type { SignUpInput } from '../../collaborators/types'
import type { PublicEvent, RegistrationLink, RegistrationStatus } from '../types'

const publicPath = (code: string) => `/event-links/${encodeURIComponent(code)}`

/** Evento do link (rota pública); link inexistente responde 404. */
export async function getPublicEvent(code: string, signal: AbortSignal): Promise<PublicEvent> {
  return (await http.get<PublicEvent>(publicPath(code), { signal, skipAuthRefresh: true })).data
}

/** Inscreve pelo CPF quem já tem cadastro no sistema, em qualquer empresa (rota pública; aceite obrigatório). */
export async function registerByCpf(code: string, cpf: string, website: string): Promise<RegistrationStatus> {
  return (await http.post<{ status: RegistrationStatus }>(`${publicPath(code)}/registrations`, { cpf, consentAccepted: true, website }, { skipAuthRefresh: true })).data.status
}

/** Cadastra na base da empresa e inscreve no evento (rota pública). */
export async function registerWithSignUp(code: string, input: SignUpInput): Promise<RegistrationStatus> {
  return (await http.post<{ status: RegistrationStatus }>(`${publicPath(code)}/sign-up`, input, { skipAuthRefresh: true })).data.status
}

/** Link de inscrição de um evento da empresa ativa. */
export async function getRegistrationLink(eventId: string, signal: AbortSignal): Promise<RegistrationLink> {
  return (await http.get<RegistrationLink>(`/events/${eventId}/registration`, { signal })).data
}

/** Libera ou encerra as inscrições pelo link. */
export async function updateRegistration(eventId: string, enabled: boolean, expectedVersion: string): Promise<RegistrationLink> {
  return (await http.put<RegistrationLink>(`/events/${eventId}/registration`, { enabled, expectedVersion })).data
}

/** Gera um link novo (o anterior deixa de valer) ou, com `keepCode`, renova o prazo do atual. */
export async function issueRegistrationLink(eventId: string, keepCode: boolean, expectedVersion: string): Promise<RegistrationLink> {
  return (await http.post<RegistrationLink>(`/events/${eventId}/registration/link`, { keepCode, expectedVersion })).data
}
