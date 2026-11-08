import type { StatusTarefa, Tarefa } from '../tarefas/tipos'

export interface FiltrosAtividades {
  inicio: string
  fim: string
  nome: string
  status: StatusTarefa | ''
  projeto: string
}

export const filtrosVazios: FiltrosAtividades = { inicio: '', fim: '', nome: '', status: '', projeto: '' }

function normalizarTexto(texto: string) {
  return texto.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLocaleLowerCase('pt-BR').trim()
}

export function intervaloInvalido({ inicio, fim }: FiltrosAtividades) {
  return Boolean(inicio && fim && inicio > fim)
}

export function filtrarAtividades(tarefas: readonly Tarefa[], filtros: FiltrosAtividades): Tarefa[] {
  if (intervaloInvalido(filtros)) return []
  const nome = normalizarTexto(filtros.nome)
  return tarefas.filter((tarefa) =>
    (!filtros.inicio || tarefa.dataCriacao >= filtros.inicio) &&
    (!filtros.fim || tarefa.dataCriacao <= filtros.fim) &&
    (!nome || normalizarTexto(tarefa.nome).includes(nome)) &&
    (!filtros.status || tarefa.status === filtros.status) &&
    (!filtros.projeto || tarefa.projeto === filtros.projeto),
  )
}
