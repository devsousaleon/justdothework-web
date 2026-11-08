import { useEffect, useRef } from 'react'
import type { ReactNode } from 'react'
import { createPortal } from 'react-dom'

export function DialogoAtividade({ titulo, children, confirmar, aoConfirmar, aoFechar, ocupado = false, desabilitado = false, perigo = false }: {
  titulo: string; children: ReactNode; confirmar: string; aoConfirmar: () => void; aoFechar: () => void
  ocupado?: boolean; desabilitado?: boolean; perigo?: boolean
}) {
  const dialogo = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const elemento = dialogo.current
    const foco = document.activeElement instanceof HTMLElement ? document.activeElement : null
    elemento?.showModal()
    return () => { elemento?.close(); foco?.focus({ preventScroll: true }) }
  }, [])
  return createPortal(<dialog ref={dialogo} className="atividade-dialogo" aria-labelledby="atividade-dialogo-titulo" onKeyDown={(evento) => evento.stopPropagation()} onCancel={(evento) => { evento.preventDefault(); if (!ocupado) aoFechar() }}>
    <h2 id="atividade-dialogo-titulo">{titulo}</h2>
    <div className="atividade-dialogo-conteudo">{children}</div>
    <div className="atividade-dialogo-acoes"><button type="button" className="atividade-botao-secundario" disabled={ocupado} onClick={aoFechar}>Voltar</button><button type="button" className={perigo ? 'atividade-botao-perigo' : 'atividade-botao-primario'} disabled={ocupado || desabilitado} onClick={aoConfirmar}>{ocupado ? 'Aguarde…' : confirmar}</button></div>
  </dialog>, document.body)
}
