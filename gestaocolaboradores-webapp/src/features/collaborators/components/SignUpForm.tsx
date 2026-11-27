import { Eraser, Loader2, Send } from 'lucide-react'
import { useRef, useState, type FormEvent, type ReactNode } from 'react'
import { PublicErrorAlert } from '../../../components/PublicErrorAlert'
import { FormField } from '../../../components/FormField'
import { LockableInput } from '../../../components/LockableInput'
import { Button } from '../../../components/ui/button'
import { Checkbox } from '../../../components/ui/checkbox'
import { Input } from '../../../components/ui/input'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import { Textarea } from '../../../components/ui/textarea'
import { useRemote } from '../../../hooks/useRemote'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { cpfError, maskCpfInput, textOrNull } from '../../events/format'
import { useAddressLookup } from '../hooks/useAddressLookup'
import { maskPhoneInput, maskPostalCodeInput, onlyDigits } from '../format'
import { listSignUpRoles } from '../services/collaboratorsService'
import type { PostalAddress } from '../services/viaCepService'
import { brazilianStates, type SignUpInput } from '../types'

const NO_ROLE = '__none'
const noLocks = { street: false, district: false, city: false, state: false }
const emptyAddress: PostalAddress = { street: '', district: '', city: '', state: '' }

const postalCodeHints = {
  idle: 'O endereço é preenchido pelo CEP.',
  loading: 'Buscando endereço…',
  found: 'Endereço preenchido. Complete o que faltar.',
  'not-found': 'CEP não encontrado. Confira ou preencha o endereço.',
  error: 'Não foi possível buscar o CEP. Preencha o endereço.',
}

interface Draft {
  fullName: string
  cpf: string
  phone: string
  /** Funções em ordem de preferência; vazio = sem escolha. */
  roleIds: [string | null, string | null, string | null]
  postalCode: string
  street: string
  number: string
  complement: string
  district: string
  city: string
  state: string
  notes: string
  consentAccepted: boolean
  website: string
}

const emptyDraft: Draft = {
  fullName: '',
  cpf: '',
  phone: '',
  roleIds: [null, null, null],
  postalCode: '',
  street: '',
  number: '',
  complement: '',
  district: '',
  city: '',
  state: '',
  notes: '',
  consentAccepted: false,
  website: '',
}

function validate(draft: Draft) {
  const required = (value: string, message: string) => (value.trim() === '' ? message : null)
  const phoneDigits = onlyDigits(draft.phone)
  return {
    fullName: required(draft.fullName, 'Informe o nome completo.'),
    cpf: cpfError(draft.cpf),
    phone: phoneDigits.length < 10 ? 'Informe o telefone com DDD.' : null,
    postalCode: onlyDigits(draft.postalCode).length !== 8 ? 'Informe os 8 dígitos do CEP.' : null,
    street: required(draft.street, 'Informe o logradouro.'),
    number: required(draft.number, 'Informe o número (ou S/N).'),
    district: required(draft.district, 'Informe o bairro.'),
    city: required(draft.city, 'Informe a cidade.'),
    state: draft.state === '' ? 'Selecione a UF.' : null,
    consentAccepted: draft.consentAccepted ? null : 'Marque para concluir o cadastro.',
  }
}

type FieldErrors = ReturnType<typeof validate>

/** Ordem dos campos na tela, para levar o foco ao primeiro com erro. */
const fieldOrder: (keyof FieldErrors)[] = ['fullName', 'cpf', 'phone', 'postalCode', 'street', 'number', 'district', 'city', 'state', 'consentAccepted']

interface SignUpFormProps {
  /** Empresa que recebe os dados (funções oferecidas e texto do aceite). */
  tenantName: string
  /** Endereço público das funções da empresa (do link de cadastro ou do link do evento). */
  rolesPath: string
  submitLabel: string
  /** CPF já informado em etapa anterior: preenchido e somente leitura. */
  fixedCpf?: string
  /** Aceite já dado em etapa anterior (CPF da inscrição em evento): o formulário não pergunta de novo. */
  consentGiven?: boolean
  /** Envia o cadastro; em sucesso, quem chama troca a tela. Erros são exibidos pelo formulário. */
  onSubmit: (input: SignUpInput) => Promise<void>
}

/** Formulário público de cadastro, usado no Trabalhe Conosco e na inscrição em evento. */
export function SignUpForm({ tenantName, rolesPath, submitLabel, fixedCpf, consentGiven = false, onSubmit }: SignUpFormProps) {
  const roles = useRemote(`sign-up-roles|${rolesPath}`, (signal) => listSignUpRoles(rolesPath, signal))
  const formRef = useRef<HTMLFormElement>(null)
  const initialDraft = (): Draft => ({ ...emptyDraft, cpf: maskCpfInput(fixedCpf ?? ''), consentAccepted: consentGiven })
  const [draft, setDraft] = useState<Draft>(initialDraft)
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)

  const update = (patch: Partial<Draft>) => setDraft((current) => ({ ...current, ...patch }))
  /** Limpar uma opção traz as seguintes para cima: a ordem nunca tem lacuna. */
  const changeRole = (index: number, roleId: string | null) => {
    const chosen = draft.roleIds.map((current, position) => (position === index ? roleId : current)).filter((id) => id !== null)
    update({ roleIds: [chosen[0] ?? null, chosen[1] ?? null, chosen[2] ?? null] })
  }
  const addressLookup = useAddressLookup()
  const [locked, setLocked] = useState(noLocks)
  const changePostalCode = async (value: string) => {
    const postalCode = maskPostalCodeInput(value)
    if (postalCode === draft.postalCode) return
    // O que veio do CEP anterior sai; o que a pessoa digitou fica.
    setDraft((current) => ({
      ...current,
      postalCode,
      street: locked.street ? '' : current.street,
      district: locked.district ? '' : current.district,
      city: locked.city ? '' : current.city,
      state: locked.state ? '' : current.state,
    }))
    setLocked(noLocks)
    const address = await addressLookup.lookup(onlyDigits(postalCode))
    if (!address) return
    const found = { ...emptyAddress, ...address }
    setDraft((current) => ({
      ...current,
      street: found.street || current.street,
      district: found.district || current.district,
      city: found.city || current.city,
      state: found.state || current.state,
    }))
    setLocked({ street: found.street !== '', district: found.district !== '', city: found.city !== '', state: found.state !== '' })
  }
  /** Limpa o que a pessoa pode editar; o CPF da etapa anterior fica. O endereço bloqueado sai junto com o CEP de onde veio. */
  const clear = () => {
    setDraft(initialDraft())
    setLocked(noLocks)
    void addressLookup.lookup('')
    setTouched(false)
    setError(null)
    formRef.current?.querySelector<HTMLElement>('#signup-fullName')?.focus()
  }
  const errors = validate(draft)
  const shown = (field: keyof FieldErrors) => (touched ? errors[field] : null)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setTouched(true)
    const firstInvalid = fieldOrder.find((field) => errors[field] !== null)
    if (firstInvalid) {
      formRef.current?.querySelector<HTMLElement>(`#signup-${firstInvalid}`)?.focus()
      return
    }
    if (busy) return
    setBusy(true)
    setError(null)
    try {
      await onSubmit({
        fullName: draft.fullName.trim(),
        cpf: onlyDigits(draft.cpf),
        phone: onlyDigits(draft.phone),
        preferredRoleId: draft.roleIds[0],
        secondRoleId: draft.roleIds[1],
        thirdRoleId: draft.roleIds[2],
        postalCode: onlyDigits(draft.postalCode),
        street: draft.street.trim(),
        number: draft.number.trim(),
        complement: textOrNull(draft.complement),
        district: draft.district.trim(),
        city: draft.city.trim(),
        state: draft.state,
        notes: textOrNull(draft.notes),
        consentAccepted: draft.consentAccepted,
        website: draft.website,
      })
    } catch (reason) {
      setError(toApiError(reason))
      window.scrollTo({ top: 0, behavior: 'smooth' })
      setBusy(false)
    }
  }

  return (
    <form ref={formRef} onSubmit={(event) => void submit(event)} noValidate className="flex flex-col gap-8">
      {error && <PublicErrorAlert error={error} />}

      <Section title="Dados pessoais">
        <div className="grid gap-4 sm:grid-cols-2">
          <FormField id="signup-fullName" label="Nome completo" required error={shown('fullName')} className="sm:col-span-2">
            {(control) => (
              <Input {...control} size="lg" value={draft.fullName} maxLength={150} autoComplete="name" autoFocus onChange={(e) => update({ fullName: e.target.value })} />
            )}
          </FormField>
          <FormField id="signup-cpf" label="CPF" required error={shown('cpf')}>
            {(control) => (
              <LockableInput
                {...control}
                size="lg"
                locked={fixedCpf !== undefined}
                value={draft.cpf}
                inputMode="numeric"
                autoComplete="off"
                placeholder="000.000.000-00"
                onChange={(e) => update({ cpf: maskCpfInput(e.target.value) })}
              />
            )}
          </FormField>
          <FormField id="signup-phone" label="Telefone / WhatsApp" required error={shown('phone')}>
            {(control) => (
              <Input
                {...control}
                size="lg"
                type="tel"
                value={draft.phone}
                inputMode="tel"
                autoComplete="tel-national"
                placeholder="(00) 00000-0000"
                onChange={(e) => update({ phone: maskPhoneInput(e.target.value) })}
              />
            )}
          </FormField>
        </div>
      </Section>

      <Section title="Endereço" description="Ajuda a coordenação a convocar quem mora mais perto do local do evento.">
        <div className="grid gap-4 sm:grid-cols-6">
          <FormField id="signup-postalCode" label="CEP" required error={shown('postalCode')} hint={postalCodeHints[addressLookup.status]} className="sm:col-span-2">
            {(control) => (
              <Input
                {...control}
                size="lg"
                value={draft.postalCode}
                inputMode="numeric"
                autoComplete="postal-code"
                placeholder="00000-000"
                aria-busy={addressLookup.status === 'loading'}
                onChange={(e) => void changePostalCode(e.target.value)}
              />
            )}
          </FormField>
          <FormField id="signup-street" label="Logradouro" required error={shown('street')} className="sm:col-span-4">
            {(control) => (
              <LockableInput
                {...control}
                size="lg"
                locked={locked.street}
                value={draft.street}
                maxLength={150}
                autoComplete="address-line1"
                placeholder="Rua, avenida, travessa…"
                onChange={(e) => update({ street: e.target.value })}
              />
            )}
          </FormField>
          <FormField id="signup-number" label="Número" required error={shown('number')} className="sm:col-span-2">
            {(control) => <Input {...control} size="lg" value={draft.number} maxLength={10} placeholder="S/N se não houver" onChange={(e) => update({ number: e.target.value })} />}
          </FormField>
          <FormField id="signup-complement" label="Complemento" className="sm:col-span-4">
            {(control) => (
              <Input
                {...control}
                size="lg"
                value={draft.complement}
                maxLength={80}
                autoComplete="address-line2"
                placeholder="Opcional. Ex.: casa 2, bloco B"
                onChange={(e) => update({ complement: e.target.value })}
              />
            )}
          </FormField>
          <FormField id="signup-district" label="Bairro" required error={shown('district')} className="sm:col-span-2">
            {(control) => <LockableInput {...control} size="lg" locked={locked.district} value={draft.district} maxLength={80} onChange={(e) => update({ district: e.target.value })} />}
          </FormField>
          <FormField id="signup-city" label="Cidade" required error={shown('city')} className="sm:col-span-3">
            {(control) => (
              <LockableInput {...control} size="lg" locked={locked.city} value={draft.city} maxLength={80} autoComplete="address-level2" onChange={(e) => update({ city: e.target.value })} />
            )}
          </FormField>
          <FormField id="signup-state" label="UF" required error={shown('state')} className="sm:col-span-1">
            {(control) => locked.state ? <LockableInput {...control} size="lg" locked value={draft.state} /> : (
              <Select value={draft.state} onValueChange={(state) => update({ state })}>
                <SelectTrigger {...control} size="lg">
                  <SelectValue placeholder="UF" />
                </SelectTrigger>
                <SelectContent>
                  {brazilianStates.map((state) => (
                    <SelectItem key={state} value={state}>
                      {state}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            )}
          </FormField>
        </div>
      </Section>

      <p role="status" className="sr-only">
        {addressLookup.status === 'idle' ? '' : postalCodeHints[addressLookup.status]}
      </p>

      <Section title="Como você quer atuar">
        <div className="grid gap-4">
          <p className="text-sm text-muted-foreground">
            Escolha até três funções em ordem de preferência. Se não houver vaga na primeira, a coordenação considera a segunda e depois a terceira.
            {roles.status === 'error' && ' Não foi possível carregar as funções; você pode enviar sem escolher.'}
          </p>
          <div className="grid gap-4">
            {draft.roleIds.map((roleId, index) => (
              <FormField key={index} id={`signup-role-${index + 1}`} label={`${index + 1}ª opção`} hint={index === 0 ? 'Função que você quer exercer.' : 'Opcional.'}>
                {(control) => (
                  <Select
                    value={roleId ?? NO_ROLE}
                    onValueChange={(value) => changeRole(index, value === NO_ROLE ? null : value)}
                    disabled={roles.status !== 'success' || (index > 0 && draft.roleIds[index - 1] === null)}
                  >
                    <SelectTrigger {...control} size="lg">
                      <SelectValue placeholder={roles.status === 'loading' ? 'Carregando…' : undefined} />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value={NO_ROLE}>{index === 0 ? 'Qualquer função' : 'Nenhuma'}</SelectItem>
                      {(roles.data ?? [])
                        .filter((role) => role.id === roleId || !draft.roleIds.includes(role.id))
                        .map((role) => (
                          <SelectItem key={role.id} value={role.id}>
                            {role.name}
                          </SelectItem>
                        ))}
                    </SelectContent>
                  </Select>
                )}
              </FormField>
            ))}
          </div>
          <FormField id="signup-notes" label="Observação" hint="Opcional. Experiência, disponibilidade, certificado de ledor, atendimento especializado…">
            {(control) => <Textarea {...control} value={draft.notes} maxLength={500} rows={3} onChange={(e) => update({ notes: e.target.value })} />}
          </FormField>
        </div>
      </Section>

      {/* Campo-armadilha anti-robô: invisível e fora da navegação; pessoas não o preenchem. */}
      <div aria-hidden="true" className="absolute -left-[10000px] top-auto size-px overflow-hidden">
        <label htmlFor="signup-website">Site</label>
        <input id="signup-website" name="website" type="text" tabIndex={-1} autoComplete="off" value={draft.website} onChange={(e) => update({ website: e.target.value })} />
      </div>

      {!consentGiven && (
        <div className="flex flex-col gap-1.5">
          <div className="flex items-start gap-3 rounded-lg border border-line bg-canvas p-3">
            <Checkbox
              id="signup-consentAccepted"
              size="md"
              className="mt-0.5"
              checked={draft.consentAccepted}
              aria-invalid={!!shown('consentAccepted')}
              aria-describedby={shown('consentAccepted') ? 'signup-consentAccepted-error' : undefined}
              onCheckedChange={(checked) => update({ consentAccepted: checked === true })}
            />
            <label htmlFor="signup-consentAccepted" className="cursor-pointer text-sm text-ink">
              Autorizo {tenantName} a usar estes dados para me convocar e organizar os eventos.
              <span aria-hidden="true" className="text-danger"> *</span>
            </label>
          </div>
          {shown('consentAccepted') && (
            <p id="signup-consentAccepted-error" className="text-xs text-danger">
              {shown('consentAccepted')}
            </p>
          )}
        </div>
      )}

      <div className="flex flex-col-reverse gap-3 border-t border-line pt-6 sm:flex-row sm:items-center sm:justify-end">
        <Button type="button" variant="outline" size="lg" className="h-11 gap-2" disabled={busy} onClick={clear}>
          <Eraser aria-hidden="true" className="size-4" /> Limpar
        </Button>
        <Button type="submit" variant="primary" size="lg" className="h-11 gap-2 sm:min-w-48" disabled={busy} aria-busy={busy}>
          {busy ? <Loader2 aria-hidden="true" className="size-4 animate-spin motion-reduce:animate-none" /> : <Send aria-hidden="true" className="size-4" />}
          {busy ? 'Enviando…' : submitLabel}
        </Button>
      </div>
    </form>
  )
}

function Section({ title, description, children }: { title: string; description?: string; children: ReactNode }) {
  return (
    <fieldset className="flex flex-col gap-4">
      <legend className="mb-4 w-full border-b border-line pb-2">
        <span className="block text-sm font-semibold uppercase tracking-wide text-brand-strong">{title}</span>
        {description && <span className="mt-0.5 block text-xs text-muted-foreground">{description}</span>}
      </legend>
      {children}
    </fieldset>
  )
}
