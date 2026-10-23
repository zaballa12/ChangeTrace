import { Navigate, Route, Routes } from 'react-router'
import { AppLayout } from './components/layout/AppLayout'
import { CommitDetailPage } from './pages/CommitDetailPage'
import { CommitsPage } from './pages/CommitsPage'
import { DashboardPage } from './pages/DashboardPage'
import { ReleasesPage } from './pages/ReleasesPage'
import { RepositoriesPage } from './pages/RepositoriesPage'
import { TimelinePage } from './pages/TimelinePage'

/**
 * Mapa de URL para tela.
 * A rota de fora nao tem path: ela so aplica o AppLayout em todas as filhas,
 * que aparecem dentro do Outlet dele.
 */
function App() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route path="/" element={<Navigate to="/dashboard" replace />} />
        <Route path="/dashboard" element={<DashboardPage />} />
        <Route path="/commits" element={<CommitsPage />} />
        <Route path="/commits/:id" element={<CommitDetailPage />} />
        <Route path="/timeline" element={<TimelinePage />} />
        <Route path="/releases" element={<ReleasesPage />} />
        <Route path="/configuracoes/repositorios" element={<RepositoriesPage />} />
        <Route path="*" element={<h2>Pagina nao encontrada</h2>} />
      </Route>
    </Routes>
  )
}

export default App
