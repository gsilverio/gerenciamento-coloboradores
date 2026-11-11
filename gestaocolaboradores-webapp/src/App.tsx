import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { AppLayout } from './components/AppLayout'
import { AuthProvider } from './features/auth/components/AuthProvider'
import { RequireAuth } from './features/auth/components/RequireAuth'
import { ChangePasswordPage } from './features/auth/pages/ChangePasswordPage'
import { LoginPage } from './features/auth/pages/LoginPage'
import { EventPage } from './features/events/pages/EventPage'
import { EventsPage } from './features/events/pages/EventsPage'
import { RolesPage } from './features/roles/pages/RolesPage'
import { NotFoundPage } from './pages/NotFoundPage'

/** Composição da aplicação e das rotas: login público; demais rotas exigem sessão e senha já trocada. */
export default function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route path="login" element={<LoginPage />} />
          <Route element={<RequireAuth allowPendingPasswordChange />}>
            <Route path="change-password" element={<ChangePasswordPage />} />
          </Route>
          <Route element={<RequireAuth />}>
            <Route element={<AppLayout />}>
              <Route index element={<Navigate to="/events" replace />} />
              <Route path="events" element={<EventsPage />} />
              <Route path="events/:eventId" element={<EventPage />} />
              <Route path="roles" element={<RolesPage />} />
              <Route path="*" element={<NotFoundPage />} />
            </Route>
          </Route>
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  )
}
