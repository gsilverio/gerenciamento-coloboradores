import { CircleCheck, Loader2, Star, UserPlus, Users } from 'lucide-react'
import { useRef, useState, type FormEvent } from 'react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { LockableInput } from '../../../components/LockableInput'
import { Button } from '../../../components/ui/button'
import { Dialog, DialogBody, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { Input } from '../../../components/ui/input'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import { Textarea } from '../../../components/ui/textarea'
import { useRemote } from '../../../hooks/useRemote'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { PendingBadge } from '../../collaborators/components/PendingBadge'
import { lookupCollaborator } from '../../collaborators/services/collaboratorsService'
import type { CollaboratorLookup } from '../../collaborators/types'
import { cpfDigits, cpfError, maskCpfInput, textOrNull } from '../format'
import { addStaffMember, listStaff } from '../services/eventsService'
import type { RoleOption, StaffMember } from '../types'

const NO_ROLE = '__none'

interface AddStaffDialogProps {
  eventId: string
  roles: RoleOption[]
  /** Números das salas cadastradas no evento, como sugestões. */
  roomNumbers: string[]
  open: boolean
  onOpenChange: (open: boolean) => void
  onSaved: () => void
}

/**
 * Inclusão no evento pelo CPF: primeiro só o CPF; completo, ele é procurado em todo o sistema. Quem tem cadastro é só alocado (e entra
 * na base da empresa, se vier de outra, com o contato oculto até aceitar); quem não tem recebe o nome ali mesmo e entra como pendente.
 */
export function AddStaffDialog({ open, onOpenChange, ...props }: AddStaffDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent aria-describedby={undefined}>
        {open && <AddStaffForm {...props} onClose={() => onOpenChange(false)} />}
      </DialogContent>
    </Dialog>
  )
}

interface Assignment {
  roleId: string | null
  room: string
  notes: string
}

/** Quem é a pessoa do CPF para esta empresa e este evento. */
type Lookup = { kind: 'in-event'; member: StaffMember } | { kind: 'found'; person: CollaboratorLookup } | { kind: 'new' }

async function lookUp(eventId: string, cpf: string, signal: AbortSignal): Promise<Lookup> {
  const one = { page: 1, pageSize: 1 }
  const [staff, base] = await Promise.all([
    listStaff(eventId, { search: cpf, role: { kind: 'all' }, room: { kind: 'all' }, attendance: null, allocated: null }, one, signal),
    lookupCollaborator(cpf, signal),
  ])
  const [member] = staff.items
  if (member) return { kind: 'in-event', member }
  if (base.status !== 'NotFound') return { kind: 'found', person: base }
  return { kind: 'new' }
}

function AddStaffForm({ eventId, roles, roomNumbers, onSaved, onClose }: Omit<AddStaffDialogProps, 'open' | 'onOpenChange'> & { onClose: () => void }) {
  const cpfRef = useRef<HTMLInputElement>(null)
  const [cpf, setCpf] = useState('')
  const [assignment, setAssignment] = useState<Assignment>({ roleId: null, room: '', notes: '' })
  const [lastSaved, setLastSaved] = useState<string | null>(null)
  const digits = cpfDigits(cpf)
  const invalid = digits.length === 11 ? cpfError(cpf) : null
  const ready = digits.length === 11 && invalid === null

  const saved = (member: StaffMember, keepOpen: boolean) => {
    onSaved()
    if (!keepOpen) {
      onClose()
      return
    }
    // Em sequência, função e sala ficam para acelerar o cadastro de uma mesma sala.
    setLastSaved(member.fullName)
    setCpf('')
    setAssignment((current) => ({ ...current, notes: '' }))
    cpfRef.current?.focus()
  }

  return (
    <>
      <DialogHeader>
        <DialogTitle>Adicionar colaborador ao evento</DialogTitle>
      </DialogHeader>
      <DialogBody className="flex flex-col gap-4 pb-0">
        {lastSaved && (
          <p role="status" className="rounded-md bg-soft px-3 py-2 text-sm text-brand-strong">
            {lastSaved} adicionado(a). Função e sala foram mantidas para o próximo.
          </p>
        )}
        <FormField id="add-cpf" label="CPF" required error={invalid} hint={ready ? undefined : 'Digite o CPF para verificar se a pessoa já está na sua base.'}>
          {(control) => (
            <Input
              {...control}
              ref={cpfRef}
              value={cpf}
              inputMode="numeric"
              autoComplete="off"
              autoFocus
              placeholder="000.000.000-00"
              onChange={(e) => {
                setCpf(maskCpfInput(e.target.value))
                setLastSaved(null)
              }}
            />
          )}
        </FormField>
      </DialogBody>
      {ready ? (
        <PersonStep
          key={digits}
          eventId={eventId}
          cpf={digits}
          roles={roles}
          roomNumbers={roomNumbers}
          assignment={assignment}
          onAssignment={(patch) => setAssignment((current) => ({ ...current, ...patch }))}
          onSaved={saved}
          onClose={onClose}
        />
      ) : (
        <DialogFooter className="mt-4">
          <Button type="button" variant="outline" onClick={onClose}>
            {lastSaved ? 'Fechar' : 'Cancelar'}
          </Button>
        </DialogFooter>
      )}
    </>
  )
}

interface PersonStepProps {
  eventId: string
  cpf: string
  roles: RoleOption[]
  roomNumbers: string[]
  assignment: Assignment
  onAssignment: (patch: Partial<Assignment>) => void
  onSaved: (member: StaffMember, keepOpen: boolean) => void
  onClose: () => void
}

/** Segunda etapa: resultado da consulta e dados da alocação. */
function PersonStep({ eventId, cpf, roles, roomNumbers, assignment, onAssignment, onSaved, onClose }: PersonStepProps) {
  const lookup = useRemote(`add-staff|${eventId}|${cpf}`, (signal) => lookUp(eventId, cpf, signal))
  const [fullName, setFullName] = useState('')
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const result = lookup.data

  if (!result || result.kind === 'in-event') {
    return (
      <>
        <DialogBody className="pt-4">
          {lookup.status === 'error' ? (
            <ErrorAlert error={lookup.error} onRetry={lookup.reload} />
          ) : result ? (
            <p role="status" className="rounded-md border border-warning/40 bg-warning/5 px-3 py-2 text-sm text-ink">
              <strong className="font-medium">{result.member.fullName}</strong> já está neste evento{result.member.room ? `, sala ${result.member.room}` : ''}
              {result.member.roleName ? `, como ${result.member.roleName}` : ', sem função'}.
            </p>
          ) : (
            <p role="status" className="flex items-center gap-2 text-sm text-muted-foreground">
              <Loader2 aria-hidden="true" className="size-4 animate-spin motion-reduce:animate-none" /> Verificando na base…
            </p>
          )}
        </DialogBody>
        <DialogFooter>
          <Button type="button" variant="outline" onClick={onClose}>
            Fechar
          </Button>
        </DialogFooter>
      </>
    )
  }

  const person = result.kind === 'found' ? result.person : null
  const nameError = !person && touched && fullName.trim() === '' ? 'Informe o nome completo.' : null
  const unknownRoom =
    roomNumbers.length > 0 &&
    assignment.room.trim() !== '' &&
    !roomNumbers.some((number) => number.localeCompare(assignment.room.trim(), 'pt-BR', { sensitivity: 'base' }) === 0)

  const save = async (keepOpen: boolean) => {
    setTouched(true)
    if ((!person && fullName.trim() === '') || busy) return
    setBusy(true)
    setError(null)
    try {
      const member = await addStaffMember(eventId, {
        fullName: person?.fullName ?? fullName.trim(),
        cpf,
        roleId: assignment.roleId,
        room: textOrNull(assignment.room),
        notes: textOrNull(assignment.notes),
      })
      onSaved(member, keepOpen)
    } catch (reason) {
      setError(toApiError(reason))
      setBusy(false)
    }
  }

  return (
    <form
      noValidate
      onSubmit={(event: FormEvent) => {
        event.preventDefault()
        void save(false)
      }}
    >
      <DialogBody className="flex flex-col gap-4 pt-4">
        {error && <ErrorAlert error={error} />}
        <div role="status" className="flex flex-wrap items-center gap-x-3 gap-y-1 rounded-md border border-line bg-canvas px-3 py-2 text-sm">
          {person ? (
            <>
              {person.status === 'Registered' ? (
                <>
                  <Users aria-hidden="true" className="size-4 text-primary" />
                  <span className="min-w-0 flex-1">
                    <span className="font-medium text-ink">Já tem cadastro no sistema.</span> Ao salvar, entra também na sua base; telefone e endereço
                    aparecem depois que a pessoa aceitar pelo link do evento.
                  </span>
                </>
              ) : (
                <>
                  <CircleCheck aria-hidden="true" className="size-4 text-success" />
                  <span className="font-medium text-ink">Já está na sua base</span>
                </>
              )}
              {person.status === 'Pending' && <PendingBadge />}
              {person.isFavorite && (
                <span className="inline-flex items-center gap-1 text-xs font-medium text-warning">
                  <Star aria-hidden="true" className="size-3.5 fill-warning" /> Favorito
                </span>
              )}
            </>
          ) : (
            <>
              <UserPlus aria-hidden="true" className="size-4 text-primary" />
              <span className="min-w-0 flex-1">
                <span className="font-medium text-ink">Não está na sua base.</span> Informe o nome: a pessoa será alocada e entrará na base como cadastro pendente.
              </span>
            </>
          )}
        </div>
        <FormField id="add-name" label="Nome completo" required error={nameError}>
          {(control) => (
            <LockableInput
              {...control}
              locked={person !== null}
              value={person?.fullName ?? fullName}
              maxLength={150}
              autoComplete="off"
              autoFocus={person === null}
              onChange={(e) => setFullName(e.target.value)}
            />
          )}
        </FormField>
        <div className="grid gap-4 sm:grid-cols-[2fr_1fr]">
          <FormField id="add-role" label="Função" hint={assignment.roleId === null ? 'Pode ser atribuída depois.' : undefined}>
            {(control) => (
              <Select value={assignment.roleId ?? NO_ROLE} onValueChange={(roleId) => onAssignment({ roleId: roleId === NO_ROLE ? null : roleId })}>
                <SelectTrigger {...control}>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value={NO_ROLE}>Sem função</SelectItem>
                  {roles.map((role) => (
                    <SelectItem key={role.id} value={role.id}>
                      {role.name}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            )}
          </FormField>
          <FormField id="add-room" label="Sala" hint={unknownRoom ? 'Atenção: sala não cadastrada neste evento.' : 'Opcional. Ex.: 101'}>
            {(control) => (
              <>
                <Input {...control} value={assignment.room} maxLength={50} autoComplete="off" list="add-room-options" onChange={(e) => onAssignment({ room: e.target.value })} />
                <datalist id="add-room-options">
                  {roomNumbers.map((number) => (
                    <option key={number} value={number} />
                  ))}
                </datalist>
              </>
            )}
          </FormField>
        </div>
        {person && person.preferredRoles.length > 0 && (
          <div className="flex flex-wrap items-center gap-2 text-sm">
            <span className="text-muted-foreground">Funções de interesse:</span>
            {person.preferredRoles.map((role, index) => (
              <Button key={role.id} type="button" variant="outline" size="sm" aria-pressed={assignment.roleId === role.id} onClick={() => onAssignment({ roleId: role.id })}>
                {index + 1}ª {role.name}
              </Button>
            ))}
          </div>
        )}
        <FormField id="add-notes" label="Observação">
          {(control) => <Textarea {...control} value={assignment.notes} maxLength={500} rows={2} onChange={(e) => onAssignment({ notes: e.target.value })} />}
        </FormField>
      </DialogBody>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose} disabled={busy}>
          Cancelar
        </Button>
        <Button type="button" variant="outline" disabled={busy} onClick={() => void save(true)}>
          Salvar e adicionar outro
        </Button>
        <Button type="submit" variant="primary" disabled={busy}>
          {busy ? 'Salvando…' : 'Salvar'}
        </Button>
      </DialogFooter>
    </form>
  )
}
