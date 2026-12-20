import assert from 'node:assert/strict'
import { afterEach, test } from 'node:test'
import { api, ErroApi } from '../src/lib/api.ts'

const fetchOriginal = globalThis.fetch
const timeoutOriginal = AbortSignal.timeout
afterEach(() => { globalThis.fetch = fetchOriginal; AbortSignal.timeout = timeoutOriginal })
const pagina = { itens: [{ id: 10, nome: 'Usuário carregado' }], total: 1, pagina: 1, tamanhoPagina: 25 }
const json = (dados) => new Response(JSON.stringify(dados), { headers: { 'Content-Type': 'application/json' } })

test('o ciclo iniciar, descartar e iniciar do React envia só a consulta válida de usuários e perfis', async () => {
  const chamadas = []
  globalThis.fetch = async (url) => {
    chamadas.push(url)
    return json(url.includes('/tipos-usuario') ? [{ id: 44, tipo: 'Tech Lead' }] : pagina)
  }
  const descartada = new AbortController()
  const vigente = new AbortController()
  const usuariosDescartados = assert.rejects(api.usuarios('', 1, descartada.signal), { name: 'AbortError' })
  const tiposDescartados = assert.rejects(api.tiposUsuario(descartada.signal), { name: 'AbortError' })

  descartada.abort()
  const [usuarios, tipos] = await Promise.all([
    api.usuarios('', 1, vigente.signal), api.tiposUsuario(vigente.signal), usuariosDescartados, tiposDescartados,
  ])

  assert.deepEqual(chamadas, ['/api/v1/usuarios?pagina=1&tamanhoPagina=25', '/api/v1/tipos-usuario'])
  assert.deepEqual(usuarios, pagina)
  assert.deepEqual(tipos, [{ id: 44, tipo: 'Tech Lead' }])
})

test('uma consulta já cancelada não chega ao servidor', async () => {
  globalThis.fetch = async () => { assert.fail('A consulta cancelada não deve enviar HTTP') }
  await assert.rejects(api.sessao(AbortSignal.abort()), { name: 'AbortError' })
})

test('trocar de tela ainda cancela uma consulta que já começou', async () => {
  let iniciou
  const inicio = new Promise((resolver) => { iniciou = resolver })
  globalThis.fetch = async (_url, { signal }) => new Promise((_resolver, rejeitar) => {
    signal.addEventListener('abort', () => rejeitar(signal.reason), { once: true })
    iniciou()
  })
  const controle = new AbortController()
  const consulta = api.usuarios('', 1, controle.signal)
  const cancelada = assert.rejects(consulta, { name: 'AbortError' })
  await inicio

  controle.abort()

  await cancelada
})

test('espera excedida tem mensagem própria e não é apresentada como falta de conexão', async () => {
  const tempo = new AbortController()
  AbortSignal.timeout = () => tempo.signal
  globalThis.fetch = async (_url, { signal }) => new Promise((_resolver, rejeitar) => {
    signal.addEventListener('abort', () => rejeitar(signal.reason), { once: true })
    tempo.abort(new DOMException('Tempo excedido', 'TimeoutError'))
  })

  await assert.rejects(api.usuarios('', 1), (erro) =>
    erro instanceof ErroApi && erro.status === 0 && erro.message === 'O servidor demorou para responder. Tente novamente em instantes.')
})

for (const status of [200, 503]) {
  test(`espera excedida durante a leitura do JSON com HTTP ${status} tem mensagem própria`, async () => {
    const tempo = new AbortController()
    AbortSignal.timeout = () => tempo.signal
    globalThis.fetch = async (_url, { signal }) => new Response(new ReadableStream({
      pull(corpo) {
        tempo.abort(new DOMException('Tempo excedido', 'TimeoutError'))
        corpo.error(signal.reason)
      },
    }, { highWaterMark: 0 }), { status, headers: { 'Content-Type': 'application/json' } })

    await assert.rejects(api.usuarios('', 1), (erro) =>
      erro instanceof ErroApi && erro.status === 0 && erro.message === 'O servidor demorou para responder. Tente novamente em instantes.')
  })
}
