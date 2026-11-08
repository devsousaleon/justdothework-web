export const tiposUsuarioDemonstracao = ['Historiador', 'Desenvolvedor', 'QA Tester', 'Tech Lead'] as const
export type TipoUsuario = typeof tiposUsuarioDemonstracao[number]

export interface UsuarioDemonstracao {
  id: string
  nome: string
  logon: string
  tipo: TipoUsuario
}

export const usuariosDemonstracao: readonly UsuarioDemonstracao[] = [
  { id: 'USR-001', nome: 'ADMIN', logon: 'adm', tipo: 'Tech Lead' },
  { id: 'USR-002', nome: 'Marina Almeida', logon: 'marina.almeida', tipo: 'Historiador' },
  { id: 'USR-003', nome: 'Rafael Moura', logon: 'rafael.moura', tipo: 'Desenvolvedor' },
  { id: 'USR-004', nome: 'Camila Rocha', logon: 'camila.rocha', tipo: 'QA Tester' },
  { id: 'USR-005', nome: 'Bruno Lima', logon: 'bruno.lima', tipo: 'Desenvolvedor' },
  { id: 'USR-006', nome: 'Júlia Fernandes', logon: 'julia.fernandes', tipo: 'Historiador' },
]

export function filtrarUsuarios(nome: string): readonly UsuarioDemonstracao[] {
  const normalizar = (texto: string) => texto.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLocaleLowerCase('pt-BR').trim()
  const busca = normalizar(nome)
  return usuariosDemonstracao.filter((usuario) => normalizar(usuario.nome).includes(busca))
}
