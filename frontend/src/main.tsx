import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import './temas.css'
import { aplicarTema, temaSalvo } from './lib/tema'
import App from './App.tsx'

aplicarTema(temaSalvo())

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
