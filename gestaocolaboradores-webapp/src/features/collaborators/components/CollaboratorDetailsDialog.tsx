import { BriefcaseBusiness, CalendarDays, Clock3, Hourglass, MapPin, MessageSquareText, Phone, Star } from 'lucide-react'
import { Avatar, DetailCard, DetailField, Pill } from '../../../components/DetailParts'
import { Button } from '../../../components/ui/button'
import { Dialog, DialogContent, DialogTitle } from '../../../components/ui/dialog'
import { formatCpf } from '../../events/format'
import { maskPostalCodeInput } from '../format'
import type { Collaborator } from '../types'
import { PhoneLink } from './PhoneLink'

const dateFormatter = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'long', timeZone: 'America/Sao_Paulo' })

/** Ficha de um colaborador da base: identificação no topo e os dados em blocos lado a lado. */
export function CollaboratorDetailsDialog({ collaborator, onOpenChange }: { collaborator: Collaborator | undefined; onOpenChange: (open: boolean) => void }) {
  return (
    <Dialog open={collaborator !== undefined} onOpenChange={onOpenChange}>
      <DialogContent size="lg" className="flex max-h-[90vh] flex-col gap-0 overflow-hidden p-0" aria-describedby={undefined}>
        {collaborator && <Details collaborator={collaborator} onClose={() => onOpenChange(false)} />}
      </DialogContent>
    </Dialog>
  )
}

function Details({ collaborator, onClose }: { collaborator: Collaborator; onClose: () => void }) {
  const hidden = collaborator.isPending || collaborator.awaitingConsent
  const hiddenReason = collaborator.isPending
    ? 'Será informado pela própria pessoa ao concluir o cadastro.'
    : 'Visível depois que a pessoa aceitar o uso dos dados, ao se inscrever pelo link de um evento.'

  return (
    <>
      <header className="border-b border-line bg-canvas px-5 py-6 sm:px-8">
        <div className="flex items-center gap-4 pr-12">
          <Avatar name={collaborator.fullName} size="lg" />
          <div className="min-w-0">
            <DialogTitle className="truncate text-xl font-semibold leading-tight text-ink">{collaborator.fullName}</DialogTitle>
            <p className="mt-0.5 text-sm tabular-nums text-muted-foreground">CPF {formatCpf(collaborator.cpf)}</p>
            <div className="mt-2 flex flex-wrap items-center gap-2">
              {collaborator.isFavorite && (
                <Pill tone="warning" icon={<Star aria-hidden="true" className="size-3.5 fill-warning" />}>
                  Favorito
                </Pill>
              )}
              {collaborator.isPending && (
                <Pill tone="warning" icon={<Clock3 aria-hidden="true" className="size-3.5" />}>
                  Cadastro pendente
                </Pill>
              )}
              {collaborator.awaitingConsent && (
                <Pill tone="primary" icon={<Hourglass aria-hidden="true" className="size-3.5" />}>
                  Aguardando aceite
                </Pill>
              )}
              <Pill tone="muted" icon={<CalendarDays aria-hidden="true" className="size-3.5" />}>
                {collaborator.eventCount === 1 ? '1 evento' : `${collaborator.eventCount} eventos`}
              </Pill>
            </div>
          </div>
        </div>
      </header>

      <div className="min-h-0 flex-1 overflow-y-auto bg-canvas/40 px-5 py-6 sm:px-8">
        <div className="grid gap-4 md:grid-cols-2">
          <DetailCard title="Contato" icon={<Phone />}>
            {hidden ? (
              <HiddenNote>{hiddenReason}</HiddenNote>
            ) : (
              <dl className="grid gap-4">
                <DetailField label="Telefone / WhatsApp">{collaborator.phone && <PhoneLink phone={collaborator.phone} name={collaborator.fullName} />}</DetailField>
              </dl>
            )}
          </DetailCard>

          <DetailCard title="Atuação" icon={<BriefcaseBusiness />}>
            <p className="text-xs text-muted-foreground">Funções de interesse, em ordem de preferência</p>
            {collaborator.isPending ? (
              <p className="mt-2 text-sm text-muted-foreground">Informadas pela pessoa ao concluir o cadastro.</p>
            ) : collaborator.preferredRoles.length === 0 ? (
              <p className="mt-2 text-sm font-medium text-ink">Qualquer função</p>
            ) : (
              <ol className="mt-2 flex flex-col gap-1.5">
                {collaborator.preferredRoles.map((role, index) => (
                  <li key={role.id} className="flex items-center gap-2.5 text-sm text-ink">
                    <span
                      aria-hidden="true"
                      className={`flex size-6 shrink-0 items-center justify-center rounded-full text-xs font-semibold tabular-nums ${
                        index === 0 ? 'bg-primary text-white' : 'bg-muted text-muted-foreground'
                      }`}
                    >
                      {index + 1}
                    </span>
                    <span className="sr-only">{index + 1}ª opção: </span>
                    <span className={index === 0 ? 'font-medium' : ''}>{role.name}</span>
                  </li>
                ))}
              </ol>
            )}
            {collaborator.isFavorite && (
              <p className="mt-3 flex gap-2 rounded-lg bg-warning/10 px-3 py-2 text-xs text-ink">
                <Star aria-hidden="true" className="mt-px size-3.5 shrink-0 fill-warning text-warning" />
                Favorito: alocado automaticamente ao se inscrever pelo link do evento, se houver vaga.
              </p>
            )}
          </DetailCard>

          <DetailCard title="Endereço" icon={<MapPin />} className="md:col-span-2">
            {hidden ? (
              <HiddenNote>{hiddenReason}</HiddenNote>
            ) : (
              <dl className="grid gap-x-6 gap-y-4 sm:grid-cols-2 lg:grid-cols-5">
                <div className="min-w-0 sm:col-span-2">
                  <DetailField label="Logradouro">
                    {collaborator.street && (
                      <>
                        {collaborator.street}, {collaborator.number}
                        {collaborator.complement && ` – ${collaborator.complement}`}
                      </>
                    )}
                  </DetailField>
                </div>
                <DetailField label="Bairro">{collaborator.district}</DetailField>
                <DetailField label="Cidade / UF">{collaborator.city && `${collaborator.city}/${collaborator.state}`}</DetailField>
                <DetailField label="CEP">{collaborator.postalCode && <span className="tabular-nums">{maskPostalCodeInput(collaborator.postalCode)}</span>}</DetailField>
              </dl>
            )}
          </DetailCard>

          {!hidden && collaborator.notes && (
            <DetailCard title="Observação da pessoa" icon={<MessageSquareText />} className="md:col-span-2">
              <p className="whitespace-pre-line text-sm text-ink">{collaborator.notes}</p>
            </DetailCard>
          )}
        </div>
      </div>

      <footer className="flex flex-wrap items-center gap-2 border-t border-line bg-canvas px-5 py-3 sm:px-8">
        <p className="mr-auto text-xs text-muted-foreground">
          {collaborator.isPending ? 'Importado' : 'Na base desde'} {dateFormatter.format(new Date(collaborator.createdAt))}
        </p>
        <Button type="button" variant="outline" onClick={onClose}>
          Fechar
        </Button>
      </footer>
    </>
  )
}

function HiddenNote({ children }: { children: string }) {
  return <p className="rounded-lg border border-dashed border-line px-3 py-2.5 text-sm text-muted-foreground">{children}</p>
}
