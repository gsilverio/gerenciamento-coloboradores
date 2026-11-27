import { Check, Copy, Link2, MessageCircle, RefreshCw, Timer } from 'lucide-react'
import { useState } from 'react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Checkbox } from '../../../components/ui/checkbox'
import { Dialog, DialogBody, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { Input } from '../../../components/ui/input'
import { Skeleton } from '../../../components/ui/skeleton'
import { useRemote } from '../../../hooks/useRemote'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { formatDate } from '../../events/format'
import type { EventSummary } from '../../events/types'
import { getRegistrationLink, issueRegistrationLink, updateRegistration } from '../services/eventRegistrationService'
import type { RegistrationLink } from '../types'

interface RegistrationLinkDialogProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  event: EventSummary
  /** A versão do evento mudou: a tela precisa recarregá-lo. */
  onChanged: () => void
}

const expiryFormatter = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short', timeZone: 'America/Sao_Paulo' })

/** Link público de inscrição do evento: gerar, renovar, copiar, enviar pelo WhatsApp e liberar ou encerrar as inscrições. */
export function RegistrationLinkDialog({ open, onOpenChange, event, onChanged }: RegistrationLinkDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent aria-describedby={undefined}>
        <DialogHeader>
          <DialogTitle>Link de inscrição</DialogTitle>
        </DialogHeader>
        {open && <RegistrationLinkContent event={event} onChanged={onChanged} />}
        <DialogFooter>
          <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
            Fechar
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

function RegistrationLinkContent({ event, onChanged }: { event: EventSummary; onChanged: () => void }) {
  const remote = useRemote(`registration-link|${event.id}`, (signal) => getRegistrationLink(event.id, signal))
  const [saved, setSaved] = useState<RegistrationLink | null>(null)
  const [replacing, setReplacing] = useState(false)
  const [copied, setCopied] = useState(false)
  const [copyFailed, setCopyFailed] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const link = saved ?? remote.data

  if (!link) {
    return (
      <DialogBody>
        {remote.status === 'error' ? <ErrorAlert error={remote.error} onRetry={remote.reload} /> : <Skeleton className="h-32 w-full" />}
      </DialogBody>
    )
  }

  const url = `${window.location.origin}/i/${link.code ?? ''}`
  const message = `Inscrição para ${event.name}, em ${formatDate(event.date)}${event.location ? `, ${event.location}` : ''}: ${url}`

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(url)
      setCopyFailed(false)
      setCopied(true)
      window.setTimeout(() => setCopied(false), 2500)
    } catch {
      setCopyFailed(true)
    }
  }

  const run = async (action: () => Promise<RegistrationLink>) => {
    if (busy) return
    setBusy(true)
    setError(null)
    try {
      setSaved(await action())
      setReplacing(false)
      onChanged()
    } catch (reason) {
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }
  const issue = (keepCode: boolean) => run(() => issueRegistrationLink(event.id, keepCode, link.version))
  const toggle = (enabled: boolean) => run(() => updateRegistration(event.id, enabled, link.version))

  const reload = () => {
    setSaved(null)
    setError(null)
    remote.reload()
  }

  return (
    <DialogBody className="flex flex-col gap-4">
      {error && <ErrorAlert error={error} onRetry={error.status === 409 ? reload : undefined} />}
      <p className="text-sm text-muted-foreground">
        Envie este link aos colaboradores. Quem já tem cadastro se inscreve só com o CPF; quem não tem preenche o cadastro e já entra na lista do evento. O link vale
        7 dias, sem passar do dia do evento.
      </p>
      {link.code === null || link.isPast ? (
        link.isPast ? (
          <p role="status" className="rounded-md border border-line bg-canvas px-3 py-2 text-sm text-muted-foreground">A data do evento já passou: não há mais inscrições por link.</p>
        ) : (
          <Button type="button" variant="primary" className="w-fit" disabled={busy} onClick={() => void issue(false)}>
            <Link2 /> Gerar link
          </Button>
        )
      ) : (
        <>
          <FormField id="registration-link" label="Link deste evento" error={copyFailed ? 'Não foi possível copiar. Selecione o link e copie manualmente.' : null}>
            {(control) => <Input {...control} readOnly value={url} onFocus={(e) => e.target.select()} />}
          </FormField>
          <div className="flex flex-wrap gap-2">
            <Button type="button" variant="primary" onClick={() => void copy()}>
              {copied ? <Check /> : <Copy />}
              <span aria-live="polite">{copied ? 'Link copiado' : 'Copiar link'}</span>
            </Button>
            <Button asChild variant="outline">
              <a href={`https://wa.me/?text=${encodeURIComponent(message)}`} target="_blank" rel="noopener noreferrer">
                <MessageCircle /> Enviar pelo WhatsApp
              </a>
            </Button>
          </div>
          <div className="flex flex-col gap-3 border-t border-line pt-4">
            <p role="status" className={`flex items-center gap-2 text-sm ${link.isExpired ? 'font-medium text-danger' : 'text-ink'}`}>
              <Timer aria-hidden="true" className="size-4 shrink-0" />
              {link.expiresAt && `${link.isExpired ? 'Expirou em' : 'Vale até'} ${expiryFormatter.format(new Date(link.expiresAt))}`}
            </p>
            {replacing ? (
              <div className="flex flex-col gap-2 rounded-md border border-warning/40 bg-warning/5 p-3 text-sm">
                <p>O link atual deixará de funcionar imediatamente para todos que o receberam.</p>
                <div className="flex flex-wrap gap-2">
                  <Button type="button" variant="primary" disabled={busy} onClick={() => void issue(false)}>
                    Gerar link novo
                  </Button>
                  <Button type="button" variant="outline" disabled={busy} onClick={() => setReplacing(false)}>
                    Cancelar
                  </Button>
                </div>
              </div>
            ) : (
              <div className="flex flex-wrap gap-2">
                <Button type="button" variant="outline" disabled={busy} onClick={() => void issue(true)}>
                  <RefreshCw /> Renovar por 7 dias
                </Button>
                <Button type="button" variant="outline" disabled={busy} onClick={() => setReplacing(true)}>
                  <Link2 /> Gerar outro link
                </Button>
              </div>
            )}
          </div>
          <div className="flex items-start gap-3 border-t border-line pt-4">
            <Checkbox
              id="registration-enabled"
              size="md"
              className="mt-0.5"
              checked={link.isEnabled}
              disabled={busy}
              aria-describedby="registration-enabled-hint"
              onCheckedChange={(checked) => void toggle(checked === true)}
            />
            <div className="text-sm">
              <label htmlFor="registration-enabled" className="cursor-pointer font-medium text-ink">
                Receber inscrições por este link
              </label>
              <p id="registration-enabled-hint" aria-live="polite" className="text-xs text-muted-foreground">
                {link.isPast
                  ? 'A data do evento já passou: o link não recebe mais inscrições.'
                  : link.isEnabled
                    ? 'O link recebe inscrições dentro do prazo acima.'
                    : 'Inscrições encerradas: quem abrir o link verá esse aviso.'}
              </p>
            </div>
          </div>
        </>
      )}
    </DialogBody>
  )
}
