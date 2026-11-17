import { useState } from 'react'
import type { ColumnDef, RowData, TableMeta } from '@tanstack/react-table'
import { KeyRound, MoreHorizontal, UserCog } from 'lucide-react'
import { DataGridColumnHeader } from '../../../components/data-grid/data-grid-column-header'
import { PagedDataGrid } from '../../../components/PagedDataGrid'
import { Button } from '../../../components/ui/button'
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '../../../components/ui/dropdown-menu'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { usePagedRemote } from '../../../hooks/useRemote'
import { useAuth } from '../../auth/hooks/useAuth'
import { tenantRoleLabels } from '../../auth/roles'
import { ResetPasswordDialog } from '../../tenant-members/components/ResetPasswordDialog'
import { EditPlatformUserDialog } from '../components/EditPlatformUserDialog'
import { PlatformTabs } from '../components/PlatformTabs'
import { listPlatformUsers, resetPlatformUserPassword, type PlatformUser } from '../services/platformService'

/**
 * Usuários de todas as empresas (somente administrador da plataforma): situação global, vínculos por empresa,
 * senha provisória (inclusive para quem acessa várias empresas) e administração da plataforma.
 */
export function PlatformUsersPage() {
  const { state } = useAuth()
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const users = usePagedRemote(debouncedSearch, (pagination, signal) => listPlatformUsers(debouncedSearch, pagination, signal))
  const [editing, setEditing] = useState<PlatformUser | undefined>()
  const [resetting, setResetting] = useState<PlatformUser | undefined>()
  const currentUserId = state.status === 'authenticated' ? state.user.id : null

  const tableMeta: TableMeta<PlatformUser> = {
    platformUsers: { currentUserId, edit: setEditing, resetPassword: setResetting },
  }

  return (
    <div className="flex flex-col gap-4">
      <header>
        <h1 className="text-xl font-semibold">Plataforma</h1>
        <p className="text-sm text-muted-foreground">Suporte a usuários de qualquer empresa. Inclusão de usuários é feita pela empresa, na aba Empresas.</p>
      </header>
      <PlatformTabs />

      <PagedDataGrid
        storageKey="gestao-colaboradores:platform-users-grid-columns"
        label="Usuários da plataforma"
        noun="usuários"
        columns={userColumns}
        meta={tableMeta}
        data={users.data}
        loading={users.status === 'loading'}
        error={users.error}
        page={users.page}
        pageSize={users.pageSize}
        onPageChange={users.setPage}
        onPageSizeChange={users.setPageSize}
        onReload={users.reload}
        search={{ value: search, onChange: setSearch, placeholder: 'Buscar por e-mail' }}
        rowClassName={(user) => (user.isActive ? undefined : 'text-muted-foreground')}
        emptyMessage={search ? 'Nenhum usuário encontrado.' : 'Nenhum usuário cadastrado.'}
      />

      <EditPlatformUserDialog user={editing} isSelf={editing?.id === currentUserId} onClose={() => setEditing(undefined)} onSaved={users.reload} />
      <ResetPasswordDialog
        member={resetting}
        onSubmit={(password) => (resetting ? resetPlatformUserPassword(resetting.id, password) : Promise.resolve())}
        onClose={() => setResetting(undefined)}
        onSaved={users.reload}
      />
    </div>
  )
}

/** Contexto da grade, lido pelas células via `table.options.meta.platformUsers`. */
interface PlatformUsersTableContext {
  currentUserId: string | null
  edit: (user: PlatformUser) => void
  resetPassword: (user: PlatformUser) => void
}

declare module '@tanstack/react-table' {
  interface TableMeta<TData extends RowData> {
    platformUsers?: PlatformUsersTableContext
  }
}

const userColumns: ColumnDef<PlatformUser>[] = [
  {
    id: 'name',
    header: ({ column }) => <DataGridColumnHeader title="Usuário" column={column} />,
    meta: { headerTitle: 'Usuário' },
    size: 300,
    cell: ({ row }) => (
      <span className="block min-w-0">
        <span className="block truncate font-medium">
          {row.original.displayName}
          {row.original.isPlatformAdmin && <span className="ml-2 rounded bg-soft px-1.5 py-0.5 text-xs font-medium text-brand-strong">Plataforma</span>}
        </span>
        <span className="block truncate text-xs text-muted-foreground">{row.original.email}</span>
      </span>
    ),
  },
  {
    id: 'status',
    header: ({ column }) => <DataGridColumnHeader title="Situação" column={column} />,
    meta: { headerTitle: 'Situação' },
    size: 200,
    cell: ({ row }) => (
      <span className="flex flex-col">
        <span className="inline-flex items-center gap-1.5">
          <span aria-hidden="true" className={`size-2 rounded-full ${row.original.isActive ? 'bg-success' : 'bg-muted-foreground'}`} />
          {row.original.isActive ? 'Ativo' : 'Desativado'}
        </span>
        {row.original.isLockedOut && <span className="text-xs text-danger">Bloqueado por tentativas</span>}
        {row.original.mustChangePassword && <span className="text-xs text-warning">Troca de senha pendente</span>}
      </span>
    ),
  },
  {
    id: 'memberships',
    header: ({ column }) => <DataGridColumnHeader title="Empresas" column={column} />,
    meta: { headerTitle: 'Empresas', headerClassName: 'hidden md:table-cell', cellClassName: 'hidden md:table-cell' },
    size: 340,
    cell: ({ row }) =>
      row.original.memberships.length === 0 ? (
        <span className="text-muted-foreground">Nenhuma</span>
      ) : (
        <ul className="flex flex-col gap-0.5">
          {row.original.memberships.map((membership) => (
            <li key={membership.membershipId} className={membership.isActive && membership.tenantIsActive ? undefined : 'text-muted-foreground line-through'}>
              {membership.tenantName} · {tenantRoleLabels[membership.role]}
              {!membership.isActive && <span className="sr-only"> (sem acesso)</span>}
            </li>
          ))}
        </ul>
      ),
  },
  {
    id: 'actions',
    header: () => <span className="sr-only">Ações</span>,
    enableHiding: false,
    enablePinning: false,
    enableResizing: false,
    size: 56,
    meta: { cellClassName: 'text-center' },
    cell: ({ row, table }) => {
      const ctx = table.options.meta?.platformUsers
      if (!ctx) return null
      const user = row.original
      return (
        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button
              type="button"
              variant="ghost"
              mode="icon"
              size="icon"
              className="size-9 text-muted-foreground"
              aria-label={`Ações de ${user.displayName}`}
              onKeyDown={(event) => event.stopPropagation()}
            >
              <MoreHorizontal />
            </Button>
          </DropdownMenuTrigger>
          <DropdownMenuContent align="end" className="w-56">
            <DropdownMenuItem className="min-h-10 cursor-pointer gap-3" onSelect={() => ctx.edit(user)}>
              <UserCog aria-hidden="true" className="text-muted-foreground" /> Editar usuário e empresas
            </DropdownMenuItem>
            {user.id !== ctx.currentUserId && (
              <DropdownMenuItem className="min-h-10 cursor-pointer gap-3" onSelect={() => ctx.resetPassword(user)}>
                <KeyRound aria-hidden="true" className="text-muted-foreground" /> Redefinir senha
              </DropdownMenuItem>
            )}
          </DropdownMenuContent>
        </DropdownMenu>
      )
    },
  },
]
