import type { DadosUsuario, TipoUsuario, Usuario } from '../../lib/contratos.ts'

export interface CamposUsuario { nome: string; logon: string; tipoUsuarioId: string; senha: string; confirmacao: string }
export type CampoUsuario = keyof CamposUsuario

export function camposDoUsuario(usuario: Usuario | null): CamposUsuario {
  return { nome: usuario?.nome ?? '', logon: usuario?.logon ?? '', tipoUsuarioId: usuario?.tipoUsuarioId.toString() ?? '', senha: '', confirmacao: '' }
}

export function validarUsuario(campos: CamposUsuario, inclusao: boolean, tipos: readonly TipoUsuario[]): { campo: CampoUsuario; mensagem: string } | null {
  if (!campos.nome.trim()) return { campo: 'nome', mensagem: 'É necessário informar o nome do usuário.' }
  if (campos.nome.trim().length > 30) return { campo: 'nome', mensagem: 'O nome do usuário deve ter até 30 caracteres.' }
  if (!campos.logon.trim()) return { campo: 'logon', mensagem: 'É necessário informar o logon do usuário.' }
  if (campos.logon.trim().length > 30) return { campo: 'logon', mensagem: 'O logon deve ter até 30 caracteres.' }
  if (!tipos.some((tipo) => tipo.id === Number(campos.tipoUsuarioId))) return { campo: 'tipoUsuarioId', mensagem: 'Selecione um tipo de usuário válido.' }
  const informouSenha = Boolean(campos.senha.trim())
  if (inclusao && !informouSenha) return { campo: 'senha', mensagem: 'É necessário informar a senha.' }
  if (informouSenha && new TextEncoder().encode(campos.senha).length > 72) return { campo: 'senha', mensagem: 'A senha excede o tamanho permitido. Use uma senha mais curta (até 72 bytes).' }
  if ((informouSenha || campos.confirmacao !== '') && campos.senha !== campos.confirmacao) return { campo: 'confirmacao', mensagem: 'A confirmação deve ser igual à senha informada.' }
  return null
}

export function dadosDoUsuario(campos: CamposUsuario): DadosUsuario {
  return { nome: campos.nome.trim(), logon: campos.logon.trim(), tipoUsuarioId: Number(campos.tipoUsuarioId), ...(campos.senha.trim() ? { senha: campos.senha } : {}) }
}
