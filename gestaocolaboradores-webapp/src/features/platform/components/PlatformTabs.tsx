import { NavLink } from 'react-router-dom'

const tabs = [
  { to: '/platform/tenants', label: 'Empresas' },
  { to: '/platform/users', label: 'Usuários' },
]

/** Navegação entre as telas da plataforma (abas com indicador que não depende só da cor: barra e peso). */
export function PlatformTabs() {
  return (
    <nav aria-label="Administração da plataforma" className="flex gap-1 border-b border-line">
      {tabs.map((tab) => (
        <NavLink
          key={tab.to}
          to={tab.to}
          className={({ isActive }) =>
            [
              '-mb-px inline-flex min-h-11 items-center border-b-2 px-3 text-sm transition-colors',
              'focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-focus',
              isActive ? 'border-brand font-semibold text-brand-strong' : 'border-transparent font-medium text-muted-foreground hover:text-ink',
            ].join(' ')
          }
        >
          {tab.label}
        </NavLink>
      ))}
    </nav>
  )
}
