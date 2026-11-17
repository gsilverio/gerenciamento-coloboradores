import { CheckCircle2, Link2Off, Loader2, Lock, RotateCcw, Send } from 'lucide-react'
import { useRef, useState, type FormEvent, type ReactNode } from 'react'
import { useParams } from 'react-router-dom'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Checkbox } from '../../../components/ui/checkbox'
import { Input } from '../../../components/ui/input'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../../../components/ui/select'
import { Textarea } from '../../../components/ui/textarea'
import { useRemote } from '../../../hooks/useRemote'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { AuthShell } from '../../auth/components/AuthShell'
import { maskCpfInput, textOrNull } from '../../events/format'
import { maskPhoneInput, maskPostalCodeInput, onlyDigits } from '../format'
import { getSignUpTenant, listSignUpRoles, signUp, type SignUpTenant } from '../services/collaboratorsService'
import { brazilianStates } from '../types'

const NO_ROLE = '__none'

interface Draft {
  fullName: string
  cpf: string
  phone: string
  preferredRoleId: string | null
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
  preferredRoleId: null,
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
    cpf: onlyDigits(draft.cpf).length !== 11 ? 'Informe os 11 dígitos do CPF.' : null,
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

/**
 * "Trabalhe Conosco" de uma empresa (slug na URL): autocadastro público na base de colaboradores, sem login. Os dados
 * ficam disponíveis para a coordenação da empresa vincular a pessoa a eventos; o envio não cria acesso ao sistema.
 * Link de empresa inexistente ou inativa mostra aviso em vez do formulário.
 */
export function SignUpPage() {
  const { slug = '' } = useParams()
  const tenant = useRemote(`sign-up-tenant|${slug}`, (signal) => getSignUpTenant(slug, signal))

  if (tenant.status === 'success') return <SignUpForm key={tenant.data.slug} tenant={tenant.data} />

  if (tenant.status === 'error' && tenant.error.status === 404) {
    return (
      <AuthShell title="Link de cadastro inválido" footnote={null}>
        <div className="flex flex-col items-center gap-4 text-center">
          <Link2Off aria-hidden="true" className="size-12 text-muted-foreground" />
          <p className="text-sm text-muted-foreground">
            Este link não corresponde a nenhuma empresa com cadastro aberto. Confira o endereço recebido ou peça um novo link à coordenação.
          </p>
        </div>
      </AuthShell>
    )
  }

  return (
    <AuthShell title="Trabalhe conosco" footnote={null}>
      {tenant.status === 'error' ? (
        <div className="flex flex-col gap-4">
          <ErrorAlert error={tenant.error} />
          <Button type="button" variant="outline" size="lg" className="h-11 gap-2" onClick={tenant.reload}>
            <RotateCcw aria-hidden="true" className="size-4" /> Tentar novamente
          </Button>
        </div>
      ) : (
        <p role="status" className="flex items-center justify-center gap-2 text-sm text-muted-foreground">
          <Loader2 aria-hidden="true" className="size-4 animate-spin motion-reduce:animate-none" /> Carregando…
        </p>
      )}
    </AuthShell>
  )
}

function SignUpForm({ tenant }: { tenant: SignUpTenant }) {
  const roles = useRemote(`sign-up-roles|${tenant.slug}`, (signal) => listSignUpRoles(tenant.slug, signal))
  const formRef = useRef<HTMLFormElement>(null)
  const [draft, setDraft] = useState<Draft>(emptyDraft)
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const [done, setDone] = useState(false)

  const update = (patch: Partial<Draft>) => setDraft((current) => ({ ...current, ...patch }))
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
      await signUp(tenant.slug, {
        fullName: draft.fullName.trim(),
        cpf: onlyDigits(draft.cpf),
        phone: onlyDigits(draft.phone),
        preferredRoleId: draft.preferredRoleId,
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
      setDone(true)
      window.scrollTo({ top: 0 })
    } catch (reason) {
      setError(toApiError(reason))
      window.scrollTo({ top: 0, behavior: 'smooth' })
    } finally {
      setBusy(false)
    }
  }

  const footnote = (
    <p className="mt-6 flex items-center justify-center gap-2 text-center text-xs text-muted-foreground">
      <Lock aria-hidden="true" className="size-3.5 shrink-0" />
      Seus dados são usados por {tenant.name} somente para convocação para os eventos.
    </p>
  )

  if (done) {
    return (
      <AuthShell title="Cadastro enviado" size="md" footnote={footnote}>
        <div role="status" className="flex flex-col items-center gap-4 text-center">
          <CheckCircle2 aria-hidden="true" className="size-12 text-success" />
          <p className="text-sm text-muted-foreground">
            Obrigado! Seu cadastro entrou na base de colaboradores de {tenant.name}. Quando houver um evento, a coordenação entra em contato pelo
            telefone informado. Você já pode fechar esta página.
          </p>
        </div>
      </AuthShell>
    )
  }

  return (
    <AuthShell
      title="Trabalhe conosco"
      description={`Cadastre-se para atuar nos eventos de ${tenant.name}. A coordenação usa estes dados para montar as equipes e entrar em contato.`}
      size="xl"
      footnote={footnote}
    >
      <form ref={formRef} onSubmit={(event) => void submit(event)} noValidate className="flex flex-col gap-8">
        {error && <ErrorAlert error={error} />}

        <Section title="Dados pessoais">
          <div className="grid gap-4 sm:grid-cols-2">
            <FormField id="signup-fullName" label="Nome completo" required error={shown('fullName')} className="sm:col-span-2">
              {(control) => (
                <Input {...control} size="lg" value={draft.fullName} maxLength={150} autoComplete="name" autoFocus onChange={(e) => update({ fullName: e.target.value })} />
              )}
            </FormField>
            <FormField id="signup-cpf" label="CPF" required error={shown('cpf')}>
              {(control) => (
                <Input
                  {...control}
                  size="lg"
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
            <FormField id="signup-postalCode" label="CEP" required error={shown('postalCode')} className="sm:col-span-2">
              {(control) => (
                <Input
                  {...control}
                  size="lg"
                  value={draft.postalCode}
                  inputMode="numeric"
                  autoComplete="postal-code"
                  placeholder="00000-000"
                  onChange={(e) => update({ postalCode: maskPostalCodeInput(e.target.value) })}
                />
              )}
            </FormField>
            <FormField id="signup-street" label="Logradouro" required error={shown('street')} className="sm:col-span-4">
              {(control) => (
                <Input
                  {...control}
                  size="lg"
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
              {(control) => <Input {...control} size="lg" value={draft.district} maxLength={80} onChange={(e) => update({ district: e.target.value })} />}
            </FormField>
            <FormField id="signup-city" label="Cidade" required error={shown('city')} className="sm:col-span-3">
              {(control) => (
                <Input {...control} size="lg" value={draft.city} maxLength={80} autoComplete="address-level2" onChange={(e) => update({ city: e.target.value })} />
              )}
            </FormField>
            <FormField id="signup-state" label="UF" required error={shown('state')} className="sm:col-span-1">
              {(control) => (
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

        <Section title="Como você quer atuar">
          <div className="grid gap-4">
            <FormField
              id="signup-role"
              label="Função de interesse"
              hint={roles.status === 'error' ? 'Não foi possível carregar as funções; você pode enviar sem escolher.' : 'Opcional.'}
            >
              {(control) => (
                <Select
                  value={draft.preferredRoleId ?? NO_ROLE}
                  onValueChange={(value) => update({ preferredRoleId: value === NO_ROLE ? null : value })}
                  disabled={roles.status !== 'success'}
                >
                  <SelectTrigger {...control} size="lg">
                    <SelectValue placeholder={roles.status === 'loading' ? 'Carregando…' : undefined} />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value={NO_ROLE}>Qualquer função</SelectItem>
                    {(roles.data ?? []).map((role) => (
                      <SelectItem key={role.id} value={role.id}>
                        {role.name}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              )}
            </FormField>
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
              Autorizo {tenant.name} a usar estes dados para me convocar e organizar os eventos.
              <span aria-hidden="true" className="text-danger"> *</span>
            </label>
          </div>
          {shown('consentAccepted') && (
            <p id="signup-consentAccepted-error" className="text-xs text-danger">
              {shown('consentAccepted')}
            </p>
          )}
        </div>

        <div className="flex flex-col gap-3 border-t border-line pt-6 sm:flex-row sm:items-center sm:justify-end">
          <Button type="submit" variant="primary" size="lg" className="h-11 gap-2 sm:min-w-48" disabled={busy} aria-busy={busy}>
            {busy ? <Loader2 aria-hidden="true" className="size-4 animate-spin motion-reduce:animate-none" /> : <Send aria-hidden="true" className="size-4" />}
            {busy ? 'Enviando…' : 'Enviar cadastro'}
          </Button>
        </div>
      </form>
    </AuthShell>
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
