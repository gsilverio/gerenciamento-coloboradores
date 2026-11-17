import type { TenantRole } from '../auth/types'

/** Usuário da empresa ativa (GET /tenant/members), com `id` = vínculo para a grade. */
export interface TenantMember {
  id: string
  membershipId: string
  userId: string
  email: string
  displayName: string
  role: TenantRole
  /** Vínculo ativo: falso retira o acesso só a esta empresa. */
  isActive: boolean
  /** Ainda não trocou a senha inicial ou provisória. */
  mustChangePassword: boolean
  /** Versão do vínculo, exigida na alteração. */
  version: string
  createdAt: string
}

/** Dados para incluir um usuário (empresa ativa ou, pela plataforma, qualquer empresa). */
export interface NewMemberInput {
  email: string
  displayName: string
  initialPassword: string
  role: TenantRole
}
