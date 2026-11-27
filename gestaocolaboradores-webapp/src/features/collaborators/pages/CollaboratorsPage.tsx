import { useState } from 'react'
import type { ColumnDef, RowData, TableMeta } from '@tanstack/react-table'
import { FileUp, Link2, Star, Trash2 } from 'lucide-react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FilterCard, PageHeader } from '../../../components/ListPage'
import { DataGridColumnHeader } from '../../../components/data-grid/data-grid-column-header'
import { PagedDataGrid } from '../../../components/PagedDataGrid'
import { Button } from '../../../components/ui/button'
import { Input } from '../../../components/ui/input'
import { Label } from '../../../components/ui/label'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { usePagedRemote, useRemote } from '../../../hooks/useRemote'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { useAuth } from '../../auth/hooks/useAuth'
import { formatCpf } from '../../events/format'
import { listRoleOptions } from '../../events/services/eventsService'
import { CollaboratorDetailsDialog } from '../components/CollaboratorDetailsDialog'
import { ImportCollaboratorsDialog } from '../components/ImportCollaboratorsDialog'
import { ConsentBadge } from '../components/ConsentBadge'
import { PendingBadge } from '../components/PendingBadge'
import { PhoneLink } from '../components/PhoneLink'
import { SignUpLinkDialog } from '../components/SignUpLinkDialog'
import { deletePending, listCollaborators, setFavorite } from '../services/collaboratorsService'
import { brazilianStates, type Collaborator } from '../types'

const ALL = '__all'

/** Filtros do card da base; só valem depois de "Pesquisar". */
interface BaseFilters {
  preferredRoleId: string | null
  city: string
  state: string | null
  favorite: boolean | undefined
  pending: boolean | undefined
}

const NO_FILTERS: BaseFilters = { preferredRoleId: null, city: '', state: null, favorite: undefined, pending: undefined }

/**
 * Base de colaboradores formada pelo "Trabalhe Conosco". Consulta com busca e filtros da API; o vínculo a um evento
 * é feito na tela do evento ("Adicionar colaborador", pelo CPF).
 */
export function CollaboratorsPage() {
  const [search, setSearch] = useState('')
  // Rascunho no card de filtros; a grade usa os aplicados por "Pesquisar". A busca por nome ou CPF vale na hora.
  const [draft, setDraft] = useState<BaseFilters>(NO_FILTERS)
  const [applied, setApplied] = useState<BaseFilters>(NO_FILTERS)
  const { preferredRoleId: roleId, city, state, favorite, pending } = draft
  const update = (patch: Partial<BaseFilters>) => setDraft((current) => ({ ...current, ...patch }))
  const [importOpen, setImportOpen] = useState(false)
  const [removing, setRemoving] = useState<Collaborator | undefined>()
  const [actionError, setActionError] = useState<ApiError | null>(null)
  const [selected, setSelected] = useState<Collaborator | undefined>()
  const [linkOpen, setLinkOpen] = useState(false)
  const debouncedSearch = useDebouncedValue(search)
  const roles = useRemote('roles', (signal) => listRoleOptions(signal))
  const { state: auth } = useAuth()
  // Empresa ativa, dona do link do Trabalhe Conosco (sem empresa ativa, não há link a divulgar).
  const tenantName = auth.status === 'authenticated' ? auth.user.activeTenant?.name : undefined

  const [refreshToken, setRefreshToken] = useState(0)
  const filters = { search: debouncedSearch, ...applied, city: applied.city.trim() }
  const collaborators = usePagedRemote(JSON.stringify(filters), (pagination, signal) => listCollaborators(filters, pagination, signal), 25, refreshToken)
  const same = (a: BaseFilters, b: BaseFilters) => JSON.stringify(a) === JSON.stringify(b)
  const filtered = search !== '' || !same(applied, NO_FILTERS)
  const clearFilters = () => {
    setSearch('')
    setDraft(NO_FILTERS)
    setApplied(NO_FILTERS)
  }

  const toggleFavorite = async (collaborator: Collaborator) => {
    setActionError(null)
    try {
      await setFavorite(collaborator.id, !collaborator.isFavorite)
    } catch (reason) {
      setActionError(toApiError(reason))
    }
    collaborators.reload()
  }
  const tableMeta: TableMeta<Collaborator> = { base: { toggleFavorite, removePending: setRemoving } }

  return (
    <div className="flex flex-col gap-4">
      <PageHeader
        title="Base de colaboradores"
        description='Pessoas cadastradas pelo Trabalhe Conosco ou importadas por planilha. Marque com a estrela quem deve ser alocado automaticamente ao se inscrever pelo link do evento. Para escalar alguém, use "Adicionar colaborador" na tela do evento.'
        refreshing={collaborators.status === 'loading'}
        onRefresh={() => {
          roles.reload()
          setRefreshToken((value) => value + 1)
        }}
      />

      <FilterCard
        tour="collaborators-filters"
        label="Filtros da base"
        fields={5}
        onSearch={() => setApplied(draft)}
        onClear={clearFilters}
        canClear={filtered || !same(draft, applied)}
      >
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="collaborators-role">Função de interesse</Label>
          <Select value={roleId ?? ALL} onValueChange={(value) => update({ preferredRoleId: value === ALL ? null : value })}>
            <SelectTrigger id="collaborators-role">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value={ALL}>Todas</SelectItem>
              {(roles.data ?? []).map((role) => (
                <SelectItem key={role.id} value={role.id}>
                  {role.name}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="collaborators-city">Cidade</Label>
          <Input id="collaborators-city" className="h-9" value={city} maxLength={80} placeholder="Ex.: Macapá" onChange={(e) => update({ city: e.target.value })} />
        </div>
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="collaborators-state">UF</Label>
          <Select value={state ?? ALL} onValueChange={(value) => update({ state: value === ALL ? null : value })}>
            <SelectTrigger id="collaborators-state">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value={ALL}>Todas</SelectItem>
              {brazilianStates.map((uf) => (
                <SelectItem key={uf} value={uf}>
                  {uf}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="collaborators-favorite">Favoritos</Label>
          <Select value={favorite === undefined ? ALL : String(favorite)} onValueChange={(value) => update({ favorite: value === ALL ? undefined : value === 'true' })}>
            <SelectTrigger id="collaborators-favorite">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value={ALL}>Todos</SelectItem>
              <SelectItem value="true">Só favoritos</SelectItem>
              <SelectItem value="false">Não favoritos</SelectItem>
            </SelectContent>
          </Select>
        </div>
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="collaborators-pending">Cadastro</Label>
          <Select value={pending === undefined ? ALL : String(pending)} onValueChange={(value) => update({ pending: value === ALL ? undefined : value === 'true' })}>
            <SelectTrigger id="collaborators-pending">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value={ALL}>Todos</SelectItem>
              <SelectItem value="true">Pendentes</SelectItem>
              <SelectItem value="false">Concluídos</SelectItem>
            </SelectContent>
          </Select>
        </div>
      </FilterCard>

      {actionError && <ErrorAlert error={actionError} />}

      <PagedDataGrid
        meta={tableMeta}
        storageKey="gestao-colaboradores:collaborators-grid-columns"
        label="Base de colaboradores"
        noun="colaboradores"
        columns={collaboratorColumns}
        data={collaborators.data}
        loading={collaborators.status === 'loading'}
        error={collaborators.error}
        page={collaborators.page}
        pageSize={collaborators.pageSize}
        onPageChange={collaborators.setPage}
        onPageSizeChange={collaborators.setPageSize}
        onReload={collaborators.reload}
        hideReload
        actions={
          <>
            <Button data-tour="import-base" type="button" variant="primary" size="md" onClick={() => setImportOpen(true)}>
              <FileUp /> Importar planilha
            </Button>
            {tenantName && (
              <Button data-tour="sign-up-link" type="button" variant="primary" size="md" onClick={() => setLinkOpen(true)}>
                <Link2 /> Link do cadastro
              </Button>
            )}
          </>
        }
        onRowClick={setSelected}
        rowClassName={(row) => (row.isPending ? 'bg-warning/5' : undefined)}
        search={{ value: search, onChange: setSearch, placeholder: 'Buscar por nome ou CPF' }}
        emptyMessage={filtered ? 'Nenhum colaborador encontrado com estes filtros.' : 'Ninguém se cadastrou ainda. Compartilhe o link do Trabalhe Conosco.'}
      />

      <ImportCollaboratorsDialog open={importOpen} onOpenChange={setImportOpen} onImported={collaborators.reload} />
      {tenantName && <SignUpLinkDialog open={linkOpen} onOpenChange={setLinkOpen} tenantName={tenantName} />}
      <ConfirmDialog
        open={removing !== undefined}
        onOpenChange={(open) => !open && setRemoving(undefined)}
        title="Remover cadastro pendente"
        description={removing ? `${removing.fullName} será removido(a) da base. Alocações em eventos não mudam.` : ''}
        confirmLabel="Remover"
        onConfirm={async () => {
          if (!removing) return
          await deletePending(removing.id)
          collaborators.reload()
        }}
      />
      <CollaboratorDetailsDialog collaborator={selected} onOpenChange={(open) => !open && setSelected(undefined)} />
    </div>
  )
}

const dateFormatter = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeZone: 'America/Sao_Paulo' })

declare module '@tanstack/react-table' {
  interface TableMeta<TData extends RowData> {
    base?: { toggleFavorite: (row: TData) => Promise<void>; removePending: (row: TData) => void }
  }
}

const collaboratorColumns: ColumnDef<Collaborator>[] = [
  {
    id: 'favorite',
    header: () => <span className="sr-only">Favorito</span>,
    meta: { headerTitle: 'Favorito', cellClassName: 'text-center' },
    size: 56,
    enableResizing: false,
    cell: ({ row, table }) => {
      const { fullName, isFavorite, isPending } = row.original
      if (isPending) return null
      const label = isFavorite ? `Desmarcar ${fullName} como favorito` : `Marcar ${fullName} como favorito`
      return (
        <Button
          type="button"
          variant="ghost"
          mode="icon"
          size="icon"
          className="size-9"
          aria-pressed={isFavorite}
          aria-label={label}
          title={label}
          onClick={(event) => {
            event.stopPropagation()
            void table.options.meta?.base?.toggleFavorite(row.original)
          }}
          onKeyDown={(event) => event.stopPropagation()}
        >
          <Star className={isFavorite ? 'fill-warning text-warning' : 'text-muted-foreground'} />
        </Button>
      )
    },
  },
  {
    id: 'fullName',
    header: ({ column }) => <DataGridColumnHeader title="Nome" column={column} />,
    meta: { headerTitle: 'Nome' },
    size: 280,
    cell: ({ row }) => (
      <span data-list-stack="" className="flex flex-col items-center gap-1">
        <span className="font-medium">{row.original.fullName}</span>
        {row.original.isPending && <PendingBadge />}
        {row.original.awaitingConsent && <ConsentBadge />}
      </span>
    ),
  },
  {
    id: 'cpf',
    header: ({ column }) => <DataGridColumnHeader title="CPF" column={column} />,
    meta: { headerTitle: 'CPF', headerClassName: 'hidden md:table-cell', cellClassName: 'hidden md:table-cell tabular-nums' },
    size: 140,
    cell: ({ row }) => formatCpf(row.original.cpf),
  },
  {
    id: 'phone',
    header: ({ column }) => <DataGridColumnHeader title="Telefone" column={column} />,
    meta: { headerTitle: 'Telefone' },
    size: 170,
    cell: ({ row }) => row.original.phone ? <PhoneLink phone={row.original.phone} name={row.original.fullName} /> : <span className="text-muted-foreground">—</span>,
  },
  {
    id: 'preferredRole',
    header: ({ column }) => <DataGridColumnHeader title="Funções de interesse" column={column} />,
    meta: { headerTitle: 'Funções de interesse', headerClassName: 'hidden lg:table-cell', cellClassName: 'hidden lg:table-cell' },
    size: 200,
    cell: ({ row }) => row.original.preferredRoles.map((role, index) => `${index + 1}. ${role.name}`).join(' · ') || <span className="text-muted-foreground">{row.original.isPending ? '—' : 'Qualquer'}</span>,
  },
  {
    id: 'district',
    header: ({ column }) => <DataGridColumnHeader title="Bairro" column={column} />,
    meta: { headerTitle: 'Bairro', headerClassName: 'hidden lg:table-cell', cellClassName: 'hidden lg:table-cell' },
    size: 160,
    cell: ({ row }) => row.original.district ?? <span className="text-muted-foreground">—</span>,
  },
  {
    id: 'city',
    header: ({ column }) => <DataGridColumnHeader title="Cidade" column={column} />,
    meta: { headerTitle: 'Cidade', headerClassName: 'hidden sm:table-cell', cellClassName: 'hidden sm:table-cell' },
    size: 170,
    cell: ({ row }) => (row.original.city ? `${row.original.city}/${row.original.state}` : <span className="text-muted-foreground">—</span>),
  },
  {
    id: 'eventCount',
    header: ({ column }) => <DataGridColumnHeader title="Eventos" column={column} />,
    meta: { headerTitle: 'Eventos', headerClassName: 'hidden md:table-cell', cellClassName: 'hidden md:table-cell text-center tabular-nums' },
    size: 90,
    cell: ({ row }) => row.original.eventCount,
  },
  {
    id: 'createdAt',
    header: ({ column }) => <DataGridColumnHeader title="Cadastro" column={column} />,
    meta: { headerTitle: 'Cadastro', headerClassName: 'hidden xl:table-cell', cellClassName: 'hidden xl:table-cell tabular-nums text-muted-foreground' },
    size: 110,
    cell: ({ row }) => dateFormatter.format(new Date(row.original.createdAt)),
  },
  {
    id: 'actions',
    header: () => <span className="sr-only">Remover pendente</span>,
    enableHiding: false,
    enableResizing: false,
    size: 56,
    meta: { cellClassName: 'text-center' },
    cell: ({ row, table }) =>
      row.original.isPending ? (
        <Button
          type="button"
          variant="ghost"
          mode="icon"
          size="icon"
          className="size-9 text-muted-foreground hover:bg-danger/10 hover:text-danger"
          aria-label={`Remover cadastro pendente de ${row.original.fullName}`}
          onClick={(event) => {
            event.stopPropagation()
            table.options.meta?.base?.removePending(row.original)
          }}
          onKeyDown={(event) => event.stopPropagation()}
        >
          <Trash2 />
        </Button>
      ) : null,
  },
]
