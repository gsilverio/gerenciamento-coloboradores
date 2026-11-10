import { BriefcaseBusiness, CalendarDays, Users } from 'lucide-react'
import type { ReactNode } from 'react'
import { NavLink, Outlet } from 'react-router-dom'

/** Estrutura global: cabeçalho com navegação e área de conteúdo. */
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
        </div>
      </header>

      <main className="mx-auto w-full min-w-0 max-w-[1600px] flex-1 p-4 md:p-6">
        <Outlet />
      </main>
    </div>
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
