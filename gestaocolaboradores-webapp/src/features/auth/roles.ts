import type { CurrentUser, TenantRole } from './types'

/** Nome de cada papel na interface (o contrato usa os nomes em inglês). */
export const tenantRoleLabels: Record<TenantRole, string> = {
  Owner: 'Responsável',
  Admin: 'Administrador',
  Member: 'Membro',
}

/** O que cada papel pode fazer, para ajudar na escolha ao incluir ou alterar um usuário. */
export const tenantRoleDescriptions: Record<TenantRole, string> = {
  Owner: 'Tudo, inclusive gerenciar administradores e outros responsáveis.',
  Admin: 'Opera eventos e base e gerencia usuários com papel Membro.',
  Member: 'Opera eventos, base de colaboradores e funções.',
}

/** Papéis em ordem de exibição. */
export const tenantRoles: TenantRole[] = ['Member', 'Admin', 'Owner']

/** Administra usuários da empresa ativa (Admin ou Owner). A API decide; isto só orienta o menu. */
export function canManageMembers(user: CurrentUser): boolean {
  return user.activeTenant?.role === 'Owner' || user.activeTenant?.role === 'Admin'
}
