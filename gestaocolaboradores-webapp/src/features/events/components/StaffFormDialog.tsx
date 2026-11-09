import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Dialog, DialogBody, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { Input } from '../../../components/ui/input'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import { Textarea } from '../../../components/ui/textarea'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { cpfDigits, formatCpf, maskCpfInput, textOrNull } from '../format'
import { addStaffMember, updateStaffMember } from '../services/eventsService'
import type { RoleOption, StaffMember, StaffRoom } from '../types'

interface StaffFormDialogProps {
  eventId: string
  roles: RoleOption[]
  rooms: StaffRoom[]
  open: boolean
  onOpenChange: (open: boolean) => void
  member?: StaffMember
  onSaved: () => void
}

/** Alocação e edição de colaborador no evento; no cadastro permite incluir vários em sequência. */
export function StaffFormDialog({ open, onOpenChange, ...props }: StaffFormDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-2xl" aria-describedby={undefined}>
        {open && <StaffForm {...props} onClose={() => onOpenChange(false)} />}
      </DialogContent>
    </Dialog>
  )
}

interface Draft {
  fullName: string
  cpf: string
  roleId: string | null
  room: string
  notes: string
}

function draftFrom(member?: StaffMember, previous?: Draft): Draft {
  if (member) {
    return { fullName: member.fullName, cpf: formatCpf(member.cpf), roleId: member.roleId, room: member.room ?? '', notes: member.notes ?? '' }
  }
  // Ao incluir em sequência, mantém função e sala para acelerar o cadastro de uma mesma sala.
  return { fullName: '', cpf: '', roleId: previous?.roleId ?? null, room: previous?.room ?? '', notes: '' }
}

function StaffForm({ eventId, roles, rooms, member, onClose, onSaved }: Omit<StaffFormDialogProps, 'open' | 'onOpenChange'> & { onClose: () => void }) {
  const [draft, setDraft] = useState<Draft>(() => draftFrom(member))
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const [lastSaved, setLastSaved] = useState<string | null>(null)

  const update = (patch: Partial<Draft>) => setDraft((current) => ({ ...current, ...patch }))

  const errors = {
    fullName: draft.fullName.trim() === '' ? 'Informe o nome completo.' : null,
    cpf: cpfDigits(draft.cpf).length !== 11 ? 'Informe os 11 dígitos do CPF.' : null,
    roleId: draft.roleId === null ? 'Selecione a função.' : null,
  }
  const hasErrors = Object.values(errors).some(Boolean)
  const shown = (message: string | null) => (touched ? message : null)

  const save = async (keepOpen: boolean) => {
    setTouched(true)
    if (hasErrors || busy || draft.roleId === null) return
    setBusy(true)
    setError(null)
    try {
      const input = {
        fullName: draft.fullName.trim(),
        cpf: cpfDigits(draft.cpf),
        roleId: draft.roleId,
        room: textOrNull(draft.room),
        notes: textOrNull(draft.notes),
      }
      const saved = member ? await updateStaffMember(eventId, member.id, input, member.version) : await addStaffMember(eventId, input)
      onSaved()
      if (keepOpen) {
        setLastSaved(saved.fullName)
        setDraft((current) => draftFrom(undefined, current))
        setTouched(false)
      } else {
        onClose()
      }
    } catch (reason) {
      setLastSaved(null)
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }

  const submit = (event: FormEvent) => {
    event.preventDefault()
    void save(false)
  }

  return (
    <form onSubmit={submit} noValidate>
      <DialogHeader>
        <DialogTitle>{member ? 'Editar colaborador' : 'Adicionar colaborador ao evento'}</DialogTitle>
      </DialogHeader>
      <DialogBody className="flex flex-col gap-4">
        {error && <ErrorAlert error={error} />}
        {lastSaved && (
          <p role="status" className="rounded-md bg-soft px-3 py-2 text-sm text-brand-strong">
            {lastSaved} adicionado(a). Função e sala foram mantidas para o próximo.
          </p>
        )}
        {roles.length === 0 && (
          <p role="alert" className="rounded-md border border-warning/40 bg-warning/5 px-3 py-2 text-sm text-warning">
            Nenhuma função cadastrada.{' '}
            <Link to="/roles" className="font-medium underline">
              Cadastre as funções
            </Link>{' '}
            antes de alocar colaboradores.
          </p>
        )}
        <div className="grid gap-4 sm:grid-cols-[2fr_1fr]">
          <FormField id="staff-name" label="Nome completo" required error={shown(errors.fullName)}>
            {(control) => <Input {...control} value={draft.fullName} maxLength={150} autoFocus autoComplete="off" onChange={(e) => update({ fullName: e.target.value })} />}
          </FormField>
          <FormField id="staff-cpf" label="CPF" required error={shown(errors.cpf)}>
            {(control) => (
              <Input {...control} value={draft.cpf} inputMode="numeric" autoComplete="off" placeholder="000.000.000-00" onChange={(e) => update({ cpf: maskCpfInput(e.target.value) })} />
            )}
          </FormField>
        </div>
        <div className="grid gap-4 sm:grid-cols-[2fr_1fr]">
          <FormField id="staff-role" label="Função" required error={shown(errors.roleId)}>
            {(control) => (
              <Select value={draft.roleId ?? ''} disabled={roles.length === 0} onValueChange={(roleId) => update({ roleId })}>
                <SelectTrigger {...control}>
                  <SelectValue placeholder="Selecione" />
                </SelectTrigger>
                <SelectContent>
                  {roles.map((role) => (
                    <SelectItem key={role.id} value={role.id}>
                      {role.name}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            )}
          </FormField>
          <FormField id="staff-room" label="Sala" hint="Opcional. Ex.: 101">
            {(control) => (
              <>
                <Input {...control} value={draft.room} maxLength={50} autoComplete="off" list="staff-room-options" onChange={(e) => update({ room: e.target.value })} />
                <datalist id="staff-room-options">
                  {rooms.map((room) => (
                    <option key={room.room} value={room.room} />
                  ))}
                </datalist>
              </>
            )}
          </FormField>
        </div>
        <FormField id="staff-notes" label="Observação" hint='Ex.: "não vai", atendimento especializado da sala, outra coordenação.'>
          {(control) => <Textarea {...control} value={draft.notes} maxLength={500} rows={2} onChange={(e) => update({ notes: e.target.value })} />}
        </FormField>
      </DialogBody>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose} disabled={busy}>
          {lastSaved ? 'Fechar' : 'Cancelar'}
        </Button>
        {!member && (
          <Button type="button" variant="outline" disabled={busy || roles.length === 0} onClick={() => void save(true)}>
            Salvar e adicionar outro
          </Button>
        )}
        <Button type="submit" variant="primary" disabled={busy || roles.length === 0}>
          {busy ? 'Salvando…' : 'Salvar'}
        </Button>
      </DialogFooter>
    </form>
  )
}
