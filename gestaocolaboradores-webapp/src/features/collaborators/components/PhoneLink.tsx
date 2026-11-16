import { MessageCircle } from 'lucide-react'
import { formatPhone, whatsAppUrl } from '../format'

/** Telefone formatado; celulares abrem conversa no WhatsApp em nova aba. */
export function PhoneLink({ phone, name }: { phone: string; name: string }) {
  const url = whatsAppUrl(phone)
  const text = formatPhone(phone)
  if (!url) return <span className="tabular-nums">{text}</span>
  return (
    <a
      href={url}
      target="_blank"
      rel="noopener noreferrer"
      className="inline-flex min-h-8 items-center gap-1.5 rounded tabular-nums text-brand hover:underline focus-visible:outline-2 focus-visible:outline-focus"
      aria-label={`${text} — abrir WhatsApp de ${name} em nova aba`}
      onClick={(event) => event.stopPropagation()}
      onKeyDown={(event) => event.stopPropagation()}
    >
      <MessageCircle aria-hidden="true" className="size-3.5 shrink-0" />
      {text}
    </a>
  )
}
