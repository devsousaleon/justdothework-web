import type { UsuarioSessao } from './contratos.ts'
import type { SecaoPrincipal } from '../features/principal/dadosDemonstracao.ts'

export function ehOperacional(usuario: UsuarioSessao) {
  return ['desenvolvedor', 'qa tester'].includes(usuario.tipoUsuario.toLowerCase())
}

export function podeAcessarSecao(usuario: UsuarioSessao, secao: SecaoPrincipal) {
  if (usuario.ehTechLead) return true
  if (ehOperacional(usuario)) return secao === 'tarefas' || secao === 'relatorios'
  return usuario.tipoUsuario.toLowerCase() === 'historiador' && secao !== 'usuarios'
}

export function secaoInicial(usuario: UsuarioSessao): SecaoPrincipal { return ehOperacional(usuario) ? 'tarefas' : 'inicio' }
