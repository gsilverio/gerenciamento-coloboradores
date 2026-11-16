import { BriefcaseBusiness, CalendarDays, ChevronDown, Contact, KeyRound, LogOut, Users, type LucideIcon } from 'lucide-react'
import { useState } from 'react'
import { Link, NavLink, Outlet } from 'react-router-dom'
import { useAuth } from '../features/auth/hooks/useAuth'
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger } from './ui/dropdown-menu'

/** Estrutura global: cabeçalho fixo com marca, navegação e menu da conta; conteúdo abaixo. */
export function AppLayout() {
  return (
    <div className="flex min-h-dvh flex-col">
      <header className="sticky top-0 z-30 border-b border-line bg-surface/95 shadow-xs backdrop-blur supports-[backdrop-filter]:bg-surface/85">
        {/* Três áreas: marca à esquerda, navegação centralizada e conta à direita (colunas laterais de mesma largura). */}
        <div className="mx-auto grid h-14 w-full max-w-[1600px] grid-cols-[1fr_auto_1fr] items-center gap-3 px-4 md:px-6">
          <Link
            to="/"
            className="flex min-h-11 min-w-11 items-center gap-2.5 justify-self-start rounded-md font-semibold text-ink focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus"
          >
            <span className="inline-flex size-8 items-center justify-center rounded-lg bg-brand text-white shadow-sm">
              <Users aria-hidden="true" className="size-4" />
            </span>
            <span className="hidden lg:inline">Gestão de Colaboradores</span>
          </Link>

          <nav aria-label="Navegação principal" className="flex h-full items-stretch gap-2 sm:gap-6">
            <NavItem to="/events" icon={CalendarDays} label="Eventos" />
            <NavItem to="/collaborators" icon={Contact} label="Base" />
            <NavItem to="/roles" icon={BriefcaseBusiness} label="Funções" />
          </nav>

          <div className="flex justify-end">
            <AccountMenu />
          </div>
        </div>
      </header>

      <main className="mx-auto w-full min-w-0 max-w-[1600px] flex-1 p-4 md:p-6">
        <Outlet />
      </main>
    </div>
  )
}

/** Link de navegação com indicador inferior na página atual (não depende só da cor: há barra e peso). */
function NavItem({ to, icon: Icon, label }: { to: string; icon: LucideIcon; label: string }) {
  return (
    <NavLink
      to={to}
      className={({ isActive }) =>
        [
          'relative inline-flex min-w-24 items-center justify-center gap-2 px-2 text-sm transition-colors',
          'focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-focus',
          isActive ? 'font-semibold text-brand-strong' : 'font-medium text-muted-foreground hover:text-ink',
        ].join(' ')
      }
    >
      {({ isActive }) => (
        <>
          <Icon aria-hidden="true" className="size-4" />
          {label}
          <span
            aria-hidden="true"
            className={`absolute inset-x-0 -bottom-px h-0.5 rounded-full transition-colors ${isActive ? 'bg-brand' : 'bg-transparent'}`}
          />
        </>
      )}
    </NavLink>
  )
}

/** Iniciais para o avatar (primeiro e último nome). */
function initials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean)
  const first = parts[0]?.[0] ?? '?'
  const last = parts.length > 1 ? (parts[parts.length - 1]?.[0] ?? '') : ''
  return `${first}${last}`.toUpperCase()
}

function Avatar({ name, size = 'sm' }: { name: string; size?: 'sm' | 'lg' }) {
  return (
    <span
      aria-hidden="true"
      className={`inline-flex shrink-0 items-center justify-center rounded-full bg-brand font-semibold text-white ring-2 ring-white ${size === 'lg' ? 'size-10 text-sm' : 'size-8 text-xs'}`}
    >
      {initials(name)}
    </span>
  )
}

function AccountMenu() {
  const { state, signOut } = useAuth()
  const [leaving, setLeaving] = useState(false)
  if (state.status !== 'authenticated') return null
  const { user } = state

  const leave = () => {
    setLeaving(true)
    void signOut()
  }

  return (
    <DropdownMenu>
      <DropdownMenuTrigger
        className="group inline-flex h-11 min-w-11 max-w-64 shrink-0 items-center justify-center gap-2 rounded-full py-1 pl-1.5 pr-1.5 text-sm hover:bg-canvas focus-visible:outline-2 focus-visible:outline-focus data-[state=open]:bg-canvas md:pr-3"
        aria-label={`Conta de ${user.displayName}`}
      >
        <Avatar name={user.displayName} />
        <span className="hidden min-w-0 truncate font-medium text-ink md:inline">{user.displayName}</span>
        <ChevronDown
          aria-hidden="true"
          className="hidden size-4 shrink-0 text-muted-foreground transition-transform group-data-[state=open]:rotate-180 motion-reduce:transition-none md:block"
        />
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" sideOffset={8} className="w-72 rounded-lg border-line p-1.5 shadow-lg">
        <DropdownMenuLabel className="flex items-center gap-3 px-2 py-2.5 font-normal">
          <Avatar name={user.displayName} size="lg" />
          <span className="min-w-0">
            <span className="block truncate text-sm font-semibold text-ink">{user.displayName}</span>
            <span className="block truncate text-xs text-muted-foreground">{user.email}</span>
          </span>
        </DropdownMenuLabel>
        <DropdownMenuSeparator className="my-1 h-px bg-line" />
        <DropdownMenuItem asChild className="min-h-10 cursor-pointer gap-3 px-2.5">
          <Link to="/change-password">
            <KeyRound aria-hidden="true" className="text-muted-foreground" />
            Trocar senha
          </Link>
        </DropdownMenuItem>
        <DropdownMenuItem
          className="min-h-10 cursor-pointer gap-3 px-2.5 text-danger focus:bg-danger-soft focus:text-danger"
          disabled={leaving}
          onSelect={leave}
        >
          <LogOut aria-hidden="true" />
          {leaving ? 'Saindo…' : 'Sair'}
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
