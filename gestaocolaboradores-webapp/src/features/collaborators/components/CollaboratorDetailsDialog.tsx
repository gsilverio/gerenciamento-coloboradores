import type { ReactNode } from 'react'
import { Button } from '../../../components/ui/button'
import { Dialog, DialogBody, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { formatCpf } from '../../events/format'
import { maskPostalCodeInput } from '../format'
import type { Collaborator } from '../types'
import { PhoneLink } from './PhoneLink'

const dateTimeFormatter = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short', timeZone: 'America/Sao_Paulo' })

/** Ficha completa de um colaborador da base (endereço e observação ficam fora da grade). */
export function CollaboratorDetailsDialog({ collaborator, onOpenChange }: { collaborator: Collaborator | undefined; onOpenChange: (open: boolean) => void }) {
  return (
    <Dialog open={collaborator !== undefined} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-xl">
        {collaborator && (
          <>
            <DialogHeader>
              <DialogTitle>{collaborator.fullName}</DialogTitle>
              <DialogDescription>
                Cadastrado em {dateTimeFormatter.format(new Date(collaborator.createdAt))} · {collaborator.eventCount}{' '}
                {collaborator.eventCount === 1 ? 'evento vinculado' : 'eventos vinculados'}
              </DialogDescription>
            </DialogHeader>
            <DialogBody>
              <dl className="divide-y divide-line text-sm">
                <Row label="CPF">
                  <span className="tabular-nums">{formatCpf(collaborator.cpf)}</span>
                </Row>
                <Row label="Telefone">
                  <PhoneLink phone={collaborator.phone} name={collaborator.fullName} />
                </Row>
                <Row label="Função de interesse">{collaborator.preferredRoleName ?? 'Qualquer função'}</Row>
                <Row label="Endereço">
                  {collaborator.street}, {collaborator.number}
                  {collaborator.complement && ` – ${collaborator.complement}`}
                  <br />
                  {collaborator.district} · {collaborator.city}/{collaborator.state} · CEP {maskPostalCodeInput(collaborator.postalCode)}
                </Row>
                <Row label="Observação">{collaborator.notes ?? <span className="text-muted-foreground">Nenhuma</span>}</Row>
              </dl>
            </DialogBody>
            <DialogFooter>
              <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
                Fechar
              </Button>
            </DialogFooter>
          </>
        )}
      </DialogContent>
    </Dialog>
  )
}

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="grid gap-1 py-2.5 sm:grid-cols-[10rem_1fr] sm:gap-3">
      <dt className="text-muted-foreground">{label}</dt>
      <dd className="min-w-0 whitespace-pre-line break-words">{children}</dd>
    </div>
  )
}
