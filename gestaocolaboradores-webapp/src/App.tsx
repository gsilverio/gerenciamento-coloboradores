import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { AppLayout } from './components/AppLayout'
import { AuthProvider } from './features/auth/components/AuthProvider'
import { RequireAuth } from './features/auth/components/RequireAuth'
import { ChangePasswordPage } from './features/auth/pages/ChangePasswordPage'
import { LoginPage } from './features/auth/pages/LoginPage'
import { CollaboratorsPage } from './features/collaborators/pages/CollaboratorsPage'
import { SignUpPage } from './features/collaborators/pages/SignUpPage'
import { EventPage } from './features/events/pages/EventPage'
import { EventsPage } from './features/events/pages/EventsPage'
import { RolesPage } from './features/roles/pages/RolesPage'
import { NotFoundPage } from './pages/NotFoundPage'

/** Composição da aplicação e das rotas: login e Trabalhe Conosco públicos; demais rotas exigem sessão e senha já trocada. */
export default function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route path="login" element={<LoginPage />} />
          <Route path="trabalhe-conosco" element={<SignUpPage />} />
          <Route element={<RequireAuth allowPendingPasswordChange />}>
            <Route path="change-password" element={<ChangePasswordPage />} />
          </Route>
          <Route element={<RequireAuth />}>
            <Route element={<AppLayout />}>
              <Route index element={<Navigate to="/events" replace />} />
              <Route path="events" element={<EventsPage />} />
              <Route path="events/:eventId" element={<EventPage />} />
              <Route path="collaborators" element={<CollaboratorsPage />} />
              <Route path="roles" element={<RolesPage />} />
              <Route path="*" element={<NotFoundPage />} />
            </Route>
          </Route>
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  )
}
