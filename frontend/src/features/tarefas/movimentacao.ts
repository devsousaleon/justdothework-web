import type { StatusTarefa, Tarefa } from './tipos'

export type PosicaoTarefa = Pick<Tarefa, 'id' | 'status'>

export function aplicarOrdemTarefas(tarefas: readonly Tarefa[], ordem: readonly PosicaoTarefa[], usarStatusLocal = false): Tarefa[] {
  const posicoes = new Map(ordem.map(({ id, status }, indice) => [id, { status, indice }]))
  const ordenadas = tarefas.map((tarefa) => {
    const posicao = posicoes.get(tarefa.id)
    const status = usarStatusLocal && posicao ? posicao.status : tarefa.status
    return {
      tarefa: status === tarefa.status ? tarefa : { ...tarefa, status },
      indice: posicao?.status === status ? posicao.indice : ordem.length,
    }
  })
  return ordenadas.sort((a, b) => a.indice - b.indice).map(({ tarefa }) => tarefa)
}

export function transicaoPermitida(origem: StatusTarefa, destino: StatusTarefa): boolean {
  if (origem === destino) return true
  if (origem === 'pendente') return destino === 'executando'
  return destino === 'pendente' || destino === 'executando' || destino === 'pausado'
}

/** O índice corresponde à posição final do cartão dentro da coluna de destino. */
export function moverTarefa(tarefas: readonly Tarefa[], id: string, destino: StatusTarefa, indice: number): Tarefa[] {
  const tarefa = tarefas.find((item) => item.id === id)
  if (!tarefa || !transicaoPermitida(tarefa.status, destino)) return [...tarefas]

  const restantes = tarefas.filter((item) => item.id !== id)
  const coluna = restantes.filter((item) => item.status === destino)
  const posicao = Number.isFinite(indice)
    ? Math.max(0, Math.min(Math.trunc(indice), coluna.length))
    : coluna.length

  const proxima = coluna[posicao]
  const ultima = coluna.at(-1)
  const indiceGeral = proxima
    ? restantes.findIndex((item) => item.id === proxima.id)
    : ultima ? restantes.findIndex((item) => item.id === ultima.id) + 1 : restantes.length

  restantes.splice(indiceGeral, 0, { ...tarefa, status: destino })
  return restantes
}

export function contarTarefas(tarefas: readonly Tarefa[]): Record<StatusTarefa, number> {
  return tarefas.reduce((contagem, tarefa) => {
    contagem[tarefa.status]++
    return contagem
  }, { pendente: 0, executando: 0, pausado: 0 })
}
