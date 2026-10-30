import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router'
import './index.css'
import App from './App.tsx'
import { Toaster } from './components/ui/sonner'
import { TooltipProvider } from './components/ui/tooltip'
import { ConfirmProvider } from './context/ConfirmProvider'
import { CurrentRepositoryProvider } from './context/CurrentRepositoryProvider'

// React, pega a div root do HTML e renderiza minha aplicação dentro dela.
// O BrowserRouter envolve tudo: é ele que lê a URL do navegador e avisa quem precisa saber.
createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <CurrentRepositoryProvider>
        {/* o provider controla o atraso e a troca entre dicas vizinhas */}
        <TooltipProvider>
          {/* modal de confirmacao unica: as telas pedem pelo useConfirm() */}
          <ConfirmProvider>
            <App />
          </ConfirmProvider>
        </TooltipProvider>
        {/* avisos rapidos ("salvo", "erro"): canto inferior direito, verde no sucesso */}
        <Toaster position="bottom-right" richColors duration={3000} />
      </CurrentRepositoryProvider>
    </BrowserRouter>
  </StrictMode>,
)
