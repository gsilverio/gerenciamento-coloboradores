import { http } from '../../../services/http'
import type { Page } from '../../../types/pagination'
import type { Collaborator, CollaboratorFilters, CollaboratorLookup, ImportResult, SignUpInput } from '../types'

/** Função oferecida no formulário público. */
export interface SignUpRole {
  id: string
  name: string
}

/** Empresa e situação do link do Trabalhe Conosco (rota pública). */
export interface PublicSignUpLink {
  tenantName: string
  status: 'Open' | 'Expired'
}

/** Link do Trabalhe Conosco da empresa ativa, para a coordenação; `code` nulo se ainda não foi gerado. */
export interface SignUpLink {
  code: string | null
  expiresAt: string | null
  isExpired: boolean
  version: string | null
}

const publicPath = (code: string) => `/sign-up-links/${encodeURIComponent(code)}`

/** Endereço público das funções do link do Trabalhe Conosco. */
export const signUpRolesPath = (code: string) => `${publicPath(code)}/roles`

/** Empresa e situação do link (rota pública); código inexistente ou de empresa inativa responde 404. */
export async function getPublicSignUpLink(code: string, signal: AbortSignal): Promise<PublicSignUpLink> {
  return (await http.get<PublicSignUpLink>(publicPath(code), { signal, skipAuthRefresh: true })).data
}

/**
 * Funções do catálogo da empresa de um link público (`rolesPath`: do Trabalhe Conosco ou do link de evento), percorrendo
 * todas as páginas.
 */
export async function listSignUpRoles(rolesPath: string, signal: AbortSignal): Promise<SignUpRole[]> {
  const roles: SignUpRole[] = []
  for (let page = 1; ; page++) {
    const result = (await http.get<Page<SignUpRole>>(rolesPath, { params: { page, pageSize: 100 }, signal, skipAuthRefresh: true })).data
    roles.push(...result.items)
    if (!result.hasNextPage) return roles
  }
}

/** Envia o autocadastro na empresa do link (rota pública, sem sessão). */
export async function signUp(code: string, input: SignUpInput): Promise<void> {
  await http.post(`${publicPath(code)}/collaborators`, input, { skipAuthRefresh: true })
}

/** Link do Trabalhe Conosco da empresa ativa. */
export async function getSignUpLink(signal: AbortSignal): Promise<SignUpLink> {
  return (await http.get<SignUpLink>('/collaborators/sign-up-link', { signal })).data
}

/** Gera um link novo (`keepCode` falso, invalidando o anterior) ou renova o prazo do atual por 7 dias. */
export async function issueSignUpLink(keepCode: boolean, expectedVersion: string | null): Promise<SignUpLink> {
  return (await http.post<SignUpLink>('/collaborators/sign-up-link', { keepCode, expectedVersion })).data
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
    favorite: filters.favorite,
    pending: filters.pending,
  }
  return (await http.get<Page<Collaborator>>('/collaborators', { params, signal })).data
}

/** Situação do CPF completo em todo o sistema; de outra empresa, só o nome. */
export async function lookupCollaborator(cpf: string, signal: AbortSignal): Promise<CollaboratorLookup> {
  return (await http.get<CollaboratorLookup>('/collaborators/lookup', { params: { cpf }, signal })).data
}

/** Envia planilha .xlsx/.csv (coluna A = nome, B = CPF) para a base, como cadastros pendentes. */
export async function importCollaborators(file: File): Promise<ImportResult> {
  const form = new FormData()
  form.append('file', file)
  return (await http.post<ImportResult>('/collaborators/import', form, { timeout: 60_000 })).data
}

/** Remove um cadastro pendente. */
export async function deletePending(pendingId: string): Promise<void> {
  await http.delete(`/collaborators/pending/${pendingId}`)
}

/** Marca ou desmarca um favorito da empresa. */
export async function setFavorite(collaboratorId: string, isFavorite: boolean): Promise<void> {
  await http.put(`/collaborators/${collaboratorId}/favorite`, { isFavorite })
}
