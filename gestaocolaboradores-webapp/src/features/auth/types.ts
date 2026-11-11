/** Usuário da sessão (GET /auth/me). */
export interface CurrentUser {
  id: string
  email: string
  displayName: string
  /** Enquanto verdadeiro, a API só aceita trocar a senha, consultar a sessão e sair. */
  mustChangePassword: boolean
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
}
