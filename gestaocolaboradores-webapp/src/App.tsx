import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { AppLayout } from './components/AppLayout'
import { EventPage } from './features/events/pages/EventPage'
import { EventsPage } from './features/events/pages/EventsPage'
import { RolesPage } from './features/roles/pages/RolesPage'
import { NotFoundPage } from './pages/NotFoundPage'

/** Composição da aplicação e das rotas. */
export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route element={<AppLayout />}>
          <Route index element={<Navigate to="/events" replace />} />
          <Route path="events" element={<EventsPage />} />
          <Route path="events/:eventId" element={<EventPage />} />
          <Route path="roles" element={<RolesPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    </BrowserRouter>
  )
}
