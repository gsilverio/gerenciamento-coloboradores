import type { KeyboardEvent, ReactNode } from 'react'
import { NavLink } from 'react-router-dom'

/*
 * Abas no formato de ficha de pasta: o grupo fica apoiado numa linha (a borda inferior de quem o contém) e a aba ativa,
 * branca e mais alta, cobre essa linha e "emenda" no conteúdo; as demais ficam recuadas, em tom suave.
 */
const listClass = 'relative z-10 -mb-px flex max-w-full items-end gap-1'
const itemBase =
  'relative inline-flex shrink-0 items-center gap-2 rounded-t-xl border border-b-0 px-4 text-sm whitespace-nowrap transition-[background-color,color,height] duration-200 ease-out focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus [&_svg]:size-4 [&_svg]:shrink-0'
const itemActive =
  'z-10 h-11 border-line bg-surface font-semibold text-ink shadow-[0_-2px_6px_-4px_rgb(15_23_42/0.25)] [&_svg]:text-primary'
const itemIdle = 'mb-px h-10 border-transparent bg-muted/70 font-medium text-muted-foreground hover:bg-muted hover:text-ink'

/** Setas esquerda/direita, Home e End movem entre as abas (padrão WAI-ARIA), ativando a aba focada. */
function moveFocus(event: KeyboardEvent<HTMLDivElement>) {
  const tabs = Array.from(event.currentTarget.querySelectorAll<HTMLButtonElement>('[role="tab"]:not(:disabled)'))
  const current = tabs.indexOf(document.activeElement as HTMLButtonElement)
  if (current < 0) return
  const next =
    event.key === 'ArrowRight' ? (current + 1) % tabs.length
    : event.key === 'ArrowLeft' ? (current - 1 + tabs.length) % tabs.length
    : event.key === 'Home' ? 0
    : event.key === 'End' ? tabs.length - 1
    : null
  const target = next === null ? undefined : tabs[next]
  if (!target) return
  event.preventDefault()
  target.focus()
  target.click()
  // A troca pode remontar a barra (cada visualização monta a sua): o foco volta para a aba ativa do grupo de mesmo nome.
  // A navegação pode ser assíncrona (rota), então tenta por alguns quadros até a nova aba ativa existir.
  const label = event.currentTarget.getAttribute('aria-label') ?? ''
  const selector = `[role="tablist"][aria-label="${CSS.escape(label)}"] [role="tab"][aria-selected="true"]`
  let attempts = 0
  const restore = () => {
    const active = document.querySelector<HTMLElement>(selector)
    if (active && active.textContent === target.textContent) {
      if (document.activeElement !== active) active.focus()
      if (!target.isConnected || attempts > 3) return
    }
    if (++attempts < 20) requestAnimationFrame(restore)
  }
  requestAnimationFrame(restore)
}

/** Grupo de abas da aplicação (controle segmentado): a aba ativa fica destacada em branco com sombra, não só pela cor. */
export function TabList({ label, className = '', children, ...props }: { label: string; className?: string; children: ReactNode; 'data-tour'?: string }) {
  return (
    <div role="tablist" aria-label={label} className={`${listClass} ${className}`} onKeyDown={moveFocus} {...props}>
      {children}
    </div>
  )
}

/** Aba de um `TabList`; só a ativa entra na ordem do Tab, as demais se alcançam pelas setas. */
export function Tab({ active, onClick, icon, children, ...props }: { active: boolean; onClick: () => void; icon?: ReactNode; children: ReactNode; 'data-tour'?: string }) {
  return (
    <button type="button" role="tab" aria-selected={active} {...props} tabIndex={active ? 0 : -1} onClick={onClick} className={`${itemBase} ${active ? itemActive : itemIdle}`}>
      {icon}
      {children}
    </button>
  )
}

/** Abas que são rotas (navegação entre telas), com o mesmo visual das abas de conteúdo. */
export function TabLinks({ label, links }: { label: string; links: { to: string; label: string; icon?: ReactNode }[] }) {
  return (
    <div className="border-b border-line">
      <nav aria-label={label} className={listClass}>
        {links.map((link) => (
          <NavLink key={link.to} to={link.to} className={({ isActive }) => `${itemBase} ${isActive ? itemActive : itemIdle}`}>
            {link.icon}
            {link.label}
          </NavLink>
        ))}
      </nav>
    </div>
  )
}
