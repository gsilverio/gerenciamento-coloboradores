/** Papel do usuário em uma empresa. */
export type TenantRole = 'Owner' | 'Admin' | 'Member'

/** Empresa acessível ao usuário (vínculo e empresa ativos). */
export interface UserTenant {
  id: string
  name: string
  /** Identificador público (link do Trabalhe Conosco). */
  slug: string
  role: TenantRole
}

/** Tutorial guiado de uma tela. */
export type Tutorial = 'Events' | 'EventDetails' | 'EventRooms' | 'Collaborators' | 'Roles' | 'TenantMembers' | 'Platform'

/** Usuário da sessão (GET /auth/me). */
export interface CurrentUser {
  id: string
  email: string
  displayName: string
  /** Enquanto verdadeiro, a API só aceita trocar a senha, consultar a sessão e sair. */
  mustChangePassword: boolean
  /** Administrador da plataforma: cria empresas e inclui usuários em qualquer uma. */
  isPlatformAdmin: boolean
  /** Empresa ativa da sessão; `null` quando é preciso escolher uma. */
  activeTenant: UserTenant | null
  /** Empresas que o usuário acessa, em ordem alfabética. */
  tenants: UserTenant[]
  /** Tutoriais já concluídos ou dispensados, que não abrem mais sozinhos. */
  completedTutorials: Tutorial[]
}

export type AuthState =
  | { status: 'loading'; user: null }
  | { status: 'anonymous'; user: null }
  | { status: 'authenticated'; user: CurrentUser }

export interface AuthContextValue {
  state: AuthState
  signIn: (email: string, password: string) => Promise<void>
  signOut: () => Promise<void>
  changePassword: (currentPassword: string, newPassword: string) => Promise<void>
  /** Troca a empresa ativa desta aba e recarrega a sessão. */
  switchTenant: (tenantId: string) => Promise<void>
  /** Registra o tutorial como visto; sem conexão, vale só até recarregar a página. */
  completeTutorial: (tutorial: Tutorial) => Promise<void>
}
