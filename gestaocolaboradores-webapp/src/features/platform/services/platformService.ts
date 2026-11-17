import { http } from '../../../services/http'
import type { Page } from '../../../types/pagination'
import type { TenantRole } from '../../auth/types'
import type { NewMemberInput } from '../../tenant-members/types'

/** Empresa vista pela plataforma (GET /platform/tenants). */
export interface PlatformTenant {
  id: string
  name: string
  /** Identificador público (link do Trabalhe Conosco). */
  slug: string
  isActive: boolean
  /** Usuários com vínculo ativo. */
  memberCount: number
  /** Versão, exigida na alteração. */
  version: string
  createdAt: string
}

/** Vínculo de um usuário com uma empresa (visão da plataforma). */
export interface PlatformMembership {
  membershipId: string
  tenantId: string
  tenantName: string
  tenantIsActive: boolean
  role: TenantRole
  isActive: boolean
  version: string
}

/** Usuário com os vínculos em todas as empresas (GET /platform/users). */
export interface PlatformUser {
  id: string
  email: string
  displayName: string
  /** Falso bloqueia o acesso a todas as empresas. */
  isActive: boolean
  isPlatformAdmin: boolean
  mustChangePassword: boolean
  /** Bloqueado por tentativas de login; a redefinição de senha desbloqueia. */
  isLockedOut: boolean
  version: string
  createdAt: string
  memberships: PlatformMembership[]
}

/** Empresa nova com o primeiro responsável. */
export interface NewTenantInput {
  name: string
  slug: string
  owner: Omit<NewMemberInput, 'role'>
}

/** Empresas cadastradas, com busca pelo identificador público. */
export async function listPlatformTenants(
  search: string,
  pagination: { page: number; pageSize: number },
  signal: AbortSignal,
): Promise<Page<PlatformTenant>> {
  const params = { ...pagination, search: search.trim() || undefined }
  return (await http.get<Page<PlatformTenant>>('/platform/tenants', { params, signal })).data
}

/** Cria a empresa, copia o catálogo inicial de funções e inclui o primeiro responsável. */
export async function createPlatformTenant(input: NewTenantInput): Promise<PlatformTenant> {
  return (await http.post<PlatformTenant>('/platform/tenants', input)).data
}

/** Suporte: inclui usuário com qualquer papel na empresa informada. */
export async function addPlatformTenantMember(tenantId: string, input: NewMemberInput): Promise<void> {
  await http.post(`/platform/tenants/${tenantId}/members`, input)
}

/** Altera nome e situação da empresa (o identificador público não muda). */
export async function updatePlatformTenant(tenant: PlatformTenant, changes: Pick<PlatformTenant, 'name' | 'isActive'>): Promise<PlatformTenant> {
  return (await http.put<PlatformTenant>(`/platform/tenants/${tenant.id}`, { ...changes, expectedVersion: tenant.version })).data
}

/** Usuários de todas as empresas, com busca por e-mail. */
export async function listPlatformUsers(
  search: string,
  pagination: { page: number; pageSize: number },
  signal: AbortSignal,
): Promise<Page<PlatformUser>> {
  const params = { ...pagination, search: search.trim() || undefined }
  return (await http.get<Page<PlatformUser>>('/platform/users', { params, signal })).data
}

/** Nome, situação global e administração da plataforma. */
export async function updatePlatformUser(
  user: PlatformUser,
  changes: Pick<PlatformUser, 'displayName' | 'isActive' | 'isPlatformAdmin'>,
): Promise<PlatformUser> {
  return (await http.put<PlatformUser>(`/platform/users/${user.id}`, { ...changes, expectedVersion: user.version })).data
}

/** Senha provisória para qualquer usuário (troca obrigatória no próximo acesso). */
export async function resetPlatformUserPassword(userId: string, temporaryPassword: string): Promise<void> {
  await http.post(`/platform/users/${userId}/password-reset`, { temporaryPassword })
}

/** Papel e situação de um vínculo em qualquer empresa. */
export async function updatePlatformMembership(
  membership: PlatformMembership,
  changes: Pick<PlatformMembership, 'role' | 'isActive'>,
): Promise<PlatformMembership> {
  const body = { ...changes, expectedVersion: membership.version }
  return (await http.put<PlatformMembership>(`/platform/tenants/${membership.tenantId}/members/${membership.membershipId}`, body)).data
}
