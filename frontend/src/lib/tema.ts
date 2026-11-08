export type Tema = 'escuro' | 'claro'
export const chaveTema = 'justdothework.tema'

export function temaSalvo(): Tema {
  try { return window.localStorage.getItem(chaveTema) === 'claro' ? 'claro' : 'escuro' }
  catch { return 'escuro' }
}

export function aplicarTema(tema: Tema) {
  document.documentElement.dataset.tema = tema
  try { window.localStorage.setItem(chaveTema, tema) } catch { /* A preferência continua válida nesta sessão quando o armazenamento não está disponível. */ }
}
