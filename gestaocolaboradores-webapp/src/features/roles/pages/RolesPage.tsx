import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Plus, Search } from 'lucide-react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { DataGridColumnHeader } from '../../../components/data-grid/data-grid-column-header'
import { PagedDataGrid } from '../../../components/PagedDataGrid'
import { RowActions } from '../../../components/RowActions'
import { Button } from '../../../components/ui/button'
import { Input } from '../../../components/ui/input'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { usePagedRemote } from '../../../hooks/useRemote'
import { RoleFormDialog } from '../components/RoleFormDialog'
import { deleteRole, listRoles } from '../services/rolesService'
import type { StaffRole } from '../types'

/** Catálogo global de funções usadas na alocação de colaboradores. */
export function RolesPage() {
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const roles = usePagedRemote(debouncedSearch, (pagination, signal) => listRoles(debouncedSearch, pagination, signal), 50)
  const [formOpen, setFormOpen] = useState(false)
  const [editing, setEditing] = useState<StaffRole | undefined>()
  const [removing, setRemoving] = useState<StaffRole | undefined>()

  const columns = useMemo<ColumnDef<StaffRole>[]>(
    () => [
      { id: 'name', header: 'Função', size: 260, cell: ({ row }) => <span className="font-medium">{row.original.name}</span> },
      {
        id: 'description',
        header: ({ column }) => <DataGridColumnHeader title="Descrição" column={column} />,
        size: 400,
        meta: { headerTitle: 'Descrição', headerClassName: 'hidden md:table-cell', cellClassName: 'hidden md:table-cell text-muted-foreground' },
        cell: ({ row }) => row.original.description ?? '—',
      },
      { id: 'staffCount', header: 'Em uso', size: 100, meta: { cellClassName: 'tabular-nums' }, cell: ({ row }) => row.original.staffCount },
      {
        id: 'actions',
        header: () => <span className="sr-only">Ações</span>,
        enableHiding: false,
        enablePinning: false,
        enableResizing: false,
        size: 56,
        cell: ({ row }) => (
          <RowActions
            label={`função ${row.original.name}`}
            deleteLabel="Excluir função"
            onEdit={() => {
              setEditing(row.original)
              setFormOpen(true)
            }}
            onDelete={() => setRemoving(row.original)}
          />
        ),
      },
    ],
    [],
  )

  return (
    <div className="flex flex-col gap-4">
      <header className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold">Funções</h1>
          <p className="text-sm text-muted-foreground">Catálogo usado ao alocar colaboradores em qualquer evento.</p>
        </div>
        <Button
          type="button"
          variant="primary"
          onClick={() => {
            setEditing(undefined)
            setFormOpen(true)
          }}
        >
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
        columns={columns}
        data={roles.data}
        loading={roles.status === 'loading'}
        error={roles.error}
        page={roles.page}
        pageSize={roles.pageSize}
        onPageChange={roles.setPage}
        onPageSizeChange={roles.setPageSize}
        onReload={roles.reload}
        emptyMessage={search ? 'Nenhuma função encontrada.' : 'Nenhuma função cadastrada. Use "Nova função".'}
      />

      <RoleFormDialog open={formOpen} onOpenChange={setFormOpen} role={editing} onSaved={roles.reload} />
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
