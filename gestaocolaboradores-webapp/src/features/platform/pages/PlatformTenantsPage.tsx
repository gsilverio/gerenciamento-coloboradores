import { useState } from 'react'
import type { ColumnDef, RowData, TableMeta } from '@tanstack/react-table'
import { Pencil, Plus, UserPlus } from 'lucide-react'
import { DataGridColumnHeader } from '../../../components/data-grid/data-grid-column-header'
import { PageHeader } from '../../../components/ListPage'
import { PagedDataGrid } from '../../../components/PagedDataGrid'
import { Button } from '../../../components/ui/button'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { usePagedRemote } from '../../../hooks/useRemote'
import { tenantRoles } from '../../auth/roles'
import { AddMemberDialog } from '../../tenant-members/components/AddMemberDialog'
import { CreateTenantDialog } from '../components/CreateTenantDialog'
import { EditTenantDialog } from '../components/EditTenantDialog'
import { PlatformTabs } from '../components/PlatformTabs'
import { addPlatformTenantMember, listPlatformTenants, type PlatformTenant } from '../services/platformService'

const dateFormatter = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeZone: 'America/Sao_Paulo' })

/**
 * Empresas da plataforma (somente administrador da plataforma): criar empresa com o primeiro responsável e, como
 * suporte, incluir usuário com qualquer papel. A plataforma não vê os dados de negócio das empresas.
 */
export function PlatformTenantsPage() {
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const tenants = usePagedRemote(debouncedSearch, (pagination, signal) => listPlatformTenants(debouncedSearch, pagination, signal))
  const [creating, setCreating] = useState(false)
  const [addingTo, setAddingTo] = useState<PlatformTenant | undefined>()
  const [editing, setEditing] = useState<PlatformTenant | undefined>()

  const tableMeta: TableMeta<PlatformTenant> = { platformTenants: { addMember: setAddingTo, edit: setEditing } }

  return (
    <div className="flex flex-col gap-4">
      <PageHeader
        title="Plataforma"
        description="Os dados de cada empresa ficam visíveis só para quem tem acesso a ela."
        refreshing={tenants.status === 'loading'}
        onRefresh={tenants.reload}
      />
      <div data-tour="platform-tabs">
        <PlatformTabs />
      </div>

      <PagedDataGrid
        storageKey="gestao-colaboradores:platform-tenants-grid-columns"
        label="Empresas"
        noun="empresas"
        columns={tenantColumns}
        meta={tableMeta}
        data={tenants.data}
        loading={tenants.status === 'loading'}
        error={tenants.error}
        page={tenants.page}
        pageSize={tenants.pageSize}
        onPageChange={tenants.setPage}
        onPageSizeChange={tenants.setPageSize}
        onReload={tenants.reload}
        hideReload
        actions={
          <Button data-tour="new-tenant" type="button" variant="primary" size="md" onClick={() => setCreating(true)}>
            <Plus /> Nova empresa
          </Button>
        }
        search={{ value: search, onChange: setSearch, placeholder: 'Buscar pelo identificador' }}
        rowClassName={(tenant) => (tenant.isActive ? undefined : 'text-muted-foreground')}
        emptyMessage={search ? 'Nenhuma empresa encontrada.' : 'Nenhuma empresa cadastrada. Use "Nova empresa".'}
      />

      <CreateTenantDialog open={creating} onOpenChange={setCreating} onSaved={tenants.reload} />
      <EditTenantDialog tenant={editing} onClose={() => setEditing(undefined)} onSaved={tenants.reload} />
      <AddMemberDialog
        open={addingTo !== undefined}
        onOpenChange={(open) => !open && setAddingTo(undefined)}
        tenantName={addingTo?.name ?? ''}
        allowedRoles={tenantRoles}
        onSubmit={(input) => (addingTo ? addPlatformTenantMember(addingTo.id, input) : Promise.resolve())}
        onSaved={tenants.reload}
      />
    </div>
  )
}

/** Contexto da grade de empresas, lido pelas células via `table.options.meta.platformTenants`. */
interface PlatformTenantsTableContext {
  addMember: (tenant: PlatformTenant) => void
  edit: (tenant: PlatformTenant) => void
}

declare module '@tanstack/react-table' {
  interface TableMeta<TData extends RowData> {
    platformTenants?: PlatformTenantsTableContext
  }
}

const tenantColumns: ColumnDef<PlatformTenant>[] = [
  {
    id: 'name',
    header: ({ column }) => <DataGridColumnHeader title="Empresa" column={column} />,
    meta: { headerTitle: 'Empresa' },
    size: 300,
    cell: ({ row }) => (
      <span className="block min-w-0">
        <span className="block truncate font-medium">{row.original.name}</span>
        <span className="block truncate font-mono text-xs text-muted-foreground">{row.original.slug}</span>
      </span>
    ),
  },
  {
    id: 'status',
    header: ({ column }) => <DataGridColumnHeader title="Situação" column={column} />,
    meta: { headerTitle: 'Situação' },
    size: 120,
    cell: ({ row }) => (
      <span className="inline-flex items-center gap-1.5">
        <span aria-hidden="true" className={`size-2 rounded-full ${row.original.isActive ? 'bg-success' : 'bg-muted-foreground'}`} />
        {row.original.isActive ? 'Ativa' : 'Inativa'}
      </span>
    ),
  },
  {
    id: 'memberCount',
    header: ({ column }) => <DataGridColumnHeader title="Usuários" column={column} />,
    meta: { headerTitle: 'Usuários', cellClassName: 'tabular-nums' },
    size: 100,
    cell: ({ row }) => row.original.memberCount,
  },
  {
    id: 'createdAt',
    header: ({ column }) => <DataGridColumnHeader title="Criada em" column={column} />,
    meta: { headerTitle: 'Criada em', headerClassName: 'hidden md:table-cell', cellClassName: 'hidden md:table-cell text-muted-foreground' },
    size: 120,
    cell: ({ row }) => dateFormatter.format(new Date(row.original.createdAt)),
  },
  {
    id: 'actions',
    header: () => <span className="sr-only">Opções</span>,
    enableHiding: false,
    enablePinning: false,
    enableResizing: false,
    size: 96,
    meta: { headerTitle: 'Opções', cellClassName: 'text-center' },
    cell: ({ row, table }) => {
      const ctx = table.options.meta?.platformTenants
      if (!ctx) return null
      const tenant = row.original
      return (
        <span className="inline-flex items-center gap-1" onKeyDown={(event) => event.stopPropagation()}>
          <Button
            type="button"
            variant="ghost"
            mode="icon"
            size="icon"
            className="size-9 text-muted-foreground hover:bg-primary/10 hover:text-primary"
            aria-label={`Editar empresa ${tenant.name}`}
            title="Editar empresa"
            onClick={() => ctx.edit(tenant)}
          >
            <Pencil />
          </Button>
          <Button
            type="button"
            variant="ghost"
            mode="icon"
            size="icon"
            className="size-9 text-muted-foreground hover:bg-primary/10 hover:text-primary"
            aria-label={`Incluir usuário em ${tenant.name}`}
            title="Incluir usuário"
            onClick={() => ctx.addMember(tenant)}
          >
            <UserPlus />
          </Button>
        </span>
      )
    },
  },
]
