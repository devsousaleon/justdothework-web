import type { Modelo, TipoModelo } from '../../lib/contratos.ts'

export function validarModelo(nome: string, tipoId: string, tipos: readonly TipoModelo[]) {
  if (!nome.trim()) return 'Informe o nome do modelo.'
  if (nome.trim().length > 50) return 'O nome do modelo deve ter até 50 caracteres.'
  if (!tipos.some((tipo) => tipo.id === Number(tipoId))) return 'Selecione um tipo de modelo existente.'
  return ''
}

export function dadosModelo(nome: string, tipoId: string, ativo: boolean, htmlEditado: string | null, original: Modelo | null) {
  return { descricao: nome.trim(), tipoModeloId: Number(tipoId), ativo,
    ...(htmlEditado !== null ? { textoHtml: htmlEditado } : { texto: original?.texto ?? null }) }
}
