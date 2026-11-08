import type { AtividadeResumo, UsuarioSessao } from '../../lib/contratos'
import type { StatusTarefa, Tarefa } from './tipos'

const etapas: Record<number, string> = { 1: 'Historiador', 2: 'Desenvolvedor', 3: 'QA Tester', 4: 'Finalizada' }
export const numeroStatus: Record<StatusTarefa, number> = { pendente: 2, executando: 3, pausado: 4 }

export function criarTarefas(atividades: readonly AtividadeResumo[], usuario: UsuarioSessao): Tarefa[] {
  return atividades.flatMap((atividade) => {
    const status: StatusTarefa | undefined = atividade.status === 2 ? 'pendente' : atividade.status === 3 ? 'executando' : atividade.status === 4 ? 'pausado' : undefined
    if (!status) return []
    return [{ id: String(atividade.id), nome: atividade.nome, descricao: atividade.projeto,
      status, categoria: etapas[atividade.etapa] ?? 'Etapa não informada', etapa: etapas[atividade.etapa] ?? '—',
      responsavel: atividade.status === 2 && [2, 3].includes(atividade.etapa) && !(atividade.etapa === 2 && atividade.retornoExclusivo) ? 'Disponível para a equipe' : atividade.responsavel, projeto: atividade.projeto, dataCriacao: atividade.dataCriacao.slice(0, 10),
      podeMover: etapas[atividade.etapa]?.toLowerCase() === usuario.tipoUsuario.toLowerCase() &&
        (atividade.usuarioResponsavelId === usuario.id || (atividade.status === 2 && [2, 3].includes(atividade.etapa) && !(atividade.etapa === 2 && atividade.retornoExclusivo))),
    }]
  })
}
