import assert from 'node:assert/strict'
import { afterEach, test } from 'node:test'
import { api, ErroApi, parametros } from '../src/lib/api.ts'
import { criarTarefas } from '../src/features/tarefas/integracao.ts'

const fetchOriginal = globalThis.fetch
const windowOriginal = globalThis.window
afterEach(() => { globalThis.fetch = fetchOriginal; globalThis.window = windowOriginal })
const json = (dados, status = 200) => new Response(JSON.stringify(dados), { status, headers: { 'Content-Type': 'application/json' } })
const usuario = { id: 10, nome: 'Historiador real', tipoUsuario: 'Historiador', tipoUsuarioId: 51, ehTechLead: false }
const atividade = { id: 72, nome: 'Atividade real', status: 2, etapa: 1, projetoId: null, projeto: 'Sem projeto', usuarioResponsavelId: 10, responsavel: usuario.nome, dataCriacao: '2026-10-19T23:59:00' }

test('login envia senha intacta, cookies e token anônimo; escrita seguinte obtém token da nova sessão', async () => {
  const chamadas = []
  let tokens = 0
  globalThis.fetch = async (url, opcoes) => {
    chamadas.push({ url, opcoes })
    if (url.endsWith('/antiforgery')) return json({ token: `token-${++tokens}` })
    if (url.endsWith('/entrar')) return json(usuario)
    return new Response(null, { status: 204 })
  }
  assert.deepEqual(await api.entrar(' hist ', ' senha com espaços '), usuario)
  await api.alterarStatus(atividade, 3)
  assert.equal(chamadas.length, 4)
  assert.deepEqual(JSON.parse(chamadas[1].opcoes.body), { logon: 'hist', senha: ' senha com espaços ' })
  assert.equal(chamadas[1].opcoes.headers.get('X-CSRF-TOKEN'), 'token-1')
  assert.equal(chamadas[3].opcoes.headers.get('X-CSRF-TOKEN'), 'token-2')
  assert.deepEqual(JSON.parse(chamadas[3].opcoes.body), { statusAtual: 2, etapaAtual: 1, usuarioResponsavelAtualId: 10, novoStatus: 3 })
  assert.ok(chamadas.every(({ opcoes }) => opcoes.credentials === 'same-origin' && opcoes.cache === 'no-store'))
})

test('filtros são enviados ao servidor com datas e IDs, sem campos vazios', async () => {
  const filtro = { nome: '  ação & revisão ', status: 6, projetoId: 91, dataInicioCriacao: '2026-10-01', dataFimCriacao: '2026-10-19', pagina: 2, tamanhoPagina: 25 }
  globalThis.fetch = async (url) => {
    const busca = new URL(url, 'http://localhost').searchParams
    assert.equal(busca.get('nome'), 'ação & revisão')
    for (const [chave, valor] of Object.entries(filtro)) if (chave !== 'nome') assert.equal(busca.get(chave), String(valor))
    return json({ itens: [], total: 0, pagina: 2, tamanhoPagina: 25 })
  }
  assert.deepEqual((await api.atividades(filtro)).itens, [])
  assert.equal(parametros({ nome: '', status: undefined, pagina: 1 }), 'pagina=1')
})

test('projetos carregam todas as páginas usando os IDs reais', async () => {
  globalThis.fetch = async (url) => {
    const pagina = Number(new URL(url, 'http://localhost').searchParams.get('pagina'))
    return json({ itens: [{ id: pagina === 1 ? 91 : 202, nome: `Projeto ${pagina}` }], total: 101, tamanhoPagina: 100, pagina })
  }
  assert.deepEqual((await api.projetos()).map(({ id }) => id), [91, 202])
})

test('sessão expirada avisa a aplicação; falhas de login e conexão não viram dados demonstrativos', async () => {
  const janela = new EventTarget()
  globalThis.window = janela
  let expiracoes = 0
  janela.addEventListener('sessao-expirada', () => expiracoes++)
  globalThis.fetch = async (url) => url.endsWith('/antiforgery') ? json({ token: 'token' }) : json({ detail: 'Credenciais inválidas' }, 401)
  await assert.rejects(api.entrar('hist', 'errada'), (erro) => erro instanceof ErroApi && erro.status === 401)
  assert.equal(expiracoes, 0)
  await assert.rejects(api.painel(), (erro) => erro.status === 401)
  assert.equal(expiracoes, 1)
  await api.sair() // uma sessão já expirada também permite retornar ao login
  globalThis.fetch = async () => { throw new TypeError('offline') }
  await assert.rejects(api.usuarios('', 1), (erro) => erro instanceof ErroApi && erro.status === 0)
})

test('quadro usa IDs, projeto e etapa do banco e limita arraste ao responsável com perfil da etapa', () => {
  const tarefas = criarTarefas([atividade, { ...atividade, id: 73, status: 4, etapa: 2 }, { ...atividade, id: 74, usuarioResponsavelId: 20 }, { ...atividade, id: 75, status: 6 }], usuario)
  assert.deepEqual(tarefas.map(({ id }) => id), ['72', '73', '74'])
  assert.deepEqual(tarefas.map(({ podeMover }) => podeMover), [true, false, false])
  assert.equal(tarefas[0].categoria, 'Historiador')
  assert.equal(tarefas[0].descricao, 'Sem projeto')
  assert.equal(tarefas[0].dataCriacao, '2026-10-19')
  assert.equal(criarTarefas([atividade], { ...usuario, tipoUsuario: 'Tech Lead', ehTechLead: true })[0].podeMover, false)
})
