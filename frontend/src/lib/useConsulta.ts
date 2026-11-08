import { useCallback, useEffect, useState } from 'react'
import { mensagemErro } from './api'

export function useConsulta<T>(consultar: (signal: AbortSignal) => Promise<T>, preservarDados = false, chave = 0) {
  const [versao, definirVersao] = useState(0)
  const recarregar = useCallback(() => definirVersao((anterior) => anterior + 1), [])
  const [estado, definirEstado] = useState<{ consultar: typeof consultar; versao: number; chave: number; dados: T | null; erro: string } | null>(null)
  const atual = estado?.consultar === consultar && estado.versao === versao && estado.chave === chave
  useEffect(() => {
    const controle = new AbortController()
    consultar(controle.signal).then((valor) => {
      if (!controle.signal.aborted) definirEstado({ consultar, versao, chave, dados: valor, erro: '' })
    }).catch((falha: unknown) => {
      if (!controle.signal.aborted) definirEstado((anterior) => ({ consultar, versao, chave, dados: preservarDados ? anterior?.dados ?? null : null, erro: mensagemErro(falha) }))
    })
    return () => controle.abort()
  }, [consultar, versao, preservarDados, chave])
  return { dados: atual || preservarDados ? estado?.dados ?? null : null, carregando: !atual, erro: atual ? estado.erro : '', recarregar }
}
