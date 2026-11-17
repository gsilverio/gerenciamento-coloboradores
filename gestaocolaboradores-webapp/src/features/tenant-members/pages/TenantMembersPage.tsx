import { useState } from 'react'
import type { ColumnDef, RowData, TableMeta } from '@tanstack/react-table'
import { KeyRound, MoreHorizontal, Plus, UserCog } from 'lucide-react'
import { DataGridColumnHeader } from '../../../components/data-grid/data-grid-column-header'
import { PagedDataGrid } from '../../../components/PagedDataGrid'
import { Button } from '../../../components/ui/button'
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '../../../components/ui/dropdown-menu'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { usePagedRemote } from '../../../hooks/useRemote'
import { useAuth } from '../../auth/hooks/useAuth'
import { tenantRoleLabels, tenantRoles } from '../../auth/roles'
import { AddMemberDialog } from '../components/AddMemberDialog'
import { EditMemberDialog } from '../components/EditMemberDialog'
import { ResetPasswordDialog } from '../components/ResetPasswordDialog'
import { addTenantMember, listTenantMembers, resetTenantMemberPassword } from '../services/tenantMembersService'
import type { TenantMember } from '../types'

const dateFormatter = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeZone: 'America/Sao_Paulo' })

/**
 * Usuários da empresa ativa (Responsável e Administrador). O Responsável inclui qualquer papel, muda papéis e
 * desativa qualquer usuário; o Administrador só inclui e gerencia Membros. A API confere tudo de novo.
 */
export function TenantMembersPage() {
  const { state } = useAuth()
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const members = usePagedRemote(debouncedSearch, (pagination, signal) => listTenantMembers(debouncedSearch, pagination, signal))
  const [adding, setAdding] = useState(false)
  const [editing, setEditing] = useState<TenantMember | undefined>()
  const [resetting, setResetting] = useState<TenantMember | undefined>()
  if (state.status !== 'authenticated' || !state.user.activeTenant) return null
  const { user } = state
  const tenant = state.user.activeTenant
  const isOwner = tenant.role === 'Owner'

  const tableMeta: TableMeta<TenantMember> = {
    members: {
      // Admin só gerencia Membros; ninguém redefine a própria senha por aqui (usa "Trocar senha").
      canManage: (member) => isOwner || member.role === 'Member',
      canResetPassword: (member) => (isOwner || member.role === 'Member') && member.userId !== user.id,
      edit: setEditing,
      resetPassword: setResetting,
    },
  }

  return (
    <div className="flex flex-col gap-4">
      <header className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold">Usuários</h1>
          <p className="text-sm text-muted-foreground">
            Quem acessa {tenant.name}. {isOwner ? 'Como responsável, você gerencia todos os papéis.' : 'Como administrador, você gerencia usuários com papel Membro.'}
          </p>
        </div>
        <Button type="button" variant="primary" onClick={() => setAdding(true)}>
          <Plus /> Incluir usuário
        </Button>
      </header>

      <PagedDataGrid
        storageKey="gestao-colaboradores:tenant-members-grid-columns"
        label="Usuários da empresa"
        noun="usuários"
        columns={memberColumns}
        meta={tableMeta}
        data={members.data}
        loading={members.status === 'loading'}
        error={members.error}
        page={members.page}
        pageSize={members.pageSize}
        onPageChange={members.setPage}
        onPageSizeChange={members.setPageSize}
        onReload={members.reload}
        search={{ value: search, onChange: setSearch, placeholder: 'Buscar por e-mail' }}
        rowClassName={(member) => (member.isActive ? undefined : 'text-muted-foreground')}
        emptyMessage={search ? 'Nenhum usuário encontrado.' : 'Nenhum usuário nesta empresa.'}
      />

      <AddMemberDialog
        open={adding}
        onOpenChange={setAdding}
        tenantName={tenant.name}
        allowedRoles={isOwner ? tenantRoles : ['Member']}
        onSubmit={addTenantMember}
        onSaved={members.reload}
      />
      <EditMemberDialog member={editing} canChangeRole={isOwner} tenantName={tenant.name} onClose={() => setEditing(undefined)} onSaved={members.reload} />
      <ResetPasswordDialog
        member={resetting}
        onSubmit={(password) => (resetting ? resetTenantMemberPassword(resetting.membershipId, password) : Promise.resolve())}
        onClose={() => setResetting(undefined)}
        onSaved={members.reload}
      />
    </div>
  )
}

/** Contexto da grade de usuários, lido pelas células via `table.options.meta.members`. */
interface MembersTableContext {
  canManage: (member: TenantMember) => boolean
  canResetPassword: (member: TenantMember) => boolean
  edit: (member: TenantMember) => void
  resetPassword: (member: TenantMember) => void
}

declare module '@tanstack/react-table' {
  interface TableMeta<TData extends RowData> {
    members?: MembersTableContext
  }
}

function contextOf(meta: TableMeta<TenantMember> | undefined): MembersTableContext {
  if (!meta?.members) throw new Error('Grade de usuários sem contexto (meta.members).')
  return meta.members
}

/** Colunas estáveis; as permissões chegam pelo meta da tabela. */
const memberColumns: ColumnDef<TenantMember>[] = [
  {
    id: 'name',
    header: ({ column }) => <DataGridColumnHeader title="Usuário" column={column} />,
    meta: { headerTitle: 'Usuário' },
    size: 320,
    cell: ({ row }) => (
      <span className="block min-w-0">
        <span className="block truncate font-medium">{row.original.displayName}</span>
        <span className="block truncate text-xs text-muted-foreground">{row.original.email}</span>
      </span>
    ),
  },
  {
    id: 'role',
    header: ({ column }) => <DataGridColumnHeader title="Papel" column={column} />,
    meta: { headerTitle: 'Papel' },
    size: 150,
    cell: ({ row }) => tenantRoleLabels[row.original.role],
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
          {row.original.isActive ? 'Ativo' : 'Sem acesso'}
        </span>
        {row.original.mustChangePassword && <span className="text-xs text-warning">Troca de senha pendente</span>}
      </span>
    ),
  },
  {
    id: 'createdAt',
    header: ({ column }) => <DataGridColumnHeader title="Incluído em" column={column} />,
    meta: { headerTitle: 'Incluído em', headerClassName: 'hidden md:table-cell', cellClassName: 'hidden md:table-cell text-muted-foreground' },
    size: 130,
    cell: ({ row }) => dateFormatter.format(new Date(row.original.createdAt)),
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
      const ctx = contextOf(table.options.meta)
      const member = row.original
      const canManage = ctx.canManage(member)
      const canReset = ctx.canResetPassword(member)
      if (!canManage && !canReset) return null
      return (
        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button
              type="button"
              variant="ghost"
              mode="icon"
              size="icon"
              className="size-9 text-muted-foreground"
              aria-label={`Ações de ${member.displayName}`}
              onKeyDown={(event) => event.stopPropagation()}
            >
              <MoreHorizontal />
            </Button>
          </DropdownMenuTrigger>
          <DropdownMenuContent align="end" className="w-52">
            {canManage && (
              <DropdownMenuItem className="min-h-10 cursor-pointer gap-3" onSelect={() => ctx.edit(member)}>
                <UserCog aria-hidden="true" className="text-muted-foreground" /> Alterar acesso
              </DropdownMenuItem>
            )}
            {canReset && (
              <DropdownMenuItem className="min-h-10 cursor-pointer gap-3" onSelect={() => ctx.resetPassword(member)}>
                <KeyRound aria-hidden="true" className="text-muted-foreground" /> Redefinir senha
              </DropdownMenuItem>
            )}
          </DropdownMenuContent>
        </DropdownMenu>
      )
    },
  },
]
