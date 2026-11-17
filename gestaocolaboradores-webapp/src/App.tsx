import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { AppLayout } from './components/AppLayout'
import { AuthProvider } from './features/auth/components/AuthProvider'
import { RequireAuth } from './features/auth/components/RequireAuth'
import { ChangePasswordPage } from './features/auth/pages/ChangePasswordPage'
import { LoginPage } from './features/auth/pages/LoginPage'
import { SelectTenantPage } from './features/auth/pages/SelectTenantPage'
import { CollaboratorsPage } from './features/collaborators/pages/CollaboratorsPage'
import { SignUpPage } from './features/collaborators/pages/SignUpPage'
import { EventPage } from './features/events/pages/EventPage'
import { EventsPage } from './features/events/pages/EventsPage'
import { PlatformTenantsPage } from './features/platform/pages/PlatformTenantsPage'
import { PlatformUsersPage } from './features/platform/pages/PlatformUsersPage'
import { RolesPage } from './features/roles/pages/RolesPage'
import { TenantMembersPage } from './features/tenant-members/pages/TenantMembersPage'
import { NotFoundPage } from './pages/NotFoundPage'

/** Empresa dos links do Trabalhe Conosco divulgados antes do multi-tenant. */
const LEGACY_SIGN_UP_SLUG = 'coordenacao-yuri'

/**
 * Composição da aplicação e das rotas: login e Trabalhe Conosco (por empresa, `/t/:slug/trabalhe-conosco`) públicos; demais
 * rotas exigem sessão e senha já trocada. A área de negócio exige empresa ativa (sem ela, `/select-tenant`); usuários da
 * empresa só para Responsável/Administrador e `/platform` só para o administrador da plataforma (a API confere de novo). `/trabalhe-conosco` sem empresa é o link anterior ao multi-tenant, mantido por
 * redirecionamento para a Coordenação Yuri enquanto houver links antigos divulgados.
 */
export default function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route path="login" element={<LoginPage />} />
          <Route path="t/:slug/trabalhe-conosco" element={<SignUpPage />} />
          <Route path="trabalhe-conosco" element={<Navigate to={`/t/${LEGACY_SIGN_UP_SLUG}/trabalhe-conosco`} replace />} />
          <Route element={<RequireAuth allowPendingPasswordChange requireTenant={false} />}>
            <Route path="change-password" element={<ChangePasswordPage />} />
          </Route>
          <Route element={<RequireAuth requireTenant={false} />}>
            <Route path="select-tenant" element={<SelectTenantPage />} />
          </Route>
          <Route element={<RequireAuth requireTenant={false} requirePlatformAdmin />}>
            <Route element={<AppLayout />}>
              <Route path="platform" element={<Navigate to="/platform/tenants" replace />} />
              <Route path="platform/tenants" element={<PlatformTenantsPage />} />
              <Route path="platform/users" element={<PlatformUsersPage />} />
            </Route>
          </Route>
          <Route element={<RequireAuth />}>
            <Route element={<AppLayout />}>
              <Route index element={<Navigate to="/events" replace />} />
              <Route path="events" element={<EventsPage />} />
              <Route path="events/:eventId" element={<EventPage />} />
              <Route path="collaborators" element={<CollaboratorsPage />} />
              <Route path="roles" element={<RolesPage />} />
              <Route element={<RequireAuth roles={['Owner', 'Admin']} />}>
                <Route path="users" element={<TenantMembersPage />} />
              </Route>
              <Route path="*" element={<NotFoundPage />} />
            </Route>
          </Route>
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  )
}
