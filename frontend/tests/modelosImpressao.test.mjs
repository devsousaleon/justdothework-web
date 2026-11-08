import assert from 'node:assert/strict'
import { afterEach, test } from 'node:test'
import { api } from '../src/lib/api.ts'
import { dadosModelo, validarModelo } from '../src/features/modelos/regras.ts'
import { alternarSelecao, documentoImpressao } from '../src/features/execucoes/impressao.ts'

const fetchOriginal = globalThis.fetch
afterEach(() => { globalThis.fetch = fetchOriginal })
const json = (valor, status = 200) => new Response(JSON.stringify(valor), { status })
const tipos = [{ id: 77, descricao: 'Histórico Execução' }]

test('modelo exige nome e tipo real; conteúdo é opcional no cadastro', () => {
  assert.match(validarModelo(' ', '77', tipos), /nome/)
  assert.match(validarModelo('Nome', '1', tipos), /tipo/)
  assert.match(validarModelo('x'.repeat(51), '77', tipos), /50/)
  assert.equal(validarModelo(' Históricos ', '77', tipos), '')
  assert.deepEqual(dadosModelo(' Modelo ', '77', true, null, null), { descricao: 'Modelo', tipoModeloId: 77, ativo: true, texto: null })
})

test('renomear preserva os bytes originais; editar documento envia novo conteúdo', () => {
  const original = { texto: 'DOCX', revisao: 'REVISAO' }
  assert.equal(dadosModelo('Nome', '77', false, null, original).texto, 'DOCX')
  const editado = dadosModelo('Nome', '77', true, '<p>Novo {{Projeto.Nome}}</p>', original)
  assert.equal(editado.textoHtml, '<p>Novo {{Projeto.Nome}}</p>')
  assert.equal('texto' in editado, false)
})

test('busca modelos envia filtro inativo sem omitir false e remove filtros vazios', async () => {
  globalThis.fetch = async (url) => {
    const parametros = new URL(url, 'http://localhost').searchParams
    assert.equal(parametros.get('ativo'), 'false')
    assert.equal(parametros.get('nome'), 'Modelo & Nome')
    assert.equal(parametros.get('tipoModeloId'), '77')
    assert.equal(parametros.get('pagina'), '2')
    return json({ itens: [], total: 0 })
  }
  await api.modelos({ nome: ' Modelo & Nome ', ativo: 'false', tipoModeloId: '77', pagina: 2 })
})

test('CRUD e geração da impressão usam token e revisão e mantêm IDs selecionados', async () => {
  const chamadas = []
  globalThis.fetch = async (url, opcoes) => {
    if (url.endsWith('antiforgery')) return json({ token: 'CSRF' })
    chamadas.push({ url, opcoes })
    return url.endsWith('impressao') ? json({ registros: [] }) : new Response(null, { status: 204 })
  }
  await api.editarModelo(5, { descricao: 'Nome', tipoModeloId: 77, ativo: true, texto: 'DOCX', revisao: 'REVISAO' })
  await api.excluirModelo(5, 'REVISAO')
  await api.prepararImpressao([22, 21], 5)
  assert.equal(chamadas[0].opcoes.method, 'PUT'); assert.equal(chamadas[1].opcoes.method, 'DELETE')
  assert.deepEqual(JSON.parse(chamadas[1].opcoes.body), { revisao: 'REVISAO' })
  assert.deepEqual(JSON.parse(chamadas[2].opcoes.body), { execucaoIds: [22, 21], modeloId: 5 })
  assert.ok(chamadas.every(({ opcoes }) => opcoes.headers.get('X-CSRF-TOKEN') === 'CSRF'))
})

test('validação do servidor sobre modelo ausente aparece na interface', async () => {
  globalThis.fetch = async (url) => url.endsWith('antiforgery') ? json({ token: 'CSRF' }) : json({ title: 'Cadastre um modelo ativo antes de imprimir.' }, 400)
  await assert.rejects(api.prepararImpressao([21], 5), /Cadastre um modelo ativo/)
})

test('seleção preserva ordem entre páginas, elimina duplicatas e limita o lote', () => {
  assert.deepEqual(alternarSelecao([22, 21], [21, 23], true), [22, 21, 23])
  assert.deepEqual(alternarSelecao([22, 21, 23], [21], false), [22, 23])
  assert.throws(() => alternarSelecao(Array.from({ length: 100 }, (_, n) => n + 1), [101], true), /100/)
})

test('impressão usa medidas do modelo e separa registros com cabeçalhos próprios', () => {
  const pagina = { larguraMm: 210, alturaMm: 297, margemSuperiorMm: 20, margemDireitaMm: 15, margemInferiorMm: 20, margemEsquerdaMm: 15 }
  const html = documentoImpressao({ nomeModelo: '</title><script>alert(1)</script>', pagina, registros: [
    { html: '<p>Primeiro</p>', cabecalho: '<p>Projeto A</p>', rodape: '<p>Emissor</p>', pagina },
    { html: '<p>Segundo</p>', cabecalho: '<p>Projeto B</p>', rodape: '<p>Emissor</p>', pagina },
  ] })
  assert.match(html, /size:210mm 297mm/)
  assert.equal((html.match(/<section class="registro">/g) ?? []).length, 2)
  assert.ok(html.indexOf('Primeiro') < html.indexOf('Segundo'))
  assert.match(html, /default-src 'none'/)
  assert.doesNotMatch(html, /<script>/)
  assert.throws(() => documentoImpressao({ nomeModelo: 'X', pagina: { ...pagina, larguraMm: NaN }, registros: [] }), /inválidas/)
})
