import { useEffect, useMemo, useRef, useState } from 'react'
import { createPortal } from 'react-dom'
import type { ImpressaoExecucoes } from '../../lib/contratos'
import { documentoImpressao } from './impressao'
import './PreviaImpressao.css'

export function PreviaImpressao({ dados, aoFechar }: { dados: ImpressaoExecucoes; aoFechar: () => void }) {
  const dialogo = useRef<HTMLDialogElement>(null)
  const frame = useRef<HTMLIFrameElement>(null)
  const [pronto, definirPronto] = useState(false)
  const [erro, definirErro] = useState('')
  const documento = useMemo(() => documentoImpressao(dados), [dados])
  useEffect(() => {
    const atual = dialogo.current
    const foco = document.activeElement instanceof HTMLElement ? document.activeElement : null
    const overflow = document.body.style.overflow; document.body.style.overflow = 'hidden'; atual?.showModal()
    return () => { atual?.close(); document.body.style.overflow = overflow; foco?.focus({ preventScroll: true }) }
  }, [])
  async function carregou() {
    const doc = frame.current?.contentDocument
    if (!doc) return
    await doc.fonts.ready
    await Promise.all(Array.from(doc.images, (img) => img.decode().catch(() => undefined)))
    definirPronto(true)
  }
  function imprimir() {
    try { frame.current?.contentWindow?.focus(); frame.current?.contentWindow?.print() }
    catch { definirErro('Não foi possível abrir a impressão. Confira as permissões de impressão do navegador.') }
  }
  return createPortal(<dialog ref={dialogo} className="previa-impressao" aria-labelledby="titulo-previa-impressao" onKeyDown={(evento) => evento.stopPropagation()} onCancel={(evento) => { evento.preventDefault(); aoFechar() }}>
    <header><div><span className="sobre-titulo">PRÉVIA DO DOCUMENTO</span><h2 id="titulo-previa-impressao">{dados.nomeModelo}</h2><p>{dados.registros.length} {dados.registros.length === 1 ? 'execução selecionada' : 'execuções selecionadas'} · Confira o documento antes de imprimir.</p></div><div><button type="button" className="usuario-botao-secundario" onClick={aoFechar}>Fechar</button><button type="button" className="usuario-botao-primario" disabled={!pronto} onClick={imprimir}>{pronto ? 'Imprimir / Salvar PDF' : 'Preparando páginas…'}</button></div></header>
    {erro && <p className="estado-consulta" role="alert">{erro}</p>}
    <iframe ref={frame} title="Documento de execução para impressão, somente leitura" sandbox="allow-same-origin allow-modals" referrerPolicy="no-referrer" srcDoc={documento} onLoad={() => { void carregou() }} />
    <footer>Ajuste a escala para 100% e desative cabeçalhos e rodapés do navegador para usar os do modelo.</footer>
  </dialog>, document.body)
}
