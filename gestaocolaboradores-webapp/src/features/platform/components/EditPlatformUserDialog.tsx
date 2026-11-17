import { useState, type FormEvent, type ReactNode } from 'react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Checkbox } from '../../../components/ui/checkbox'
import { Dialog, DialogBody, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { Input } from '../../../components/ui/input'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { tenantRoleLabels, tenantRoles } from '../../auth/roles'
import type { TenantRole } from '../../auth/types'
import { updatePlatformMembership, updatePlatformUser, type PlatformMembership, type PlatformUser } from '../services/platformService'

interface EditPlatformUserDialogProps {
  user: PlatformUser | undefined
  /** O próprio administrador não se desativa nem retira a própria administração. */
  isSelf: boolean
  onClose: () => void
  /** Recarrega a lista depois de cada gravação. */
  onSaved: () => void
}

/**
 * Suporte da plataforma a um usuário: dados globais (nome, acesso a todas as empresas, administração da plataforma)
 * e o vínculo com cada empresa (papel e acesso), cada um salvo separadamente com a versão observada.
 */
export function EditPlatformUserDialog({ user, isSelf, onClose, onSaved }: EditPlatformUserDialogProps) {
  return (
    <Dialog open={user !== undefined} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-w-2xl">
        {user && (
          <>
            <DialogHeader>
              <DialogTitle>Usuário</DialogTitle>
              <DialogDescription>{user.email}</DialogDescription>
            </DialogHeader>
            <DialogBody className="flex flex-col gap-6">
              <UserForm key={user.id} user={user} isSelf={isSelf} onSaved={onSaved} />
              <Section title="Empresas">
                {user.memberships.length === 0 ? (
                  <p className="text-sm text-muted-foreground">Sem vínculo com empresas. Inclua pela tela de empresas.</p>
                ) : (
                  <ul className="divide-y divide-line rounded-lg border border-line">
                    {user.memberships.map((membership) => (
                      <MembershipRow key={membership.membershipId} membership={membership} onSaved={onSaved} />
                    ))}
                  </ul>
                )}
              </Section>
            </DialogBody>
            <DialogFooter>
              <Button type="button" variant="outline" onClick={onClose}>
                Fechar
              </Button>
            </DialogFooter>
          </>
        )}
      </DialogContent>
    </Dialog>
  )
}

function UserForm({ user, isSelf, onSaved }: { user: PlatformUser; isSelf: boolean; onSaved: () => void }) {
  // Base vira a resposta da API após salvar, para a próxima gravação usar a versão nova.
  const [base, setBase] = useState(user)
  const [displayName, setDisplayName] = useState(user.displayName)
  const [isActive, setIsActive] = useState(user.isActive)
  const [isPlatformAdmin, setIsPlatformAdmin] = useState(user.isPlatformAdmin)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const [saved, setSaved] = useState(false)
  const nameError = displayName.trim() === '' ? 'Informe o nome.' : null
  const changed = displayName.trim() !== base.displayName || isActive !== base.isActive || isPlatformAdmin !== base.isPlatformAdmin

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (nameError || !changed || busy) return
    setBusy(true)
    setError(null)
    setSaved(false)
    try {
      setBase(await updatePlatformUser(base, { displayName: displayName.trim(), isActive, isPlatformAdmin }))
      setSaved(true)
      onSaved()
    } catch (reason) {
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }

  return (
    <form onSubmit={(event) => void submit(event)} noValidate>
      <Section title="Dados do usuário">
        {error && <ErrorAlert error={error} />}
        {saved && (
          <p role="status" className="rounded-md bg-soft px-3 py-2 text-sm text-brand-strong">
            Alterações salvas.
          </p>
        )}
        <FormField id="platform-user-name" label="Nome" required error={nameError} hint="Vale em todas as empresas.">
          {(control) => <Input {...control} value={displayName} maxLength={120} onChange={(e) => setDisplayName(e.target.value)} />}
        </FormField>
        <CheckRow
          id="platform-user-active"
          checked={isActive}
          disabled={isSelf}
          onChange={setIsActive}
          label="Usuário ativo"
          hint={isSelf ? 'Você não pode desativar a si mesmo.' : 'Desmarcar bloqueia o acesso a todas as empresas e encerra as sessões.'}
        />
        <CheckRow
          id="platform-user-admin"
          checked={isPlatformAdmin}
          disabled={isSelf}
          onChange={setIsPlatformAdmin}
          label="Administrador da plataforma"
          hint={isSelf ? 'Você não pode retirar a própria administração.' : 'Cria empresas e dá suporte a usuários de qualquer empresa.'}
        />
        <div className="flex justify-end">
          <Button type="submit" variant="primary" disabled={busy || !changed || nameError !== null} aria-busy={busy}>
            {busy ? 'Salvando…' : 'Salvar dados'}
          </Button>
        </div>
      </Section>
    </form>
  )
}

function MembershipRow({ membership, onSaved }: { membership: PlatformMembership; onSaved: () => void }) {
  const [base, setBase] = useState(membership)
  const [role, setRole] = useState<TenantRole>(membership.role)
  const [isActive, setIsActive] = useState(membership.isActive)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const changed = role !== base.role || isActive !== base.isActive
  const idPrefix = `membership-${membership.membershipId}`

  const save = async () => {
    if (!changed || busy) return
    setBusy(true)
    setError(null)
    try {
      setBase(await updatePlatformMembership(base, { role, isActive }))
      onSaved()
    } catch (reason) {
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }

  return (
    <li className="flex flex-col gap-3 p-3">
      <div className="flex flex-wrap items-center gap-3">
        <span className="min-w-0 flex-1">
          <span className="block truncate text-sm font-medium text-ink">{base.tenantName}</span>
          {!base.tenantIsActive && <span className="block text-xs text-warning">Empresa inativa</span>}
        </span>
        <Select value={role} onValueChange={(value) => setRole((current) => tenantRoles.find((option) => option === value) ?? current)}>
          <SelectTrigger id={`${idPrefix}-role`} aria-label={`Papel em ${base.tenantName}`} className="w-40">
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            {tenantRoles.map((option) => (
              <SelectItem key={option} value={option}>
                {tenantRoleLabels[option]}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
        <span className="inline-flex min-h-11 items-center gap-2">
          <Checkbox id={`${idPrefix}-active`} checked={isActive} onCheckedChange={(checked) => setIsActive(checked === true)} />
          <label htmlFor={`${idPrefix}-active`} className="cursor-pointer text-sm">
            Acesso ativo
          </label>
        </span>
        <Button type="button" variant="outline" size="sm" disabled={!changed || busy} aria-busy={busy} onClick={() => void save()}>
          {busy ? 'Salvando…' : 'Salvar'}
        </Button>
      </div>
      {error && <ErrorAlert error={error} />}
    </li>
  )
}

function CheckRow({ id, checked, disabled, onChange, label, hint }: {
  id: string
  checked: boolean
  disabled: boolean
  onChange: (checked: boolean) => void
  label: string
  hint: string
}) {
  return (
    <div className="flex items-start gap-3 rounded-lg border border-line bg-canvas p-3">
      <Checkbox id={id} size="md" className="mt-0.5" checked={checked} disabled={disabled} onCheckedChange={(value) => onChange(value === true)} />
      <label htmlFor={id} className={`text-sm text-ink ${disabled ? 'cursor-not-allowed opacity-70' : 'cursor-pointer'}`}>
        {label}
        <span className="block text-xs text-muted-foreground">{hint}</span>
      </label>
    </div>
  )
}

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="flex flex-col gap-3">
      <h3 className="border-b border-line pb-1.5 text-xs font-semibold uppercase tracking-wide text-brand-strong">{title}</h3>
      {children}
    </section>
  )
}
