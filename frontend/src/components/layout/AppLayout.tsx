import type { ReactNode } from 'react'
import { Header } from './Header'
import { Sidebar } from './Sidebar'
import './AppLayout.css'

type AppLayoutProps = {
  children: ReactNode
}

/**
 * Estrutura fixa da aplicacao: cabecalho em cima, menu a esquerda
 * e o conteudo da tela atual no centro.
 */
export function AppLayout({ children }: AppLayoutProps) {
  return (
    <div className="layout">
      <Header />

      <div className="layout-body">
        <Sidebar />
        <main className="layout-content">{children}</main>
      </div>
    </div>
  )
}
