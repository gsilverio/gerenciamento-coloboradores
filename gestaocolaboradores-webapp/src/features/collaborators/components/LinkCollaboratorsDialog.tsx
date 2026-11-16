import { useState } from 'react'
import { ChevronLeft, ChevronRight, Search } from 'lucide-react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { Button } from '../../../components/ui/button'
import { Checkbox } from '../../../components/ui/checkbox'
import { Dialog, DialogBody, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { Input } from '../../../components/ui/input'
import { Label } from '../../../components/ui/label'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import { Skeleton } from '../../../components/ui/skeleton'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { usePagedRemote } from '../../../hooks/useRemote'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { formatPhone } from '../format'
import { addStaffFromCollaborators, listCollaborators } from '../services/collaboratorsService'
import type { LinkResult } from '../types'

const PREFERRED = '__preferred'
const PAGE_SIZE = 20

interface LinkCollaboratorsDialogProps {
  eventId: string
  roles: { id: string; name: string }[]
  open: boolean
  onOpenChange: (open: boolean) => void
  onLinked: () => void
}

/** Seleciona pessoas da base (quem ainda não está no evento) e as aloca no evento com presença pendente. */
export function LinkCollaboratorsDialog({ open, onOpenChange, ...props }: LinkCollaboratorsDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-2xl">{open && <LinkForm {...props} onClose={() => onOpenChange(false)} />}</DialogContent>
    </Dialog>
  )
}

function LinkForm({ eventId, roles, onLinked, onClose }: Omit<LinkCollaboratorsDialogProps, 'open' | 'onOpenChange'> & { onClose: () => void }) {
  const [search, setSearch] = useState('')
  const [city, setCity] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const debouncedCity = useDebouncedValue(city)
  const [refresh, setRefresh] = useState(0)
  const filters = { search: debouncedSearch, city: debouncedCity, preferredRoleId: null, state: null, notInEventId: eventId }
  const list = usePagedRemote(`${JSON.stringify(filters)}|${refresh}`, (pagination, signal) => listCollaborators(filters, pagination, signal), PAGE_SIZE)
  const [selected, setSelected] = useState<ReadonlySet<string>>(new Set())
  const [roleId, setRoleId] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const [result, setResult] = useState<LinkResult | null>(null)

  const toggle = (id: string, checked: boolean) =>
    setSelected((current) => {
      const next = new Set(current)
      if (checked) next.add(id)
      else next.delete(id)
      return next
    })

  const link = async () => {
    if (selected.size === 0 || busy) return
    setBusy(true)
    setError(null)
    try {
      const linked = await addStaffFromCollaborators(eventId, [...selected], roleId)
      setResult(linked)
      setSelected(new Set())
      setRefresh((value) => value + 1)
      onLinked()
    } catch (reason) {
      setResult(null)
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }

  const items = list.data?.items ?? []
  const total = list.data?.totalCount ?? 0

  return (
    <>
      <DialogHeader>
        <DialogTitle>Vincular da base de colaboradores</DialogTitle>
        <DialogDescription>Quem já está neste evento (mesmo CPF) não aparece. Nome e CPF são copiados para a alocação.</DialogDescription>
      </DialogHeader>
      <DialogBody className="flex flex-col gap-4">
        {error && <ErrorAlert error={error} />}
        {result && (
          <p role="status" className="rounded-md bg-soft px-3 py-2 text-sm text-brand-strong">
            {result.added === 1 ? '1 colaborador vinculado' : `${result.added} colaboradores vinculados`} ao evento
            {result.skipped > 0 && ` (${result.skipped} já estavam no evento)`}.
          </p>
        )}

        <div className="grid gap-3 sm:grid-cols-[2fr_1fr]">
          <div className="relative">
            <Search aria-hidden="true" className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
            <Input aria-label="Buscar na base por nome ou CPF" placeholder="Buscar por nome ou CPF" className="pl-9" value={search} autoFocus onChange={(e) => setSearch(e.target.value)} />
          </div>
          <Input aria-label="Filtrar por cidade" placeholder="Cidade" value={city} maxLength={80} onChange={(e) => setCity(e.target.value)} />
        </div>

        {list.status === 'error' ? (
          <ErrorAlert error={list.error} onRetry={list.reload} />
        ) : (
          <div className="rounded-lg border border-line">
            <ul aria-label="Colaboradores da base" aria-busy={list.status === 'loading'} className="max-h-80 divide-y divide-line overflow-y-auto">
              {list.status === 'loading' && items.length === 0 &&
                Array.from({ length: 4 }, (_, index) => (
                  <li key={index} className="px-3 py-3">
                    <Skeleton className="h-4 w-2/3" />
                  </li>
                ))}
              {list.status !== 'loading' && items.length === 0 && (
                <li className="px-3 py-6 text-center text-sm text-muted-foreground">
                  {search || city ? 'Ninguém encontrado com estes filtros.' : 'Todos da base já estão neste evento, ou ninguém se cadastrou ainda.'}
                </li>
              )}
              {items.map((collaborator) => {
                const id = `link-${collaborator.id}`
                return (
                  <li key={collaborator.id} className="flex items-center gap-3 px-3 py-2 hover:bg-canvas">
                    <Checkbox id={id} size="md" checked={selected.has(collaborator.id)} onCheckedChange={(checked) => toggle(collaborator.id, checked === true)} />
                    <label htmlFor={id} className="flex min-h-10 min-w-0 flex-1 cursor-pointer flex-col justify-center">
                      <span className="truncate text-sm font-medium text-ink">{collaborator.fullName}</span>
                      <span className="truncate text-xs text-muted-foreground">
                        {collaborator.preferredRoleName ?? 'Qualquer função'} · {collaborator.district}, {collaborator.city}/{collaborator.state} ·{' '}
                        <span className="tabular-nums">{formatPhone(collaborator.phone)}</span>
                      </span>
                    </label>
                  </li>
                )
              })}
            </ul>
            <div className="flex items-center justify-between gap-2 border-t border-line px-3 py-1.5 text-xs text-muted-foreground">
              <span aria-live="polite">{total === 1 ? '1 disponível' : `${total} disponíveis`}</span>
              <div className="flex items-center gap-1">
                <Button type="button" variant="ghost" mode="icon" size="sm" aria-label="Página anterior" disabled={!list.data?.hasPreviousPage} onClick={() => list.setPage(list.page - 1)}>
                  <ChevronLeft />
                </Button>
                <span className="tabular-nums">
                  {list.page} / {Math.max(1, list.data?.totalPages ?? 1)}
                </span>
                <Button type="button" variant="ghost" mode="icon" size="sm" aria-label="Próxima página" disabled={!list.data?.hasNextPage} onClick={() => list.setPage(list.page + 1)}>
                  <ChevronRight />
                </Button>
              </div>
            </div>
          </div>
        )}

        <div className="flex flex-col gap-1.5">
          <Label htmlFor="link-role">Função no evento</Label>
          <Select value={roleId ?? PREFERRED} onValueChange={(value) => setRoleId(value === PREFERRED ? null : value)}>
            <SelectTrigger id="link-role">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value={PREFERRED}>Função de interesse de cada um</SelectItem>
              {roles.map((role) => (
                <SelectItem key={role.id} value={role.id}>
                  {role.name}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>
      </DialogBody>
      <DialogFooter className="flex-wrap items-center">
        <span aria-live="polite" className="mr-auto text-sm text-muted-foreground">
          {selected.size === 0 ? 'Nenhum selecionado' : selected.size === 1 ? '1 selecionado' : `${selected.size} selecionados`}
        </span>
        <Button type="button" variant="outline" onClick={onClose} disabled={busy}>
          {result ? 'Fechar' : 'Cancelar'}
        </Button>
        <Button type="button" variant="primary" disabled={busy || selected.size === 0} onClick={() => void link()}>
          {busy ? 'Vinculando…' : 'Vincular ao evento'}
        </Button>
      </DialogFooter>
    </>
  )
}
