import { BrowserRouter, Navigate, Outlet, Route, Routes, useParams } from 'react-router-dom'
import { AppLayout } from './components/AppLayout'
import { AuthProvider } from './features/auth/components/AuthProvider'
import { RequireAuth } from './features/auth/components/RequireAuth'
import { ChangePasswordPage } from './features/auth/pages/ChangePasswordPage'
import { LoginPage } from './features/auth/pages/LoginPage'
import { SelectTenantPage } from './features/auth/pages/SelectTenantPage'
import { CollaboratorsPage } from './features/collaborators/pages/CollaboratorsPage'
import { InvalidSignUpLink, SignUpPage } from './features/collaborators/pages/SignUpPage'
import { EventRegistrationPage } from './features/event-registration/pages/EventRegistrationPage'
import { EventPage } from './features/events/pages/EventPage'
import { EventsPage } from './features/events/pages/EventsPage'
import { PlatformTenantsPage } from './features/platform/pages/PlatformTenantsPage'
import { PlatformUsersPage } from './features/platform/pages/PlatformUsersPage'
import { RolesPage } from './features/roles/pages/RolesPage'
import { TenantMembersPage } from './features/tenant-members/pages/TenantMembersPage'
import { NotFoundPage } from './pages/NotFoundPage'

/** Links de inscrição divulgados antes do endereço opaco (25/11/2026). */
function LegacyRegistrationLink() {
  const { code = '' } = useParams()
  return <Navigate to={`/i/${encodeURIComponent(code)}`} replace />
}

/**
 * Composição da aplicação e das rotas: login, Trabalhe Conosco (`/c/:code`, link gerado pela coordenação) e inscrição em evento (`/i/:code`) públicos; demais
 * rotas exigem sessão e senha já trocada. A área de negócio exige empresa ativa (sem ela, `/select-tenant`); usuários da
 * empresa só para Responsável/Administrador e `/platform` só para o administrador da plataforma (a API confere de novo). Os endereços antigos do Trabalhe
 * Conosco (pelo nome da empresa) só mostram que o link não vale mais. As páginas públicas de cadastro ficam fora do `AuthProvider`: não
 * tentam renovar sessão, o que gastaria o limite de autenticação do IP quando um grupo abre o link na mesma rede.
 */
export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="c/:code" element={<SignUpPage />} />
        <Route path="i/:code" element={<EventRegistrationPage />} />
        <Route path="t/:slug/inscricao/:code" element={<LegacyRegistrationLink />} />
        <Route path="t/:slug/trabalhe-conosco" element={<InvalidSignUpLink />} />
        <Route path="trabalhe-conosco" element={<InvalidSignUpLink />} />
        <Route element={<AuthProvider><Outlet /></AuthProvider>}>
          <Route path="login" element={<LoginPage />} />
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
        </Route>
      </Routes>
    </BrowserRouter>
  )
}
