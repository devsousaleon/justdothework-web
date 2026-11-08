export type StatusTarefa = 'pendente' | 'executando' | 'pausado'
export type CategoriaTarefa = string

export interface Tarefa {
  id: string
  nome: string
  descricao: string
  status: StatusTarefa
  categoria: CategoriaTarefa
  etapa: string
  responsavel: string
  projeto: string
  dataCriacao: string
  podeMover?: boolean
}

export const nomesStatus: Record<StatusTarefa, string> = {
  pendente: 'Pendente',
  executando: 'Executando',
  pausado: 'Pausado',
}

export function ehStatusTarefa(valor: unknown): valor is StatusTarefa {
  return valor === 'pendente' || valor === 'executando' || valor === 'pausado'
}
