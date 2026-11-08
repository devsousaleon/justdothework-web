import type { Atividade, UsuarioSessao } from '../../lib/contratos'

export function permissoesAtividade(atividade: Atividade, usuario: UsuarioSessao) {
  const responsavel = atividade.usuarioResponsavelId === usuario.id
  const tipoEtapa = ({ 1: 'historiador', 2: 'desenvolvedor', 3: 'qa tester' } as Record<number, string>)[atividade.etapa]
  const perfilCorreto = usuario.tipoUsuario.toLowerCase() === tipoEtapa
  const movimentar = responsavel && perfilCorreto && [2, 3, 4].includes(atividade.status) && (atividade.etapa === 1 || atividade.status !== 2)
  const cancelar = movimentar || (usuario.ehTechLead && [2, 3, 4].includes(atividade.status))
  return {
    editar: [1, 2, 3, 4].includes(atividade.status), avancar: movimentar, cancelar,
    devolver: movimentar && atividade.etapa === 3,
    excluir: (usuario.ehTechLead || (responsavel && perfilCorreto)) && atividade.etapa === 1 && [1, 2].includes(atividade.status) && !atividade.temExecucoes,
    vincular: usuario.ehTechLead && atividade.usuarioResponsavelId === null && [2, 3, 4].includes(atividade.status),
  }
}

export function validarAtividade(nome: string, projetoId: string, avancar = false, temDescricao = false) {
  if (!nome.trim()) return { campo: 'nome', mensagem: 'É necessário informar o nome da atividade.' }
  if (nome.trim().length > 50) return { campo: 'nome', mensagem: 'O nome deve ter até 50 caracteres.' }
  if (!Number.isSafeInteger(Number(projetoId)) || Number(projetoId) <= 0) return { campo: 'projeto', mensagem: 'É necessário vincular a atividade a um projeto.' }
  if (avancar && !temDescricao) return { campo: 'descricao', mensagem: 'É necessário informar a descrição da atividade antes de avançar.' }
  return null
}
