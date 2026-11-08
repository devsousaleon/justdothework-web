import { useEffect, useRef } from 'react'
import type { ReactNode } from 'react'
import { createPortal } from 'react-dom'

export function DialogoUsuario({ titulo, confirmar, children, ocupado, aoConfirmar, aoFechar }: {
  titulo: string; confirmar: string; children: ReactNode; ocupado: boolean; aoConfirmar: () => void; aoFechar: () => void
}) {
  const dialogo = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const elemento = dialogo.current
    const foco = document.activeElement instanceof HTMLElement ? document.activeElement : null
    elemento?.showModal()
    return () => { elemento?.close(); foco?.focus({ preventScroll: true }) }
  }, [])

  return createPortal(<dialog ref={dialogo} className="usuario-dialogo" aria-labelledby="usuario-dialogo-titulo" onKeyDown={(evento) => evento.stopPropagation()} onCancel={(evento) => { evento.preventDefault(); if (!ocupado) aoFechar() }}>
    <h2 id="usuario-dialogo-titulo">{titulo}</h2>
    <div className="usuario-dialogo-conteudo">{children}</div>
    <div className="usuario-dialogo-acoes"><button type="button" className="usuario-botao-secundario" disabled={ocupado} onClick={aoFechar}>Voltar</button><button type="button" className="usuario-botao-perigo" disabled={ocupado} onClick={aoConfirmar}>{ocupado ? 'Aguarde…' : confirmar}</button></div>
  </dialog>, document.body)
}
