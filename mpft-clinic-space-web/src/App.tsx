import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import AuditTrailPage from './pages/AuditTrailPage'
import LoginPage from './pages/LoginPage'
import NewRequestPage from './pages/NewRequestPage'
import RequestDetailsPage from './pages/RequestDetailsPage'
import RequestsPage from './pages/RequestsPage'
import Layout from './components/Layout'
import RequireAuth from './components/RequireAuth'
import AuthProvider from './context/AuthProvider'

function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          <Route element={<Layout />}>
            <Route path="/login" element={<LoginPage />} />

            <Route element={<RequireAuth />}>
              <Route path="/" element={<Navigate to="/requests" replace />} />
              <Route path="/requests" element={<RequestsPage />} />
              <Route path="/requests/:id" element={<RequestDetailsPage />} />
            </Route>

            <Route element={<RequireAuth role="Requester" />}>
              <Route path="/requests/new" element={<NewRequestPage />} />
            </Route>

            <Route element={<RequireAuth role="Admin" />}>
              <Route path="/audit" element={<AuditTrailPage />} />
            </Route>
          </Route>
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  )
}

export default App
