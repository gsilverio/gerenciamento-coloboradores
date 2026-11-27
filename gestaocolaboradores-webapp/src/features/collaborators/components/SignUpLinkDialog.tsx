import { Check, Copy, Link2, MessageCircle, RefreshCw, Timer } from 'lucide-react'
import { useState } from 'react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Dialog, DialogBody, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { Input } from '../../../components/ui/input'
import { Skeleton } from '../../../components/ui/skeleton'
import { useRemote } from '../../../hooks/useRemote'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { getSignUpLink, issueSignUpLink, type SignUpLink } from '../services/collaboratorsService'

const expiryFormatter = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short', timeZone: 'America/Sao_Paulo' })

/** Link do Trabalhe Conosco da empresa: gerar, renovar por 7 dias, trocar, copiar e enviar pelo WhatsApp. */
export function SignUpLinkDialog({ open, onOpenChange, tenantName }: { open: boolean; onOpenChange: (open: boolean) => void; tenantName: string }) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent aria-describedby={undefined}>
        <DialogHeader>
          <DialogTitle>Link do cadastro na base</DialogTitle>
        </DialogHeader>
        {open && <SignUpLinkContent tenantName={tenantName} />}
        <DialogFooter>
          <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
            Fechar
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

function SignUpLinkContent({ tenantName }: { tenantName: string }) {
  const remote = useRemote('sign-up-link', (signal) => getSignUpLink(signal))
  const [saved, setSaved] = useState<SignUpLink | null>(null)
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

  const url = `${window.location.origin}/c/${link.code ?? ''}`
  const message = `Cadastre-se para trabalhar nos eventos de ${tenantName}: ${url}`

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

  const issue = async (keepCode: boolean) => {
    if (busy) return
    setBusy(true)
    setError(null)
    try {
      setSaved(await issueSignUpLink(keepCode, link.version))
      setReplacing(false)
    } catch (reason) {
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }

  const reload = () => {
    setSaved(null)
    setError(null)
    remote.reload()
  }

  return (
    <DialogBody className="flex flex-col gap-4">
      {error && <ErrorAlert error={error} onRetry={error.status === 409 ? reload : undefined} />}
      <p className="text-sm text-muted-foreground">
        Divulgue este link para quem quer trabalhar nos eventos: a pessoa preenche o cadastro e entra na base, sem acesso ao sistema. O link vale 7 dias; depois
        renove ou gere outro.
      </p>
      {link.code === null ? (
        <Button type="button" variant="primary" className="w-fit" disabled={busy} onClick={() => void issue(false)}>
          <Link2 /> Gerar link
        </Button>
      ) : (
        <>
          <FormField id="sign-up-link" label="Link do cadastro" error={copyFailed ? 'Não foi possível copiar. Selecione o link e copie manualmente.' : null}>
            {(control) => <Input {...control} readOnly value={url} onFocus={(e) => e.target.select()} />}
          </FormField>
          <div className="flex flex-wrap gap-2">
            <Button type="button" variant="primary" disabled={link.isExpired} onClick={() => void copy()}>
              {copied ? <Check /> : <Copy />}
              <span aria-live="polite">{copied ? 'Link copiado' : 'Copiar link'}</span>
            </Button>
            {!link.isExpired && (
              <Button asChild variant="outline">
                <a href={`https://wa.me/?text=${encodeURIComponent(message)}`} target="_blank" rel="noopener noreferrer">
                  <MessageCircle /> Enviar pelo WhatsApp
                </a>
              </Button>
            )}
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
        </>
      )}
    </DialogBody>
  )
}
