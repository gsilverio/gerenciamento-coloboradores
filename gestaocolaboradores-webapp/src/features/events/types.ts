export type AttendanceStatus = 'Pending' | 'Present' | 'Absent'

export const attendanceLabels: Record<AttendanceStatus, string> = {
  Pending: 'Não informado',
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
  allocatedCount: number
  /** Colaboradores sem função (pré-cadastros importados). */
  withoutRoleCount: number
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
  /** Vazio em pré-cadastros importados até a função ser atribuída. */
  roleId: string | null
  roleName: string | null
  room: string | null
  attendance: AttendanceStatus
  /** Alocação confirmada (coluna "Alocado"). */
  allocated: boolean
  notes: string | null
  version: string
  /** Cadastro da base de origem, quando vinculado pela base. */
  collaboratorId: string | null
}

export interface StaffInput {
  fullName: string
  cpf: string
  roleId: string | null
  room: string | null
  notes: string | null
}

/** Filtro de função: todas, uma função específica ou somente sem função. */
export type RoleFilter = { kind: 'all' } | { kind: 'role'; id: string } | { kind: 'none' }

/** Filtro de sala: todas, uma sala específica ou somente sem sala. */
export type RoomFilter = { kind: 'all' } | { kind: 'room'; room: string } | { kind: 'none' }

export interface StaffFilters {
  search: string
  role: RoleFilter
  room: RoomFilter
  attendance: AttendanceStatus | null
  allocated: boolean | null
}

/** Linha não importada (GET resultado de POST /events/{id}/staff/import). */
export interface ImportIssue {
  row: number
  name: string | null
  reason: string
}

export interface ImportResult {
  imported: number
  skipped: number
  invalid: number
  issues: ImportIssue[]
}
