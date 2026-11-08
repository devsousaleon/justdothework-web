import test from 'node:test'
import assert from 'node:assert/strict'
import { filtrarAtividades, filtrosVazios, intervaloInvalido } from '../src/features/atividades/consulta.ts'
import { criarTarefasDemonstracao } from '../src/features/tarefas/dadosDemonstracao.ts'
import { moverTarefa } from '../src/features/tarefas/movimentacao.ts'

const dados = criarTarefasDemonstracao('ADMIN')
const consultar = (filtros = {}, tarefas = dados) => filtrarAtividades(tarefas, { ...filtrosVazios, ...filtros })

test('consulta inicial preserva todas as atividades e a ordem sem alterar a origem', () => {
  assert.deepEqual(consultar(), dados)
  assert.notEqual(consultar(), dados)
  assert.equal(consultar()[0], dados[0])
})

test('nome aceita busca parcial, acentos, maiúsculas e espaços externos', () => {
  assert.deepEqual(consultar({ nome: '  NAVEGACAO  ' }).map((t) => t.id), ['ATV-031', 'ATV-025'])
  assert.equal(consultar({ nome: 'relatórios' }).length, 1)
})

test('datas incluem os dois limites e permitem somente início ou somente fim', () => {
  assert.deepEqual(consultar({ inicio: '2026-10-11', fim: '2026-10-12' }).map((t) => t.id), ['ATV-027', 'ATV-028'])
  assert.equal(consultar({ inicio: '2026-10-19' }).length, 1)
  assert.equal(consultar({ fim: '2026-10-10' }).length, 1)
  assert.equal(consultar({ inicio: '2026-10-11', fim: '2026-10-11' }).length, 1)
})

test('período invertido é inválido e não retorna resultados', () => {
  const filtros = { ...filtrosVazios, inicio: '2026-10-19', fim: '2026-10-10' }
  assert.equal(intervaloInvalido(filtros), true)
  assert.deepEqual(filtrarAtividades(dados, filtros), [])
  assert.equal(intervaloInvalido(filtrosVazios), false)
})

test('combina nome, período, status e projeto, sem misturar projetos', () => {
  const tarefas = [...dados, { ...dados[6], id: 'OUTRA', projeto: 'Outro projeto' }]
  const resultados = consultar({ nome: 'painel', inicio: '2026-10-16', fim: '2026-10-16', status: 'executando', projeto: 'JustDoTheWork Web' }, tarefas)
  assert.deepEqual(resultados.map((t) => t.id), ['ATV-024'])
  assert.deepEqual(consultar({ projeto: 'Outro projeto' }, tarefas).map((t) => t.id), ['OUTRA'])
})

test('busca sem correspondência fica vazia e limpar filtros recupera todos', () => {
  assert.deepEqual(consultar({ nome: 'não existe' }), [])
  assert.deepEqual(consultar({ status: 'pausado', nome: 'painel' }), [])
  assert.equal(consultar().length, 10)
})

test('consulta acompanha o status alterado no quadro e preserva os metadados', () => {
  const alteradas = moverTarefa(dados, 'ATV-026', 'executando', 0)
  const resultado = consultar({ status: 'executando', nome: 'cadastro de atividades' }, alteradas)
  assert.equal(resultado.length, 1)
  assert.equal(resultado[0].projeto, dados[0].projeto)
  assert.equal(resultado[0].dataCriacao, dados[0].dataCriacao)
  assert.equal(dados[0].status, 'pendente')
})
