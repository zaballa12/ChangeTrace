import { Outlet } from 'react-router'
import { Header } from './Header'
import { Sidebar } from './Sidebar'

/**
 * Estrutura fixa da aplicacao: cabecalho em cima, menu a esquerda
 * e o conteudo da tela atual no centro.
 *
 * O Outlet e onde o roteador encaixa a pagina da rota atual.
 */
export function AppLayout() {
  return (
    <div className="flex h-screen flex-col bg-background text-foreground">
      <Header />

      <div className="flex min-h-0 flex-1">
        <Sidebar />
        <main className="flex-1 overflow-y-auto p-6">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
