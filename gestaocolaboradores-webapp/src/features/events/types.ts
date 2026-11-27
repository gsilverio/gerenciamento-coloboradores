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
  /** Salas cadastradas; sem nenhuma cadastrada, salas distintas digitadas nos colaboradores. */
  roomCount: number
  /** Soma dos participantes das salas cadastradas. */
  participantCount: number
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
  /** Salas cadastradas junto com o evento (só na criação). */
  rooms?: EventRoomInput[]
}

export type RoomServiceType = 'Regular' | 'Specialized'

export const roomServiceLabels: Record<RoomServiceType, string> = {
  Regular: 'Regular',
  Specialized: 'Especializado',
}

/** Vagas de uma função na sala. */
export interface RoomPosition {
  roleId: string
  roleName: string
  quantity: number
  /** Pessoas da sala com essa função. */
  filled: number
}

/** Sala cadastrada no evento (GET /events/{id}/rooms). */
export interface EventRoom {
  id: string
  number: string
  participants: number | null
  block: string | null
  floor: string | null
  serviceType: RoomServiceType
  notes: string | null
  version: string
  positions: RoomPosition[]
  staff: { id: string; fullName: string; roleId: string | null; roleName: string | null }[]
}

/** Vagas do evento fora de salas (GET/PUT /events/{id}/positions). */
export interface EventPositions {
  positions: RoomPosition[]
  /** Versão do evento. */
  version: string
}

/** Registro do histórico da sala (GET /events/{id}/rooms/{roomId}/history). */
export interface RoomHistoryEntry {
  id: string
  /** Instante ISO. */
  occurredAt: string
  actorName: string
  action: 'RoomCreated' | 'RoomChanged' | 'PositionAdded' | 'PositionChanged' | 'PositionRemoved' | 'RoomDeleted' | 'StaffEntered' | 'StaffLeft' | 'StaffChanged'
  /** Número da sala na época. */
  roomNumber: string
  /** Campo alterado; nas vagas, o nome da função. */
  field: string | null
  oldValue: string | null
  newValue: string | null
  staffName: string | null
  staffCpf: string | null
}

export interface EventRoomInput {
  number: string
  participants: number | null
  block: string | null
  floor: string | null
  serviceType: RoomServiceType
  notes: string | null
  /** Ausente: vagas padrão (1 Chefe de sala e 1 Fiscal de sala). */
  positions?: { roleId: string; quantity: number }[]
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
  /** Está entre as salas cadastradas do evento. */
  registered: boolean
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
  /** A sala digitada não está entre as cadastradas no evento. */
  roomUnregistered: boolean
  /** Funções de interesse do cadastro da base, em ordem; independentes da função no evento. */
  preferredRoles: RoleOption[]
  isFavorite: boolean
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

/** Filtro de sala: todas, uma sala específica somente sem sala ou somente salas não cadastradas. */
export type RoomFilter = { kind: 'all' } | { kind: 'room'; room: string } | { kind: 'none' } | { kind: 'unregistered' }

export interface StaffFilters {
  search: string
  role: RoleFilter
  room: RoomFilter
  attendance: AttendanceStatus | null
  allocated: boolean | null
}
