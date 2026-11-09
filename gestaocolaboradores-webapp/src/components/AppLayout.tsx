import { Users } from 'lucide-react'
import { NavLink, Outlet } from 'react-router-dom'

/** Estrutura global: cabeçalho, navegação lateral (desktop) e área de conteúdo. */
export function AppLayout() {
  return (
    <div className="flex min-h-dvh flex-col">
      <header className="border-b border-line bg-surface">
        <div className="flex h-14 items-center gap-3 px-4">
          <Users aria-hidden="true" className="size-5 text-brand" />
          <span className="font-semibold">Gestão de Colaboradores</span>
        </div>
      </header>

      <div className="flex flex-1">
        <nav aria-label="Navegação principal" className="hidden w-60 shrink-0 border-r border-line bg-surface p-3 md:block">
          <ul className="space-y-1 text-sm">
            <li>
              <NavLink
                to="/"
                end
                className={({ isActive }) =>
                  `flex min-h-11 items-center rounded-md px-3 ${isActive ? 'bg-soft font-medium text-brand-strong' : 'text-muted hover:bg-canvas'}`
                }
              >
                Início
              </NavLink>
            </li>
          </ul>
        </nav>

        <main className="min-w-0 flex-1 p-4 md:p-6">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
