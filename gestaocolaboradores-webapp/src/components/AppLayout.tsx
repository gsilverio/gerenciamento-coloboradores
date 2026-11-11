import { BriefcaseBusiness, CalendarDays, KeyRound, LogOut, UserRound, Users } from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { Link, NavLink, Outlet } from 'react-router-dom'
import { useAuth } from '../features/auth/hooks/useAuth'
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger } from './ui/dropdown-menu'

/** Estrutura global: cabeçalho com navegação, menu da conta e área de conteúdo. */
export function AppLayout() {
  return (
    <div className="flex min-h-dvh flex-col">
      <header className="border-b border-line bg-surface">
        <div className="mx-auto flex min-h-14 w-full max-w-[1600px] flex-wrap items-center gap-x-6 gap-y-1 px-4 py-1">
          <span className="flex items-center gap-2 font-semibold">
            <Users aria-hidden="true" className="size-5 text-brand" />
            Gestão de Colaboradores
          </span>
          <nav aria-label="Navegação principal" className="flex gap-1">
            <NavItem to="/events" icon={<CalendarDays aria-hidden="true" className="size-4" />} label="Eventos" />
            <NavItem to="/roles" icon={<BriefcaseBusiness aria-hidden="true" className="size-4" />} label="Funções" />
          </nav>
          <AccountMenu />
        </div>
      </header>

      <main className="mx-auto w-full min-w-0 max-w-[1600px] flex-1 p-4 md:p-6">
        <Outlet />
      </main>
    </div>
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
        className="ml-auto inline-flex min-h-10 max-w-60 items-center gap-2 rounded-md px-3 text-sm text-muted-foreground hover:bg-canvas focus-visible:outline-2 focus-visible:outline-focus"
        aria-label={`Conta de ${user.displayName}`}
      >
        <UserRound aria-hidden="true" className="size-4 shrink-0" />
        <span className="truncate">{user.displayName}</span>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="min-w-56">
        <DropdownMenuLabel className="font-normal">
          <span className="block truncate font-medium text-ink">{user.displayName}</span>
          <span className="block truncate text-xs text-muted-foreground">{user.email}</span>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        <DropdownMenuItem asChild className="min-h-10">
          <Link to="/change-password">
            <KeyRound aria-hidden="true" className="size-4" />
            Trocar senha
          </Link>
        </DropdownMenuItem>
        <DropdownMenuItem className="min-h-10" disabled={leaving} onSelect={leave}>
          <LogOut aria-hidden="true" className="size-4" />
          {leaving ? 'Saindo…' : 'Sair'}
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}

function NavItem({ to, icon, label }: { to: string; icon: ReactNode; label: string }) {
  return (
    <NavLink
      to={to}
      className={({ isActive }) =>
        `inline-flex min-h-10 items-center gap-2 rounded-md px-3 text-sm ${isActive ? 'bg-soft font-medium text-brand-strong' : 'text-muted-foreground hover:bg-canvas'}`
      }
    >
      {icon}
      {label}
    </NavLink>
  )
}
