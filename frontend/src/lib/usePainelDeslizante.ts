import { useEffect, useRef, useState } from 'react'
import type { TransitionEvent } from 'react'

export function usePainelDeslizante(aberto: boolean, conteudo?: unknown) {
  const [altura, definirAltura] = useState<number>()
  const janela = useRef<HTMLDivElement>(null)
  const painelConsulta = useRef<HTMLElement>(null)
  const painelDetalhes = useRef<HTMLElement>(null)
  const tituloDetalhes = useRef<HTMLHeadingElement>(null)
  const botaoOrigem = useRef<HTMLButtonElement | null>(null)

  useEffect(() => {
    const painel = aberto ? painelDetalhes.current : painelConsulta.current
    if (!painel) return
    const atualizarAltura = () => definirAltura(painel.getBoundingClientRect().height)
    atualizarAltura()
    const observador = new ResizeObserver(atualizarAltura)
    observador.observe(painel)
    return () => observador.disconnect()
  }, [aberto])

  useEffect(() => {
    if (aberto && conteudo) tituloDetalhes.current?.focus({ preventScroll: true })
  }, [aberto, conteudo])

  useEffect(() => {
    if (!botaoOrigem.current) return
    const temporizador = window.setTimeout(() => {
      if (aberto) {
        janela.current?.scrollIntoView({ block: 'start', behavior: 'instant' })
        tituloDetalhes.current?.focus({ preventScroll: true })
      } else {
        botaoOrigem.current?.focus({ preventScroll: true })
        if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
          botaoOrigem.current?.scrollIntoView({ block: 'nearest', inline: 'nearest', behavior: 'instant' })
        }
      }
    }, 0)
    return () => window.clearTimeout(temporizador)
  }, [aberto])

  function finalizarTransicao(evento: TransitionEvent<HTMLDivElement>) {
    if (evento.target === evento.currentTarget && evento.propertyName === 'transform' && !aberto) {
      botaoOrigem.current?.scrollIntoView({ block: 'nearest', inline: 'nearest', behavior: 'instant' })
    }
  }

  function registrarOrigem(botao: HTMLButtonElement) { botaoOrigem.current = botao }

  return { altura, janela, painelConsulta, painelDetalhes, tituloDetalhes, registrarOrigem, finalizarTransicao }
}
