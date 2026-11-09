import { http } from '../../../services/http'
import type { Page } from '../../../types/pagination'
import type { RoleInput, StaffRole } from '../types'

export async function listRoles(search: string, pagination: { page: number; pageSize: number }, signal: AbortSignal): Promise<Page<StaffRole>> {
  const params = { ...pagination, search: search.trim() || undefined }
  return (await http.get<Page<StaffRole>>('/roles', { params, signal })).data
}

export async function createRole(input: RoleInput): Promise<StaffRole> {
  return (await http.post<StaffRole>('/roles', input)).data
}

export async function updateRole(roleId: string, input: RoleInput, expectedVersion: string): Promise<StaffRole> {
  return (await http.put<StaffRole>(`/roles/${roleId}`, { ...input, expectedVersion })).data
}

export async function deleteRole(roleId: string): Promise<void> {
  await http.delete(`/roles/${roleId}`)
}
