import { Building2, Users } from 'lucide-react'
import { TabLinks } from '../../../components/Tabs'

const links = [
  { to: '/platform/tenants', label: 'Empresas', icon: <Building2 aria-hidden="true" /> },
  { to: '/platform/users', label: 'Usuários', icon: <Users aria-hidden="true" /> },
]

/** Navegação entre as telas da plataforma, com o visual padrão de abas. */
export function PlatformTabs() {
  return <TabLinks label="Administração da plataforma" links={links} />
}
