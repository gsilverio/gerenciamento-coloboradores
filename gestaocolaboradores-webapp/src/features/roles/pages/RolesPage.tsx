import { useState } from 'react'
import type { ColumnDef, RowData, TableMeta } from '@tanstack/react-table'
import { Plus, Search, Trash2 } from 'lucide-react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { DataGridColumnHeader } from '../../../components/data-grid/data-grid-column-header'
import { PagedDataGrid } from '../../../components/PagedDataGrid'
import { Button } from '../../../components/ui/button'
import { Input } from '../../../components/ui/input'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { usePagedRemote } from '../../../hooks/useRemote'
import { toApiError } from '../../../services/http'
import { EditableCell } from '../../../components/EditableCell'
import { RoleFormDialog } from '../components/RoleFormDialog'
import { deleteRole, listRoles, updateRole } from '../services/rolesService'
import type { StaffRole } from '../types'

/** Função salva na grade enquanto a consulta ainda traz a versão anterior (evita 409 ao editar duas vezes seguidas). */
interface SavedRole {
  baseVersion: string
  role: StaffRole
}

/**
 * Catálogo global de funções usadas na alocação de colaboradores. Mesmo comportamento da lista de colaboradores
 * do evento: nome e descrição editados na própria célula (duplo clique, Enter ou F2) e remoção pela lixeira da linha.
 */
export function RolesPage() {
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const roles = usePagedRemote(debouncedSearch, (pagination, signal) => listRoles(debouncedSearch, pagination, signal))
  const [formOpen, setFormOpen] = useState(false)
  const [removing, setRemoving] = useState<StaffRole | undefined>()
  const [saved, setSaved] = useState<ReadonlyMap<string, SavedRole>>(new Map())

  // A versão salva vale só enquanto a consulta ainda devolve a versão que ela substituiu.
  const current = (role: StaffRole): StaffRole => {
    const entry = saved.get(role.id)
    return entry && entry.baseVersion === role.version ? entry.role : role
  }
  const data = roles.data && { ...roles.data, items: roles.data.items.map(current) }

  /** Salva um campo editado na grade; devolve a mensagem para a célula (validação, nome duplicado ou conflito) ou null. */
  const saveField = async (role: StaffRole, fields: Partial<Pick<StaffRole, 'name' | 'description'>>): Promise<string | null> => {
    const base = current(role)
    try {
      const updated = await updateRole(role.id, { name: base.name, description: base.description, ...fields }, base.version)
      setSaved((previous) => new Map(previous).set(role.id, { baseVersion: role.version, role: updated }))
      return null
    } catch (reason) {
      return toApiError(reason).message
    }
  }

  // Dados que mudam a cada render chegam às células pelo meta da tabela; as colunas ficam estáveis
  // para não remontar as células e perder uma edição em andamento.
  const tableMeta: TableMeta<StaffRole> = { roles: { saveField, remove: setRemoving } }

  return (
    <div className="flex flex-col gap-4">
      <header className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold">Funções</h1>
          <p className="text-sm text-muted-foreground">Catálogo usado ao alocar colaboradores em qualquer evento. Dê dois cliques em um campo para editar.</p>
        </div>
        <Button type="button" variant="primary" onClick={() => setFormOpen(true)}>
          <Plus /> Nova função
        </Button>
      </header>

      <div className="relative w-full sm:w-72">
        <Search aria-hidden="true" className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
        <Input aria-label="Buscar função" placeholder="Buscar função" className="pl-9" value={search} onChange={(e) => setSearch(e.target.value)} />
      </div>

      <PagedDataGrid
        storageKey="gestao-colaboradores:roles-grid-columns"
        label="Funções"
        noun="funções"
        columns={roleColumns}
        meta={tableMeta}
        data={data}
        loading={roles.status === 'loading'}
        error={roles.error}
        page={roles.page}
        pageSize={roles.pageSize}
        onPageChange={roles.setPage}
        onPageSizeChange={roles.setPageSize}
        onReload={roles.reload}
        emptyMessage={search ? 'Nenhuma função encontrada.' : 'Nenhuma função cadastrada. Use "Nova função".'}
      />

      <RoleFormDialog open={formOpen} onOpenChange={setFormOpen} onSaved={roles.reload} />
      <ConfirmDialog
        open={removing !== undefined}
        onOpenChange={(open) => !open && setRemoving(undefined)}
        title="Excluir função"
        description={removing ? `A função "${removing.name}" será excluída. Funções em uso por colaboradores não podem ser excluídas.` : ''}
        confirmLabel="Excluir"
        onConfirm={async () => {
          if (!removing) return
          await deleteRole(removing.id)
          roles.reload()
        }}
      />
    </div>
  )
}

/** Contexto da grade de funções, lido pelas células via `table.options.meta.roles`. */
interface RolesTableContext {
  saveField: (role: StaffRole, fields: Partial<Pick<StaffRole, 'name' | 'description'>>) => Promise<string | null>
  remove: (role: StaffRole) => void
}

declare module '@tanstack/react-table' {
  interface TableMeta<TData extends RowData> {
    roles?: RolesTableContext
  }
}

function contextOf(meta: TableMeta<StaffRole> | undefined): RolesTableContext {
  if (!meta?.roles) throw new Error('Grade de funções sem contexto (meta.roles).')
  return meta.roles
}

/** Colunas estáveis (definidas uma vez; o estado das células é preservado entre renders). */
const roleColumns: ColumnDef<StaffRole>[] = [
  {
    id: 'name',
    header: ({ column }) => <DataGridColumnHeader title="Função" column={column} />,
    meta: { headerTitle: 'Função' },
    size: 300,
    cell: ({ row, table }) => {
      const ctx = contextOf(table.options.meta)
      return (
        <EditableCell
          label={`Nome da função ${row.original.name}`}
          value={row.original.name}
          maxLength={80}
          lines={2}
          disabled={false}
          validate={(value) => (value === '' ? 'Informe o nome da função.' : null)}
          onSave={(value) => ctx.saveField(row.original, { name: value })}
          display={<span className="font-medium">{row.original.name}</span>}
        />
      )
    },
  },
  {
    id: 'description',
    header: ({ column }) => <DataGridColumnHeader title="Descrição" column={column} />,
    size: 420,
    meta: { headerTitle: 'Descrição', headerClassName: 'hidden md:table-cell', cellClassName: 'hidden md:table-cell text-muted-foreground' },
    cell: ({ row, table }) => {
      const ctx = contextOf(table.options.meta)
      return (
        <EditableCell
          label={`Descrição da função ${row.original.name}`}
          value={row.original.description ?? ''}
          maxLength={300}
          lines={2}
          multiline
          disabled={false}
          onSave={(value) => ctx.saveField(row.original, { description: value || null })}
        />
      )
    },
  },
  {
    id: 'actions',
    header: () => <span className="sr-only">Excluir</span>,
    enableHiding: false,
    enablePinning: false,
    size: 52,
    enableResizing: false,
    meta: { cellClassName: 'text-center' },
    cell: ({ row, table }) => {
      const ctx = contextOf(table.options.meta)
      return (
        <Button
          type="button"
          variant="ghost"
          mode="icon"
          size="icon"
          className="size-9 text-muted-foreground hover:bg-danger/10 hover:text-danger"
          aria-label={`Excluir função ${row.original.name}`}
          onClick={(event) => {
            event.stopPropagation()
            ctx.remove(row.original)
          }}
          onKeyDown={(event) => event.stopPropagation()}
        >
          <Trash2 />
        </Button>
      )
    },
  },
]
