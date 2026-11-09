/** Função do catálogo global (GET /roles). */
export interface StaffRole {
  id: string
  name: string
  description: string | null
  version: string
  /** Alocações, em todos os eventos, que usam a função. */
  staffCount: number
}

export interface RoleInput {
  name: string
  description: string | null
}
