import type { FiltroExecucoes } from '../../lib/contratos.ts'

export const filtrosExecucoesVazios: FiltroExecucoes = { projetoId: '', dataInicio: '', dataFim: '', etapa: '', usuarioId: '', pagina: 1 }

export function validarFiltrosExecucoes(filtros: FiltroExecucoes) {
  if ((filtros.dataInicio && filtros.dataInicio < '1753-01-01') || (filtros.dataFim && filtros.dataFim < '1753-01-01')) return 'Informe datas a partir de 01/01/1753.'
  if (filtros.dataInicio && filtros.dataFim && filtros.dataInicio > filtros.dataFim) return 'A data de início deve ser anterior ou igual à data de fim.'
  return ''
}

export function mesmosFiltrosExecucoes(a: FiltroExecucoes, b: FiltroExecucoes) {
  return a.projetoId === b.projetoId && a.dataInicio === b.dataInicio && a.dataFim === b.dataFim && a.etapa === b.etapa && a.usuarioId === b.usuarioId
}
