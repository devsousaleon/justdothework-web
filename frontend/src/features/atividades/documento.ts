import DOMPurify from 'dompurify'
import type { Atividade } from '../../lib/contratos'

export function limparHtml(html: string) {
  const seguro = DOMPurify.sanitize(html, {
    ALLOWED_TAGS: ['p', 'div', 'span', 'strong', 'em', 'b', 'i', 'u', 's', 'h1', 'h2', 'h3', 'ul', 'ol', 'li', 'blockquote', 'br', 'hr', 'table', 'thead', 'tbody', 'tr', 'th', 'td', 'a', 'img', 'pre', 'code', 'sup', 'sub'],
    ALLOWED_ATTR: ['style', 'href', 'src', 'alt', 'colspan', 'rowspan', 'width', 'height'],
    ALLOW_DATA_ATTR: false,
  })
  const documento = new DOMParser().parseFromString(seguro, 'text/html')
  const estilos = new Set(['font-family', 'font-size', 'color', 'background-color', 'text-align', 'font-weight', 'font-style', 'text-decoration', 'width'])
  documento.querySelectorAll<HTMLElement>('[style]').forEach((elemento) => {
    for (const propriedade of Array.from(elemento.style)) {
      if (!estilos.has(propriedade) || /url\s*\(|expression|@import/i.test(elemento.style.getPropertyValue(propriedade))) elemento.style.removeProperty(propriedade)
    }
  })
  documento.querySelectorAll('img').forEach((imagem) => {
    if (!/^data:image\/(png|jpeg);base64,[a-z0-9+/=\r\n]+$/i.test(imagem.getAttribute('src') ?? '')) imagem.remove()
  })
  return documento.body.innerHTML
}

export function temConteudo(html: string) {
  const documento = new DOMParser().parseFromString(html, 'text/html')
  return Boolean(documento.body.textContent?.replace(/[\s\u200b\ufeff]/g, '') || documento.querySelector('img'))
}

export async function carregarDescricao(atividade: Atividade | null, signal: AbortSignal) {
  if (!atividade?.descricao) return { html: '<p></p>', legado: false }
  if (!atividade.descricaoValida) throw new Error('Não foi possível abrir este documento. O arquivo original foi preservado e pode ser baixado.')
  if (atividade.descricaoHtml !== null) return { html: limparHtml(atividade.descricaoHtml), legado: false }
  const { default: mammoth } = await import('mammoth/mammoth.browser')
  signal.throwIfAborted()
  const bytes = Uint8Array.from(atob(atividade.descricao), (letra) => letra.charCodeAt(0))
  const resultado = await mammoth.convertToHtml({ arrayBuffer: bytes.buffer }, { styleMap: ['u => u'], includeEmbeddedStyleMap: false, externalFileAccess: false })
  signal.throwIfAborted()
  return { html: limparHtml(resultado.value), legado: true }
}

export function baixarDocumento(atividade: Atividade) {
  if (!atividade.descricao) return
  const bytes = Uint8Array.from(atob(atividade.descricao), (letra) => letra.charCodeAt(0))
  const url = URL.createObjectURL(new Blob([bytes], { type: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document' }))
  const link = document.createElement('a')
  link.href = url
  link.download = `atividade-${atividade.id}.docx`
  link.click()
  window.setTimeout(() => URL.revokeObjectURL(url), 1000)
}
