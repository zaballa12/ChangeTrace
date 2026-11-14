import { Navigate, Route, Routes } from 'react-router'
import { AppLayout } from './components/layout/AppLayout'
import { CommitDetailPage } from './pages/CommitDetailPage'
import { CommitsPage } from './pages/CommitsPage'
import { DashboardPage } from './pages/DashboardPage'
import { ReleaseContentPage } from './pages/ReleaseContentPage'
import { ReleaseDetailPage } from './pages/ReleaseDetailPage'
import { EditReleasePage, NewReleasePage } from './pages/ReleaseFormPage'
import { ReleasesPage } from './pages/ReleasesPage'
import { RepositoriesPage } from './pages/RepositoriesPage'
import { EditRepositoryPage, NewRepositoryPage } from './pages/RepositoryFormPage'
import { RepositoryContextPage } from './pages/RepositoryContextPage'
import { TimelinePage } from './pages/TimelinePage'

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
        <Route path="/releases/nova" element={<NewReleasePage />} />
        <Route path="/releases/:id" element={<ReleaseDetailPage />} />
        <Route path="/releases/:id/editar" element={<EditReleasePage />} />
        <Route path="/releases/:id/conteudo" element={<ReleaseContentPage />} />
        <Route path="/configuracoes/repositorios" element={<RepositoriesPage />} />
        <Route path="/configuracoes/repositorios/novo" element={<NewRepositoryPage />} />
        <Route path="/configuracoes/repositorios/:id" element={<EditRepositoryPage />} />
        <Route path="/configuracoes/contexto-ia" element={<RepositoryContextPage />} />
        <Route path="*" element={<h2>Página não encontrada</h2>} />
      </Route>
    </Routes>
  )
}

export default App
