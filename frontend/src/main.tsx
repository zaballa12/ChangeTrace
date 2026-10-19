import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router'
import './index.css'
import App from './App.tsx'

// React, pega a div root do HTML e renderiza minha aplicação dentro dela.
// O BrowserRouter envolve tudo: é ele que lê a URL do navegador e avisa quem precisa saber.
createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <App />
    </BrowserRouter>
  </StrictMode>,
)
