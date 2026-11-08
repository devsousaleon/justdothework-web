import assert from 'node:assert/strict'
import { afterEach, test } from 'node:test'
import { api } from '../src/lib/api.ts'
import { filtrosExecucoesVazios, mesmosFiltrosExecucoes, validarFiltrosExecucoes } from '../src/features/execucoes/filtros.ts'

const fetchOriginal = globalThis.fetch
afterEach(() => { globalThis.fetch = fetchOriginal })

test('período permite um limite ou mesmo dia e recusa datas invertidas ou fora do SQL Server', () => {
  assert.equal(validarFiltrosExecucoes(filtrosExecucoesVazios), '')
  assert.equal(validarFiltrosExecucoes({ ...filtrosExecucoesVazios, dataInicio: '2026-10-21' }), '')
  assert.equal(validarFiltrosExecucoes({ ...filtrosExecucoesVazios, dataInicio: '2026-10-21', dataFim: '2026-10-21' }), '')
  assert.match(validarFiltrosExecucoes({ ...filtrosExecucoesVazios, dataInicio: '2026-10-22', dataFim: '2026-10-21' }), /anterior ou igual/)
  assert.match(validarFiltrosExecucoes({ ...filtrosExecucoesVazios, dataFim: '1752-12-31' }), /1753/)
})

test('paginação mantém a seleção; mudar qualquer filtro identifica uma nova consulta', () => {
  assert.equal(mesmosFiltrosExecucoes(filtrosExecucoesVazios, { ...filtrosExecucoesVazios, pagina: 2 }), true)
  for (const campo of ['projetoId', 'dataInicio', 'dataFim', 'etapa', 'usuarioId']) {
    assert.equal(mesmosFiltrosExecucoes(filtrosExecucoesVazios, { ...filtrosExecucoesVazios, [campo]: 'valor' }), false)
  }
})

test('API envia todos os filtros para pesquisa paginada, omite vazios e busca autores em rota própria', async () => {
  const chamadas = []
  globalThis.fetch = async (url) => {
    chamadas.push(url)
    return new Response(JSON.stringify({ itens: [], total: 0 }), { status: 200 })
  }
  await api.historicoExecucoes({ projetoId: '7', dataInicio: '2026-10-01', dataFim: '2026-10-21', etapa: '2', usuarioId: '202', pagina: 3 })
  const busca = new URL(chamadas[0], 'http://localhost').searchParams
  assert.deepEqual(Object.fromEntries(busca), { projetoId: '7', dataInicio: '2026-10-01', dataFim: '2026-10-21', etapa: '2', usuarioId: '202', pagina: '3', tamanhoPagina: '25' })
  await api.historicoExecucoes(filtrosExecucoesVazios)
  assert.equal(chamadas[1], '/api/v1/execucoes?pagina=1&tamanhoPagina=25')
  await api.usuariosExecucoes()
  assert.equal(chamadas[2], '/api/v1/execucoes/usuarios')
})
