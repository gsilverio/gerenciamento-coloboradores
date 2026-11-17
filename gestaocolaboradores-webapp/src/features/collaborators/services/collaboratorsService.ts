import { http } from '../../../services/http'
import type { Page } from '../../../types/pagination'
import type { Collaborator, CollaboratorFilters, LinkResult, SignUpInput } from '../types'

/** Função oferecida no formulário público. */
export interface SignUpRole {
  id: string
  name: string
}

/** Empresa dona do link do Trabalhe Conosco. */
export interface SignUpTenant {
  name: string
  slug: string
}

const publicPath = (slug: string) => `/public/${encodeURIComponent(slug)}`

/** Empresa do link (rota pública); slug inexistente ou de empresa inativa responde 404. */
export async function getSignUpTenant(slug: string, signal: AbortSignal): Promise<SignUpTenant> {
  return (await http.get<SignUpTenant>(publicPath(slug), { signal, skipAuthRefresh: true })).data
}

/** Funções do catálogo da empresa do link (rota pública), percorrendo todas as páginas. */
export async function listSignUpRoles(slug: string, signal: AbortSignal): Promise<SignUpRole[]> {
  const roles: SignUpRole[] = []
  for (let page = 1; ; page++) {
    const result = (
      await http.get<Page<SignUpRole>>(`${publicPath(slug)}/sign-up/roles`, { params: { page, pageSize: 100 }, signal, skipAuthRefresh: true })
    ).data
    roles.push(...result.items)
    if (!result.hasNextPage) return roles
  }
}

/** Envia o autocadastro na empresa do link (rota pública, sem sessão). */
export async function signUp(slug: string, input: SignUpInput): Promise<void> {
  await http.post(`${publicPath(slug)}/collaborators/sign-up`, input, { skipAuthRefresh: true })
}

/** Página da base de colaboradores. */
export async function listCollaborators(
  filters: CollaboratorFilters,
  pagination: { page: number; pageSize: number },
  signal: AbortSignal,
): Promise<Page<Collaborator>> {
  const params = {
    ...pagination,
    search: filters.search.trim() || undefined,
    preferredRoleId: filters.preferredRoleId ?? undefined,
    city: filters.city.trim() || undefined,
    state: filters.state ?? undefined,
    notInEventId: filters.notInEventId,
  }
  return (await http.get<Page<Collaborator>>('/collaborators', { params, signal })).data
}

/** Vincula cadastros da base ao evento; `roleId` nulo usa a função de interesse de cada um. */
export async function addStaffFromCollaborators(eventId: string, collaboratorIds: string[], roleId: string | null): Promise<LinkResult> {
  return (await http.post<LinkResult>(`/events/${eventId}/staff/from-collaborators`, { collaboratorIds, roleId })).data
}
