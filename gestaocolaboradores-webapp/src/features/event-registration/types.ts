/** Situação do link: aceita inscrições, passou do prazo ou foi encerrado (coordenação ou data do evento). */
export type EventLinkStatus = 'Open' | 'Expired' | 'Closed'

/** Evento do link público (GET /event-links/{code}). */
export interface PublicEvent {
  tenantName: string
  tenantSlug: string
  eventName: string
  /** YYYY-MM-DD */
  date: string
  location: string | null
  status: EventLinkStatus
}

/** Resultado da inscrição: incluída, já estava na equipe ou precisa do cadastro completo. */
export type RegistrationStatus = 'Registered' | 'AlreadyRegistered' | 'SignUpRequired'

/** Link de inscrição do evento (GET/PUT /events/{id}/registration). */
export interface RegistrationLink {
  /** Nulo até o link ser gerado. */
  code: string | null
  /** Instante ISO em que o link deixa de valer. */
  expiresAt: string | null
  isExpired: boolean
  /** Inscrições liberadas pela coordenação. */
  isEnabled: boolean
  /** A data do evento já passou: não aceita inscrições mesmo liberadas. */
  isPast: boolean
  version: string
}
