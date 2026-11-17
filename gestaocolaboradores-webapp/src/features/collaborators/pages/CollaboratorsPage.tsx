import { useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Check, Link2 } from 'lucide-react'
import { DataGridColumnHeader } from '../../../components/data-grid/data-grid-column-header'
import { PagedDataGrid } from '../../../components/PagedDataGrid'
import { Button } from '../../../components/ui/button'
import { Input } from '../../../components/ui/input'
import { Label } from '../../../components/ui/label'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { usePagedRemote, useRemote } from '../../../hooks/useRemote'
import { useAuth } from '../../auth/hooks/useAuth'
import { formatCpf } from '../../events/format'
import { listRoleOptions } from '../../events/services/eventsService'
import { CollaboratorDetailsDialog } from '../components/CollaboratorDetailsDialog'
import { PhoneLink } from '../components/PhoneLink'
import { listCollaborators } from '../services/collaboratorsService'
import { brazilianStates, type Collaborator } from '../types'

const ALL = '__all'

/**
 * Base de colaboradores formada pelo "Trabalhe Conosco". Consulta com busca e filtros da API; o vínculo a um evento
 * é feito na tela do evento ("Vincular da base").
 */
export function CollaboratorsPage() {
  const [search, setSearch] = useState('')
  const [roleId, setRoleId] = useState<string | null>(null)
  const [city, setCity] = useState('')
  const [state, setState] = useState<string | null>(null)
  const [selected, setSelected] = useState<Collaborator | undefined>()
  const [copied, setCopied] = useState(false)
  const debouncedSearch = useDebouncedValue(search)
  const debouncedCity = useDebouncedValue(city)
  const roles = useRemote('roles', (signal) => listRoleOptions(signal))
  const { state: auth } = useAuth()
  // Link do Trabalhe Conosco da empresa ativa (sem empresa ativa, não há link a divulgar).
  const signUpSlug = auth.status === 'authenticated' ? auth.user.activeTenant?.slug : undefined

  const filters = { search: debouncedSearch, preferredRoleId: roleId, city: debouncedCity, state }
  const collaborators = usePagedRemote(JSON.stringify(filters), (pagination, signal) => listCollaborators(filters, pagination, signal))
  const filtered = search !== '' || roleId !== null || city !== '' || state !== null

  const copyLink = async (slug: string) => {
    try {
      await navigator.clipboard.writeText(`${window.location.origin}/t/${encodeURIComponent(slug)}/trabalhe-conosco`)
      setCopied(true)
      window.setTimeout(() => setCopied(false), 2500)
    } catch {
      setCopied(false)
    }
  }

  return (
    <div className="flex flex-col gap-4">
      <header className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold">Base de colaboradores</h1>
          <p className="text-sm text-muted-foreground">
            Pessoas cadastradas pelo Trabalhe Conosco. Para escalar alguém, use "Vincular da base" na tela do evento.
          </p>
        </div>
        {signUpSlug && (
          <Button type="button" variant="outline" onClick={() => void copyLink(signUpSlug)}>
            {copied ? <Check /> : <Link2 />}
            <span aria-live="polite">{copied ? 'Link copiado' : 'Copiar link do cadastro'}</span>
          </Button>
        )}
      </header>

      <section aria-label="Filtros da base" className="grid items-end gap-3 rounded-xl border border-line bg-surface px-4 py-3 shadow-xs sm:grid-cols-3">
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="collaborators-role">Função de interesse</Label>
          <Select value={roleId ?? ALL} onValueChange={(value) => setRoleId(value === ALL ? null : value)}>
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
          <Input id="collaborators-city" value={city} maxLength={80} placeholder="Ex.: Macapá" onChange={(e) => setCity(e.target.value)} />
        </div>
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="collaborators-state">UF</Label>
          <Select value={state ?? ALL} onValueChange={(value) => setState(value === ALL ? null : value)}>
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
      </section>

      <PagedDataGrid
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
        onRowClick={setSelected}
        search={{ value: search, onChange: setSearch, placeholder: 'Buscar por nome ou CPF' }}
        emptyMessage={filtered ? 'Nenhum colaborador encontrado com estes filtros.' : 'Ninguém se cadastrou ainda. Compartilhe o link do Trabalhe Conosco.'}
      />

      <CollaboratorDetailsDialog collaborator={selected} onOpenChange={(open) => !open && setSelected(undefined)} />
    </div>
  )
}

const dateFormatter = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeZone: 'America/Sao_Paulo' })

const collaboratorColumns: ColumnDef<Collaborator>[] = [
  {
    id: 'fullName',
    header: ({ column }) => <DataGridColumnHeader title="Nome" column={column} />,
    meta: { headerTitle: 'Nome' },
    size: 280,
    cell: ({ row }) => <span className="font-medium">{row.original.fullName}</span>,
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
    cell: ({ row }) => <PhoneLink phone={row.original.phone} name={row.original.fullName} />,
  },
  {
    id: 'preferredRole',
    header: ({ column }) => <DataGridColumnHeader title="Função de interesse" column={column} />,
    meta: { headerTitle: 'Função de interesse', headerClassName: 'hidden lg:table-cell', cellClassName: 'hidden lg:table-cell' },
    size: 200,
    cell: ({ row }) => row.original.preferredRoleName ?? <span className="text-muted-foreground">Qualquer</span>,
  },
  {
    id: 'district',
    header: ({ column }) => <DataGridColumnHeader title="Bairro" column={column} />,
    meta: { headerTitle: 'Bairro', headerClassName: 'hidden lg:table-cell', cellClassName: 'hidden lg:table-cell' },
    size: 160,
    cell: ({ row }) => row.original.district,
  },
  {
    id: 'city',
    header: ({ column }) => <DataGridColumnHeader title="Cidade" column={column} />,
    meta: { headerTitle: 'Cidade', headerClassName: 'hidden sm:table-cell', cellClassName: 'hidden sm:table-cell' },
    size: 170,
    cell: ({ row }) => `${row.original.city}/${row.original.state}`,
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
]
