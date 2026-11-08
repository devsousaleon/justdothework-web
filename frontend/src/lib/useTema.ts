import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react'
import { flushSync } from 'react-dom'
import { aplicarTema, chaveTema, temaSalvo } from './tema'
import type { Tema } from './tema'

export function useTema() {
  const [tema, definirTema] = useState(temaSalvo)
  const destino = useRef(tema)
  const sequencia = useRef(0)
  const transicao = useRef<ViewTransition | null>(null)
  const temporizador = useRef<ReturnType<typeof window.setTimeout> | null>(null)
  useLayoutEffect(() => aplicarTema(tema), [tema])

  const mudarTema = useCallback((proximo: Tema) => {
    if (proximo === destino.current) return
    destino.current = proximo
    const versao = ++sequencia.current
    transicao.current?.skipTransition()
    transicao.current = null
    if (temporizador.current !== null) window.clearTimeout(temporizador.current)
    temporizador.current = null
    const raiz = document.documentElement
    delete raiz.dataset.transicaoTema

    const atualizar = () => {
      // Um clique mais recente prevalece, mesmo com uma captura anterior ainda pendente.
      if (versao === sequencia.current) flushSync(() => definirTema(proximo))
    }
    const finalizar = () => {
      if (versao !== sequencia.current) return
      delete raiz.dataset.transicaoTema
      transicao.current = null
      temporizador.current = null
    }
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) { atualizar(); return }

    if (typeof document.startViewTransition === 'function') {
      try {
        raiz.dataset.transicaoTema = 'nativa'
        const atual = document.startViewTransition(atualizar)
        transicao.current = atual
        // Ignorar uma animação interrompida não deve produzir uma rejeição sem tratamento.
        void atual.ready.catch(() => {})
        void atual.finished.then(finalizar, finalizar)
        return
      } catch { delete raiz.dataset.transicaoTema }
    }

    raiz.dataset.transicaoTema = 'cores'
    // Aplica as transições antes da mudança de cor nos navegadores sem captura de tela nativa.
    void raiz.offsetWidth
    atualizar()
    temporizador.current = window.setTimeout(finalizar, 550)
  }, [])

  useEffect(() => {
    const sincronizar = (evento: StorageEvent) => {
      if (evento.key === chaveTema || evento.key === null) mudarTema(temaSalvo())
    }
    window.addEventListener('storage', sincronizar)
    return () => window.removeEventListener('storage', sincronizar)
  }, [mudarTema])

  useEffect(() => () => {
    sequencia.current++
    transicao.current?.skipTransition()
    if (temporizador.current !== null) window.clearTimeout(temporizador.current)
    delete document.documentElement.dataset.transicaoTema
  }, [])
  return { tema, alternarTema: () => mudarTema(destino.current === 'escuro' ? 'claro' : 'escuro') }
}
