import { http } from '../../../services/http'
import type { Page } from '../../../types/pagination'
import type { NewMemberInput, TenantMember } from '../types'

type TenantMemberResponse = Omit<TenantMember, 'id'>

const toMember = (member: TenantMemberResponse): TenantMember => ({ ...member, id: member.membershipId })

/** Usuários da empresa ativa, com busca por e-mail. */
export async function listTenantMembers(
  search: string,
  pagination: { page: number; pageSize: number },
  signal: AbortSignal,
): Promise<Page<TenantMember>> {
  const params = { ...pagination, search: search.trim() || undefined }
  const page = (await http.get<Page<TenantMemberResponse>>('/tenant/members', { params, signal })).data
  return { ...page, items: page.items.map(toMember) }
}

/** Inclui usuário na empresa ativa (e-mail já existente só ganha o vínculo). */
export async function addTenantMember(input: NewMemberInput): Promise<void> {
  await http.post('/tenant/members', input)
}

/** Altera papel e situação do vínculo, com a versão observada. */
export async function updateTenantMember(member: TenantMember, changes: Pick<TenantMember, 'role' | 'isActive'>): Promise<TenantMember> {
  const body = { ...changes, expectedVersion: member.version }
  return toMember((await http.put<TenantMemberResponse>(`/tenant/members/${member.membershipId}`, body)).data)
}

/** Define senha provisória (troca obrigatória no próximo acesso) e encerra as sessões do usuário. */
export async function resetTenantMemberPassword(membershipId: string, temporaryPassword: string): Promise<void> {
  await http.post(`/tenant/members/${membershipId}/password-reset`, { temporaryPassword })
}
