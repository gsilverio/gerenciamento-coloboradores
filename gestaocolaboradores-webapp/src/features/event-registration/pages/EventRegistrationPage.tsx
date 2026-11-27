import { CalendarDays, CalendarX2, CheckCircle2, Link2Off, Loader2, Lock, MapPin, RotateCcw } from 'lucide-react'
import { useRef, useState, type FormEvent } from 'react'
import { useParams } from 'react-router-dom'
import { PublicErrorAlert } from '../../../components/PublicErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Checkbox } from '../../../components/ui/checkbox'
import { Input } from '../../../components/ui/input'
import { useRemote } from '../../../hooks/useRemote'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { AuthShell } from '../../auth/components/AuthShell'
import { SignUpForm } from '../../collaborators/components/SignUpForm'
import { cpfDigits, cpfError, formatDate, maskCpfInput } from '../../events/format'
import { getPublicEvent, registerByCpf, registerWithSignUp } from '../services/eventRegistrationService'
import type { PublicEvent } from '../types'

/**
 * Inscrição pública em um evento pelo link da coordenação, sem login. A pessoa informa o CPF: se já tem cadastro no sistema,
 * a inscrição termina ali; se não tem, preenche o cadastro completo, que grava a base e a inscrição juntos.
 */
export function EventRegistrationPage() {
  const { code = '' } = useParams()
  const event = useRemote(`public-event|${code}`, (signal) => getPublicEvent(code, signal))

  if (event.status === 'success') return <Registration key={code} event={event.data} code={code} />

  if (event.status === 'error' && event.error.status === 404) {
    return (
      <AuthShell title="Link de inscrição inválido" footnote={null}>
        <div className="flex flex-col items-center gap-4 text-center">
          <Link2Off aria-hidden="true" className="size-12 text-muted-foreground" />
          <p className="text-sm text-muted-foreground">Este link não corresponde a nenhum evento. Confira o endereço recebido ou peça um novo link à coordenação.</p>
        </div>
      </AuthShell>
    )
  }

  return (
    <AuthShell title="Inscrição no evento" footnote={null}>
      {event.status === 'error' ? (
        <div className="flex flex-col gap-4">
          <PublicErrorAlert error={event.error} />
          <Button type="button" variant="outline" size="lg" className="h-11 gap-2" onClick={event.reload}>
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

type Step = { kind: 'cpf' } | { kind: 'sign-up'; cpf: string } | { kind: 'done'; already: boolean }

function Registration({ event, code }: { event: PublicEvent; code: string }) {
  const [step, setStep] = useState<Step>({ kind: 'cpf' })

  const goTo = (next: Step) => {
    setStep(next)
    window.scrollTo({ top: 0 })
  }

  const footnote = (
    <p className="mt-6 flex items-center justify-center gap-2 text-center text-xs text-muted-foreground">
      <Lock aria-hidden="true" className="size-3.5 shrink-0" />
      Seus dados são usados por {event.tenantName} somente para convocação para os eventos.
    </p>
  )

  if (step.kind === 'done') {
    return (
      <AuthShell title={step.already ? 'Você já está na lista' : 'Inscrição recebida'} footnote={footnote}>
        <div className="flex flex-col gap-6">
          <EventDetails event={event} />
          <div role="status" className="flex flex-col items-center gap-4 text-center">
            <CheckCircle2 aria-hidden="true" className="size-12 text-success" />
            <p className="text-sm text-muted-foreground">
              {step.already ? 'Este CPF já está na lista deste evento; não é preciso se inscrever de novo.' : 'Seu nome entrou na lista deste evento.'} A coordenação de{' '}
              {event.tenantName} confirma a alocação. Você já pode fechar esta página.
            </p>
          </div>
        </div>
      </AuthShell>
    )
  }

  if (event.status !== 'Open') {
    const expired = event.status === 'Expired'
    return (
      <AuthShell title={expired ? 'Este link expirou' : 'Inscrições encerradas'} footnote={null}>
        <div className="flex flex-col gap-6">
          <EventDetails event={event} />
          <div className="flex flex-col items-center gap-4 text-center">
            <CalendarX2 aria-hidden="true" className="size-12 text-muted-foreground" />
            <p className="text-sm text-muted-foreground">{expired ? 'O prazo deste link terminou. Peça um novo à coordenação.' : 'Este evento não recebe mais inscrições por este link. Em caso de dúvida, procure a coordenação.'}</p>
          </div>
        </div>
      </AuthShell>
    )
  }

  if (step.kind === 'sign-up') {
    return (
      <AuthShell
        title="Complete seu cadastro"
        onBack={() => goTo({ kind: 'cpf' })}
        description={`Não encontramos um cadastro com este CPF. Preencha seus dados para se cadastrar e se inscrever no evento.`}
        size="xl"
        footnote={footnote}
      >
        <div className="flex flex-col gap-6">
          <EventDetails event={event} />
          <SignUpForm
            tenantName={event.tenantName}
            rolesPath={`/event-links/${encodeURIComponent(code)}/roles`}
            fixedCpf={step.cpf}
            consentGiven
            submitLabel="Cadastrar e se inscrever"
            onSubmit={async (input) => {
              const status = await registerWithSignUp(code, input)
              goTo({ kind: 'done', already: status === 'AlreadyRegistered' })
            }}
          />
        </div>
      </AuthShell>
    )
  }

  return (
    <AuthShell title="Inscrição no evento" description={`Inscreva-se para atuar com ${event.tenantName}.`} footnote={footnote}>
      <div className="flex flex-col gap-6">
        <EventDetails event={event} />
        <CpfForm
          tenantName={event.tenantName}
          onSubmit={async (cpf, website) => {
            const status = await registerByCpf(code, cpf, website)
            goTo(status === 'SignUpRequired' ? { kind: 'sign-up', cpf } : { kind: 'done', already: status === 'AlreadyRegistered' })
          }}
        />
      </div>
    </AuthShell>
  )
}

function CpfForm({ tenantName, onSubmit }: { tenantName: string; onSubmit: (cpf: string, website: string) => Promise<void> }) {
  const inputRef = useRef<HTMLInputElement>(null)
  const [cpf, setCpf] = useState('')
  const [consent, setConsent] = useState(false)
  const [website, setWebsite] = useState('')
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const digits = cpfDigits(cpf)
  const invalid = cpfError(cpf)

  const submit = async (formEvent: FormEvent) => {
    formEvent.preventDefault()
    setTouched(true)
    if (invalid) {
      inputRef.current?.focus()
      return
    }
    if (!consent) {
      document.getElementById('registration-consent')?.focus()
      return
    }
    if (busy) return
    setBusy(true)
    setError(null)
    try {
      await onSubmit(digits, website)
    } catch (reason) {
      setError(toApiError(reason))
      setBusy(false)
    }
  }

  return (
    <form onSubmit={(formEvent) => void submit(formEvent)} noValidate className="flex flex-col gap-4">
      {error && <PublicErrorAlert error={error} />}
      <FormField id="registration-cpf" label="CPF" required error={touched ? invalid : null} hint="Se você já tem cadastro, basta o CPF. Se não tem, pedimos seus dados em seguida.">
        {(control) => (
          <Input
            {...control}
            ref={inputRef}
            size="lg"
            value={cpf}
            inputMode="numeric"
            autoComplete="off"
            placeholder="000.000.000-00"
            onChange={(e) => setCpf(maskCpfInput(e.target.value))}
          />
        )}
      </FormField>
      <div className="flex flex-col gap-1.5">
        <div className="flex items-start gap-3 rounded-lg border border-line bg-canvas p-3">
          <Checkbox
            id="registration-consent"
            size="md"
            className="mt-0.5"
            checked={consent}
            aria-invalid={touched && !consent}
            aria-describedby={touched && !consent ? 'registration-consent-error' : undefined}
            onCheckedChange={(checked) => setConsent(checked === true)}
          />
          <label htmlFor="registration-consent" className="cursor-pointer text-sm text-ink">
            Autorizo {tenantName} a usar meus dados para me convocar e organizar os eventos.
            <span aria-hidden="true" className="text-danger"> *</span>
          </label>
        </div>
        {touched && !consent && (
          <p id="registration-consent-error" className="text-xs text-danger">
            Marque para se inscrever.
          </p>
        )}
      </div>
      {/* Campo-armadilha anti-robô: invisível e fora da navegação; pessoas não o preenchem. */}
      <div aria-hidden="true" className="absolute -left-[10000px] top-auto size-px overflow-hidden">
        <label htmlFor="registration-website">Site</label>
        <input id="registration-website" name="website" type="text" tabIndex={-1} autoComplete="off" value={website} onChange={(e) => setWebsite(e.target.value)} />
      </div>
      <Button type="submit" variant="primary" size="lg" className="h-11 gap-2" disabled={busy} aria-busy={busy}>
        {busy && <Loader2 aria-hidden="true" className="size-4 animate-spin motion-reduce:animate-none" />}
        {busy ? 'Verificando…' : 'Inscrever-me'}
      </Button>
    </form>
  )
}

function EventDetails({ event }: { event: PublicEvent }) {
  return (
    <div className="border-y border-line py-4 text-center">
      <p className="text-base font-semibold text-ink">{event.eventName}</p>
      <p className="mt-1 flex flex-wrap items-center justify-center gap-x-4 gap-y-1 text-sm text-muted-foreground">
        <span className="inline-flex items-center gap-1.5">
          <CalendarDays aria-hidden="true" className="size-4" /> {formatDate(event.date)}
        </span>
        {event.location && (
          <span className="inline-flex items-center gap-1.5">
            <MapPin aria-hidden="true" className="size-4 shrink-0" /> {event.location}
          </span>
        )}
      </p>
    </div>
  )
}
