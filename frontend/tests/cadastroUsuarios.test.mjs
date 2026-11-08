import assert from 'node:assert/strict'
import { afterEach, test } from 'node:test'
import { api, ErroApi } from '../src/lib/api.ts'
import { camposDoUsuario, dadosDoUsuario, validarUsuario } from '../src/features/usuarios/regras.ts'

const tipos = [{ id: 51, tipo: 'Historiador' }, { id: 92, tipo: 'Desenvolvedor' }]
const valido = { nome: 'Maria', logon: 'maria', tipoUsuarioId: '92', senha: ' teste@123 ', confirmacao: ' teste@123 ' }
const original = globalThis.fetch
afterEach(() => { globalThis.fetch = original })
const json = (dados, status = 200) => new Response(JSON.stringify(dados), { status, headers: { 'Content-Type': 'application/json' } })

test('cadastro exige nome, logon, perfil real e senha na inclusão', () => {
  assert.equal(validarUsuario(valido, true, tipos), null)
  for (const [campo, valor] of [['nome', ' '], ['logon', ''], ['tipoUsuarioId', '1'], ['senha', ' ']]) {
    assert.equal(validarUsuario({ ...valido, [campo]: valor }, true, tipos)?.campo, campo)
  }
  assert.equal(validarUsuario({ ...valido, nome: 'a'.repeat(31) }, true, tipos)?.campo, 'nome')
  assert.equal(validarUsuario({ ...valido, logon: 'a'.repeat(31) }, true, tipos)?.campo, 'logon')
})

test('senha respeita 72 bytes UTF-8 e confirmação exata, incluindo espaços', () => {
  assert.equal(validarUsuario({ ...valido, senha: 'á'.repeat(36), confirmacao: 'á'.repeat(36) }, true, tipos), null)
  assert.equal(validarUsuario({ ...valido, senha: 'á'.repeat(37), confirmacao: 'á'.repeat(37) }, true, tipos)?.campo, 'senha')
  assert.equal(validarUsuario({ ...valido, confirmacao: valido.senha.trim() }, true, tipos)?.campo, 'confirmacao')
  assert.equal(validarUsuario({ ...valido, senha: 'nova', confirmacao: '' }, false, tipos)?.campo, 'confirmacao')
})

test('edição sem nova senha preserva credencial e não carrega senha anterior na ficha', () => {
  const usuario = { id: 77, nome: 'Maria', logon: 'maria', tipoUsuarioId: 92, tipoUsuario: 'Desenvolvedor' }
  const campos = camposDoUsuario(usuario)
  assert.equal(campos.senha, '')
  assert.equal(campos.confirmacao, '')
  assert.equal(validarUsuario(campos, false, tipos), null)
  assert.equal(validarUsuario({ ...campos, senha: ' ', confirmacao: ' ' }, false, tipos), null)
  assert.deepEqual(dadosDoUsuario({ ...campos, nome: ' Maria ', logon: ' maria ', senha: ' ' }), { nome: 'Maria', logon: 'maria', tipoUsuarioId: 92 })
  assert.equal(dadosDoUsuario(valido).senha, valido.senha)
  assert.equal(camposDoUsuario(null).tipoUsuarioId, '')
})

test('API de usuários usa POST, PUT e DELETE com token atual e preserva senha omitida', async () => {
  const chamadas = []
  let tokens = 0
  globalThis.fetch = async (url, opcoes) => {
    chamadas.push({ url, opcoes })
    if (url.endsWith('/antiforgery')) return json({ token: `token-${++tokens}` })
    return opcoes.method === 'POST' ? json({ id: 77 }, 201) : new Response(null, { status: 204 })
  }
  assert.deepEqual(await api.incluirUsuario({ ...dadosDoUsuario(valido), senha: valido.senha }), { id: 77 })
  await api.editarUsuario(77, dadosDoUsuario({ ...valido, senha: '', confirmacao: '' }))
  await api.excluirUsuario(77)
  const escritas = chamadas.filter(({ opcoes }) => ['POST', 'PUT', 'DELETE'].includes(opcoes.method))
  assert.deepEqual(escritas.map(({ opcoes }) => opcoes.method), ['POST', 'PUT', 'DELETE'])
  assert.deepEqual(escritas.map(({ opcoes }) => opcoes.headers.get('X-CSRF-TOKEN')), ['token-1', 'token-2', 'token-3'])
  assert.ok(escritas.every(({ opcoes }) => opcoes.credentials === 'same-origin'))
  assert.equal(JSON.parse(escritas[0].opcoes.body).senha, valido.senha)
  assert.equal(Object.hasOwn(JSON.parse(escritas[1].opcoes.body), 'senha'), false)
  assert.equal(escritas[2].opcoes.body, undefined)
  assert.equal(escritas[2].url, '/api/v1/usuarios/77')
})

test('falha de vínculo na exclusão chega à ficha como conflito, sem simular sucesso', async () => {
  globalThis.fetch = async (url) => url.endsWith('/antiforgery') ? json({ token: 'token' }) : json({ detail: 'O usuário possui execuções registradas e não pode ser excluído.' }, 409)
  await assert.rejects(api.excluirUsuario(77), (erro) => erro instanceof ErroApi && erro.status === 409 && erro.message.includes('execuções registradas'))
})
