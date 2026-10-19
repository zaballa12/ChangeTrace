import { Outlet } from 'react-router'
import { Header } from './Header'
import { Sidebar } from './Sidebar'
import './AppLayout.css'

/**
 * Estrutura fixa da aplicacao: cabecalho em cima, menu a esquerda
 * e o conteudo da tela atual no centro.
 *
 * O Outlet e onde o roteador encaixa a pagina da rota atual.
 * Trocar de tela troca so o Outlet; header e menu nao sao remontados.
 */
export function AppLayout() {
  return (
    <div className="layout">
      <Header />

      <div className="layout-body">
        <Sidebar />
        <main className="layout-content">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
