import { http } from '../../../services/http'
import type { Page } from '../../../types/pagination'
import type { AttendanceStatus, EventInput, EventPositions, EventRoom, EventRoomInput, EventSummary, RoomHistoryEntry, RoleOption, StaffFilters, StaffInput, StaffMember, StaffRoom } from '../types'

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

// Salas do evento

/** Todas as salas cadastradas, com vagas e pessoas. */
export function listEventRooms(eventId: string, signal: AbortSignal): Promise<EventRoom[]> {
  return fetchAllPages<EventRoom>(`/events/${eventId}/rooms`, signal)
}

export async function createEventRoom(eventId: string, input: EventRoomInput): Promise<EventRoom> {
  return (await http.post<EventRoom>(`/events/${eventId}/rooms`, input)).data
}

export async function updateEventRoom(eventId: string, roomId: string, room: EventRoomInput, expectedVersion: string): Promise<EventRoom> {
  return (await http.put<EventRoom>(`/events/${eventId}/rooms/${roomId}`, { room, expectedVersion })).data
}

export async function deleteEventRoom(eventId: string, roomId: string): Promise<void> {
  await http.delete(`/events/${eventId}/rooms/${roomId}`)
}

/** Página de salas para a listagem, com busca pelo número. */
export async function listEventRoomsPage(eventId: string, search: string, pagination: PageRequest, signal: AbortSignal): Promise<Page<EventRoom>> {
  const params = { ...pagination, search: search.trim() || undefined }
  return (await http.get<Page<EventRoom>>(`/events/${eventId}/rooms`, { params, signal })).data
}

/** Histórico da sala, do mais recente ao mais antigo; `count` primeiros registros (até 100). */
export async function listRoomHistory(eventId: string, roomId: string, count: number, signal: AbortSignal): Promise<Page<RoomHistoryEntry>> {
  return (await http.get<Page<RoomHistoryEntry>>(`/events/${eventId}/rooms/${roomId}/history`, { params: { page: 1, pageSize: Math.min(count, 100) }, signal })).data
}

/** Cadastra as salas já digitadas nas pessoas que ainda não existem. */
export async function createRoomsFromStaff(eventId: string): Promise<number> {
  return (await http.post<{ created: number }>(`/events/${eventId}/rooms/from-staff`)).data.created
}

// Vagas sem sala

export async function getEventPositions(eventId: string, signal: AbortSignal): Promise<EventPositions> {
  return (await http.get<EventPositions>(`/events/${eventId}/positions`, { signal })).data
}

/** Substitui a lista de vagas sem sala. */
export async function updateEventPositions(eventId: string, positions: { roleId: string; quantity: number }[], expectedVersion: string): Promise<EventPositions> {
  return (await http.put<EventPositions>(`/events/${eventId}/positions`, { positions, expectedVersion })).data
}

// Colaboradores do evento

export async function listStaff(eventId: string, filters: StaffFilters, pagination: PageRequest, signal: AbortSignal): Promise<Page<StaffMember>> {
  const params = {
    ...pagination,
    search: filters.search.trim() || undefined,
    roleId: filters.role.kind === 'role' ? filters.role.id : undefined,
    withoutRole: filters.role.kind === 'none' ? true : undefined,
    room: filters.room.kind === 'room' ? filters.room.room : undefined,
    withoutRoom: filters.room.kind === 'none' ? true : undefined,
    unregisteredRoom: filters.room.kind === 'unregistered' ? true : undefined,
    attendance: filters.attendance ?? undefined,
    allocated: filters.allocated ?? undefined,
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

export async function registerAllocation(eventId: string, memberId: string, allocated: boolean, expectedVersion: string): Promise<StaffMember> {
  return (await http.put<StaffMember>(`/events/${eventId}/staff/${memberId}/allocation`, { allocated, expectedVersion })).data
}

/** Todos os colaboradores do evento com os filtros atuais (visualização por função), em páginas de 100. */
export async function listAllStaff(eventId: string, filters: StaffFilters, signal: AbortSignal): Promise<StaffMember[]> {
  const members: StaffMember[] = []
  for (let page = 1; ; page++) {
    const result = await listStaff(eventId, filters, { page, pageSize: 100 }, signal)
    members.push(...result.items)
    if (!result.hasNextPage) return members
  }
}

/** Baixa a planilha completa do evento; o nome vem do cabeçalho Content-Disposition. */
export async function exportStaff(eventId: string): Promise<{ blob: Blob; fileName: string }> {
  const response = await http.get<Blob>(`/events/${eventId}/staff/export`, { responseType: 'blob', timeout: 60_000 })
  const disposition = String(response.headers['content-disposition'] ?? '')
  const match = /filename\*=UTF-8''([^;]+)|filename="?([^";]+)"?/i.exec(disposition)
  const fileName = decodeURIComponent(match?.[1] ?? match?.[2] ?? 'colaboradores.xlsx')
  return { blob: response.data, fileName }
}

export async function removeStaffMember(eventId: string, memberId: string): Promise<void> {
  await http.delete(`/events/${eventId}/staff/${memberId}`)
}
