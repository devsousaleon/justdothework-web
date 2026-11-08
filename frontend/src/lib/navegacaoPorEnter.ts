const seletorControles = 'input, select, textarea, button, a[href], [tabindex], [contenteditable="true"]'
const tiposComAcaoPropria = new Set(['button', 'submit', 'reset', 'image', 'file', 'range', 'color', 'hidden'])

export function configurarNavegacaoPorEnter(documento: Document) {
  function avancar(evento: KeyboardEvent) {
    if (evento.key !== 'Enter' || evento.defaultPrevented || evento.isComposing || evento.repeat ||
        evento.altKey || evento.ctrlKey || evento.metaKey || evento.shiftKey) return

    const origem = evento.target
    if (!(origem instanceof HTMLInputElement || origem instanceof HTMLSelectElement)) return
    if (origem instanceof HTMLInputElement && (tiposComAcaoPropria.has(origem.type) || origem.matches('[role="combobox"], [aria-autocomplete]'))) return

    // O escopo mais próximo mantém o foco no formulário ou diálogo em uso.
    const escopo = origem.closest('form, dialog, [role="dialog"]') ?? documento.body
    const controles = Array.from(escopo.querySelectorAll<HTMLElement>(seletorControles))
      .filter((controle) => {
        if (controle.tabIndex < 0 || controle.matches(':disabled') ||
            controle.closest('[hidden], [inert], [aria-hidden="true"], [aria-disabled="true"]')) return false
        if (controle !== origem && controle.matches('[readonly]')) return false
        const visibilidade = getComputedStyle(controle).visibility
        return controle.getClientRects().length > 0 && visibilidade !== 'hidden' && visibilidade !== 'collapse'
      })
      .sort((primeiro, segundo) => (primeiro.tabIndex || Number.MAX_SAFE_INTEGER) - (segundo.tabIndex || Number.MAX_SAFE_INTEGER))

    const indice = controles.indexOf(origem)
    if (indice < 0) return
    // Enter em campos navega; a ação só é executada com o botão em foco.
    evento.preventDefault()
    controles[indice + 1]?.focus()
  }

  // Captura também os campos dos diálogos renderizados fora da raiz React.
  documento.addEventListener('keydown', avancar, true)
  return () => documento.removeEventListener('keydown', avancar, true)
}
