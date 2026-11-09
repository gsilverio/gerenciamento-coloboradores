export type AttendanceStatus = 'Pending' | 'Present' | 'Absent'

export const attendanceLabels: Record<AttendanceStatus, string> = {
  Pending: 'Pendente',
  Present: 'Presente',
  Absent: 'Ausente',
}

export const attendanceStatuses = Object.keys(attendanceLabels) as AttendanceStatus[]

/** Evento com totais (GET /events, GET /events/{id}). */
export interface EventSummary {
  id: string
  name: string
  /** YYYY-MM-DD */
  date: string
  location: string | null
  version: string
  /** Salas distintas informadas nos colaboradores. */
  roomCount: number
  staffCount: number
  presentCount: number
  absentCount: number
  pendingCount: number
}

export interface EventInput {
  name: string
  date: string
  location: string | null
}

/** Opção de função para seleção (do catálogo em /roles). */
export interface RoleOption {
  id: string
  name: string
}

/** Sala já usada no evento (GET /events/{id}/staff/rooms). */
export interface StaffRoom {
  room: string
  staffCount: number
}

export interface StaffMember {
  id: string
  fullName: string
  /** 11 dígitos, sem máscara. */
  cpf: string
  roleId: string
  roleName: string
  room: string | null
  attendance: AttendanceStatus
  notes: string | null
  version: string
}

export interface StaffInput {
  fullName: string
  cpf: string
  roleId: string
  room: string | null
  notes: string | null
}

/** Filtro de sala: todas, uma sala específica ou somente sem sala. */
export type RoomFilter = { kind: 'all' } | { kind: 'room'; room: string } | { kind: 'none' }

export interface StaffFilters {
  search: string
  roleId: string | null
  room: RoomFilter
  attendance: AttendanceStatus | null
}
