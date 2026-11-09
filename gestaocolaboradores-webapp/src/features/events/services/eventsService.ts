import { http } from '../../../services/http'
import type { Page } from '../../../types/pagination'
import type { AttendanceStatus, EventInput, EventSummary, RoleOption, StaffFilters, StaffInput, StaffMember, StaffRoom } from '../types'

export interface PageRequest {
  page: number
  pageSize: number
}

/** Percorre todas as páginas no tamanho máximo aceito pela API (para seletores). */
async function fetchAllPages<T>(url: string, signal: AbortSignal): Promise<T[]> {
  const items: T[] = []
  for (let page = 1; ; page++) {
    const result = (await http.get<Page<T>>(url, { params: { page, pageSize: 100 }, signal })).data
    items.push(...result.items)
    if (!result.hasNextPage) return items
  }
}

// Eventos

export async function listEvents(search: string, pagination: PageRequest, signal: AbortSignal): Promise<Page<EventSummary>> {
  const params = { ...pagination, search: search.trim() || undefined }
  return (await http.get<Page<EventSummary>>('/events', { params, signal })).data
}

export async function getEvent(eventId: string, signal: AbortSignal): Promise<EventSummary> {
  return (await http.get<EventSummary>(`/events/${eventId}`, { signal })).data
}

export async function createEvent(input: EventInput): Promise<EventSummary> {
  return (await http.post<EventSummary>('/events', input)).data
}

export async function updateEvent(eventId: string, input: EventInput, expectedVersion: string): Promise<EventSummary> {
  return (await http.put<EventSummary>(`/events/${eventId}`, { ...input, expectedVersion })).data
}

export async function deleteEvent(eventId: string): Promise<void> {
  await http.delete(`/events/${eventId}`)
}

// Opções para seleção

/** Todas as funções do catálogo, para o seletor do cadastro e o filtro. */
export async function listRoleOptions(signal: AbortSignal): Promise<RoleOption[]> {
  const roles = await fetchAllPages<RoleOption>('/roles', signal)
  return roles.map(({ id, name }) => ({ id, name }))
}

/** Salas já usadas no evento, para sugestões e filtro. */
export function listStaffRooms(eventId: string, signal: AbortSignal): Promise<StaffRoom[]> {
  return fetchAllPages<StaffRoom>(`/events/${eventId}/staff/rooms`, signal)
}

// Colaboradores do evento

export async function listStaff(eventId: string, filters: StaffFilters, pagination: PageRequest, signal: AbortSignal): Promise<Page<StaffMember>> {
  const params = {
    ...pagination,
    search: filters.search.trim() || undefined,
    roleId: filters.roleId ?? undefined,
    room: filters.room.kind === 'room' ? filters.room.room : undefined,
    withoutRoom: filters.room.kind === 'none' ? true : undefined,
    attendance: filters.attendance ?? undefined,
  }
  return (await http.get<Page<StaffMember>>(`/events/${eventId}/staff`, { params, signal })).data
}

export async function addStaffMember(eventId: string, input: StaffInput): Promise<StaffMember> {
  return (await http.post<StaffMember>(`/events/${eventId}/staff`, input)).data
}

export async function updateStaffMember(eventId: string, memberId: string, input: StaffInput, expectedVersion: string): Promise<StaffMember> {
  return (await http.put<StaffMember>(`/events/${eventId}/staff/${memberId}`, { ...input, expectedVersion })).data
}

export async function registerAttendance(eventId: string, memberId: string, attendance: AttendanceStatus, expectedVersion: string): Promise<StaffMember> {
  return (await http.put<StaffMember>(`/events/${eventId}/staff/${memberId}/attendance`, { attendance, expectedVersion })).data
}

export async function removeStaffMember(eventId: string, memberId: string): Promise<void> {
  await http.delete(`/events/${eventId}/staff/${memberId}`)
}
