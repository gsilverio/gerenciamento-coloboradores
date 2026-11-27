/** Colaborador da base (GET /collaborators). */
export interface Collaborator {
  id: string
  fullName: string
  /** 11 dígitos, sem máscara. */
  cpf: string
  /** Dígitos com DDD; nulo em cadastro pendente. */
  phone: string | null
  /** Funções de interesse, em ordem de preferência (até três). */
  preferredRoles: { id: string; name: string }[]
  /** Favorito da empresa: alocado automaticamente ao se inscrever pelo link do evento. */
  isFavorite: boolean
  /** Veio de cadastro feito em outra empresa e a pessoa ainda não aceitou: contato e endereço chegam nulos. */
  awaitingConsent: boolean
  /** Cadastro pendente: importado só com nome e CPF, até a pessoa preencher os dados. */
  isPending: boolean
  /** 8 dígitos; o endereço é nulo em cadastro pendente. */
  postalCode: string | null
  street: string | null
  number: string | null
  complement: string | null
  district: string | null
  city: string | null
  /** Sigla da UF. */
  state: string | null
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
  favorite?: boolean
  pending?: boolean
}

/** Envio do Trabalhe Conosco (POST /collaborators/sign-up). */
export interface SignUpInput {
  fullName: string
  cpf: string
  phone: string
  /** 1ª opção de função. */
  preferredRoleId: string | null
  secondRoleId: string | null
  thirdRoleId: string | null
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

/** Situação de um CPF para a empresa ativa (GET /collaborators/lookup). */
export interface CollaboratorLookup {
  /** Na base da empresa, pendente nela, cadastrado só em outra empresa ou sem cadastro. */
  status: 'InBase' | 'Pending' | 'Registered' | 'NotFound'
  fullName: string | null
  isFavorite: boolean
  preferredRoles: { id: string; name: string }[]
}

/** Siglas das UFs, na ordem alfabética. */
export const brazilianStates = [
  'AC', 'AL', 'AM', 'AP', 'BA', 'CE', 'DF', 'ES', 'GO', 'MA', 'MG', 'MS', 'MT', 'PA',
  'PB', 'PE', 'PI', 'PR', 'RJ', 'RN', 'RO', 'RR', 'RS', 'SC', 'SE', 'SP', 'TO',
] as const

/** Linha não importada (resultado de POST /collaborators/import). */
export interface ImportIssue {
  row: number
  name: string | null
  reason: string
}

export interface ImportResult {
  imported: number
  skipped: number
  invalid: number
  issues: ImportIssue[]
}
