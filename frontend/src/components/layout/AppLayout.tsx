import { Outlet } from 'react-router'
import { Header } from './Header'
import { Sidebar } from './Sidebar'

export function AppLayout() {
  return (
    // na impressao (PDF) sai so o conteudo da pagina, sem menu, e a altura cresce pra caber tudo
    <div className="flex h-screen flex-col bg-background text-foreground print:block print:h-auto">
      <div className="contents print:hidden">
        <Header />
      </div>

      <div className="flex min-h-0 flex-1 print:block">
        <div className="contents print:hidden">
          <Sidebar />
        </div>
        <main className="flex-1 overflow-y-auto p-6 print:overflow-visible print:p-0">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
