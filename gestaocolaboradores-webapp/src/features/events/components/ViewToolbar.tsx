import { DoorOpen, LayoutList, Rows3 } from 'lucide-react'
import type { ReactNode } from 'react'
import { Tab, TabList } from '../../../components/Tabs'

export type StaffView = 'list' | 'board' | 'rooms'

const tabs: { view: StaffView; label: string; icon: ReactNode }[] = [
  { view: 'list', label: 'Lista', icon: <Rows3 aria-hidden="true" /> },
  { view: 'rooms', label: 'Salas', icon: <DoorOpen aria-hidden="true" /> },
  { view: 'board', label: 'Por função', icon: <LayoutList aria-hidden="true" /> },
]

/**
 * Barra das visualizações do evento: abas à esquerda e, à direita, só as ações da aba aberta
 * (cada aba informa as suas, para nada de uma vazar para a outra).
 */
export function ViewToolbar({ view, onChange, actions }: { view: StaffView; onChange: (view: StaffView) => void; actions?: ReactNode }) {
  return (
    <div className="flex flex-wrap items-end justify-between gap-x-3 gap-y-2 border-b border-line">
      <TabList label="Visualização dos colaboradores" data-tour="staff-views">
        {tabs.map((tab) => (
          <Tab key={tab.view} active={tab.view === view} onClick={() => onChange(tab.view)} icon={tab.icon}>
            {tab.label}
          </Tab>
        ))}
      </TabList>
      {actions && (
        <div className="flex flex-wrap items-center gap-2 pb-2">
          {actions}
        </div>
      )}
    </div>
  )
}
