/** Colaborador da base (GET /collaborators). */
export interface Collaborator {
  id: string
  fullName: string
  /** 11 dígitos, sem máscara. */
  cpf: string
  /** Dígitos com DDD. */
  phone: string
  preferredRoleId: string | null
  preferredRoleName: string | null
  /** 8 dígitos. */
  postalCode: string
  street: string
  number: string
  complement: string | null
  district: string
  city: string
  /** Sigla da UF. */
  state: string
  notes: string | null
  /** Eventos em que já foi vinculado pela base. */
  eventCount: number
  /** Instante ISO com offset. */
  createdAt: string
}

/** Filtros da base de colaboradores. */
export interface CollaboratorFilters {
  search: string
  preferredRoleId: string | null
  city: string
  state: string | null
  /** Esconde quem já está alocado neste evento. */
  notInEventId?: string
}

/** Envio do Trabalhe Conosco (POST /collaborators/sign-up). */
export interface SignUpInput {
  fullName: string
  cpf: string
  phone: string
  preferredRoleId: string | null
  postalCode: string
  street: string
  number: string
  complement: string | null
  district: string
  city: string
  state: string
  notes: string | null
  consentAccepted: boolean
  /** Campo-armadilha anti-robô: sempre vazio para pessoas. */
  website: string
}

/** Resultado do vínculo da base ao evento. */
export interface LinkResult {
  added: number
  skipped: number
}

/** Siglas das UFs, na ordem alfabética. */
export const brazilianStates = [
  'AC', 'AL', 'AM', 'AP', 'BA', 'CE', 'DF', 'ES', 'GO', 'MA', 'MG', 'MS', 'MT', 'PA',
  'PB', 'PE', 'PI', 'PR', 'RJ', 'RN', 'RO', 'RR', 'RS', 'SC', 'SE', 'SP', 'TO',
] as const
