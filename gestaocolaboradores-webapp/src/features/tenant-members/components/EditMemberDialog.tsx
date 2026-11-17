import { useState, type FormEvent } from 'react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Checkbox } from '../../../components/ui/checkbox'
import { Dialog, DialogBody, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { tenantRoleDescriptions, tenantRoleLabels, tenantRoles } from '../../auth/roles'
import type { TenantRole } from '../../auth/types'
import { updateTenantMember } from '../services/tenantMembersService'
import type { TenantMember } from '../types'

interface EditMemberDialogProps {
  member: TenantMember | undefined
  /** Quem edita pode mudar o papel (Owner); Admin só ativa ou desativa Membros. */
  canChangeRole: boolean
  tenantName: string
  onClose: () => void
  /** Recarrega a lista (após salvar ou para rever um conflito). */
  onSaved: () => void
}

/** Papel e acesso de um usuário à empresa ativa, com a versão observada (409 se outra pessoa alterou antes). */
export function EditMemberDialog({ member, onClose, ...props }: EditMemberDialogProps) {
  return (
    <Dialog open={member !== undefined} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-w-lg">{member && <EditMemberForm key={member.id} member={member} onClose={onClose} {...props} />}</DialogContent>
    </Dialog>
  )
}

function EditMemberForm({ member, canChangeRole, tenantName, onClose, onSaved }: Omit<EditMemberDialogProps, 'member'> & { member: TenantMember }) {
  const [role, setRole] = useState<TenantRole>(member.role)
  const [isActive, setIsActive] = useState(member.isActive)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const changed = role !== member.role || isActive !== member.isActive

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (!changed || busy) return
    setBusy(true)
    setError(null)
    try {
      await updateTenantMember(member, { role, isActive })
      onSaved()
      onClose()
    } catch (reason) {
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }

  // 409: versão desatualizada (alguém alterou antes) ou regra do último responsável; o rascunho fica e a lista pode ser revista.
  const conflict = error?.status === 409
  return (
    <form onSubmit={(event) => void submit(event)} noValidate>
      <DialogHeader>
        <DialogTitle>Alterar acesso</DialogTitle>
        <DialogDescription>
          {member.displayName} ({member.email}) em {tenantName}. Vale a partir da próxima ação da pessoa.
        </DialogDescription>
      </DialogHeader>
      <DialogBody className="flex flex-col gap-4">
        {error && <ErrorAlert error={error} />}
        <FormField id="member-edit-role" label="Papel" hint={canChangeRole ? tenantRoleDescriptions[role] : 'Só o responsável pela empresa muda papéis.'}>
          {(control) => (
            <Select value={role} onValueChange={(value) => setRole((current) => tenantRoles.find((option) => option === value) ?? current)} disabled={!canChangeRole}>
              <SelectTrigger {...control}>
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
          )}
        </FormField>
        <div className="flex items-start gap-3 rounded-lg border border-line bg-canvas p-3">
          <Checkbox id="member-edit-active" size="md" className="mt-0.5" checked={isActive} onCheckedChange={(checked) => setIsActive(checked === true)} />
          <label htmlFor="member-edit-active" className="cursor-pointer text-sm text-ink">
            Acesso ativo a esta empresa
            <span className="block text-xs text-muted-foreground">Desmarcar retira o acesso só a {tenantName}; outras empresas da pessoa não mudam.</span>
          </label>
        </div>
      </DialogBody>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose} disabled={busy}>
          Cancelar
        </Button>
        {conflict && (
          <Button
            type="button"
            variant="outline"
            onClick={() => {
              onSaved()
              onClose()
            }}
          >
            Recarregar lista
          </Button>
        )}
        <Button type="submit" variant="primary" disabled={busy || !changed} aria-busy={busy}>
          {busy ? 'Salvando…' : 'Salvar'}
        </Button>
      </DialogFooter>
    </form>
  )
}
