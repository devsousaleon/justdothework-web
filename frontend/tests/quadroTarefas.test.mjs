import { test } from 'node:test'
import assert from 'node:assert/strict'
import { aplicarOrdemTarefas, contarTarefas, moverTarefa, transicaoPermitida } from '../src/features/tarefas/movimentacao.ts'

const tarefa = (id, status) => ({ id, nome: `Atividade ${id}`, descricao: 'Descrição preservada', status, categoria: 'Interface', etapa: 'Desenvolvedor', responsavel: 'ADMIN' })
const coluna = (tarefas, status) => tarefas.filter((item) => item.status === status).map((item) => item.id)

test('a matriz de transições preserva as regras do desktop e permite reordenar', () => {
  const status = ['pendente', 'executando', 'pausado']
  const esperadas = [[true, true, false], [true, true, true], [true, true, true]]
  status.forEach((origem, i) => status.forEach((destino, j) => assert.equal(transicaoPermitida(origem, destino), esperadas[i][j])))
})

test('mover entre colunas preserva campos, quantidade e unicidade sem alterar a entrada', () => {
  const entrada = Object.freeze([Object.freeze(tarefa('A', 'pendente')), Object.freeze(tarefa('B', 'executando'))])
  const resultado = moverTarefa(entrada, 'A', 'executando', 0)
  assert.deepEqual(coluna(resultado, 'executando'), ['A', 'B'])
  assert.deepEqual(resultado.find((item) => item.id === 'A'), { ...entrada[0], status: 'executando' })
  assert.equal(entrada[0].status, 'pendente')
  assert.equal(resultado.length, entrada.length)
  assert.equal(new Set(resultado.map((item) => item.id)).size, entrada.length)
})

test('a transição de pendente diretamente para pausado é recusada', () => {
  const entrada = [tarefa('A', 'pendente'), tarefa('B', 'pausado')]
  assert.deepEqual(moverTarefa(entrada, 'A', 'pausado', 0), entrada)
})

test('é possível pausar, retomar e voltar para pendente', () => {
  let tarefas = [tarefa('A', 'executando')]
  for (const destino of ['pausado', 'executando', 'pendente']) {
    tarefas = moverTarefa(tarefas, 'A', destino, 0)
    assert.equal(tarefas[0].status, destino)
    assert.equal(tarefas.length, 1)
  }
})

test('reordenar para baixo e para cima não duplica nem perde cartões', () => {
  const entrada = ['A', 'B', 'C'].map((id) => tarefa(id, 'pendente'))
  const paraBaixo = moverTarefa(entrada, 'A', 'pendente', 2)
  assert.deepEqual(coluna(paraBaixo, 'pendente'), ['B', 'C', 'A'])
  assert.deepEqual(coluna(moverTarefa(paraBaixo, 'A', 'pendente', 0), 'pendente'), ['A', 'B', 'C'])
})

test('o quadro reaplica a ordem e usa o status, os dados e os cartões da resposta mais recente', () => {
  const ordem = [tarefa('C', 'pendente'), tarefa('B', 'pendente'), tarefa('A', 'pendente'), tarefa('D', 'executando'), tarefa('E', 'pendente')]
  const atualizadas = [
    tarefa('F', 'pendente'), tarefa('A', 'executando'), tarefa('B', 'pendente'),
    { ...tarefa('C', 'pendente'), nome: 'Nome atualizado', podeMover: false }, tarefa('D', 'executando'),
  ]
  const resultado = aplicarOrdemTarefas(atualizadas, ordem)
  assert.deepEqual(coluna(resultado, 'pendente'), ['C', 'B', 'F'])
  assert.deepEqual(coluna(resultado, 'executando'), ['D', 'A'])
  assert.equal(resultado[0], atualizadas[3])
  assert.equal(resultado.length, atualizadas.length)
})

test('uma mudança local de coluna só altera o status exibido até a próxima resposta', () => {
  const tarefas = [tarefa('A', 'pendente'), tarefa('B', 'executando')]
  const ordem = moverTarefa(tarefas, 'A', 'executando', 0)
  assert.deepEqual(coluna(aplicarOrdemTarefas(tarefas, ordem, true), 'executando'), ['A', 'B'])
  assert.deepEqual(coluna(aplicarOrdemTarefas(tarefas, ordem), 'executando'), ['B'])
})

test('uma coluna vazia aceita uma atividade e a origem pode ficar vazia', () => {
  const resultado = moverTarefa([tarefa('A', 'executando')], 'A', 'pausado', 0)
  assert.deepEqual(coluna(resultado, 'executando'), [])
  assert.deepEqual(coluna(resultado, 'pausado'), ['A'])
})

test('posições fora dos limites são ajustadas e um ID desconhecido não altera dados', () => {
  const entrada = [tarefa('A', 'pendente'), tarefa('B', 'executando')]
  assert.deepEqual(coluna(moverTarefa(entrada, 'A', 'executando', 99), 'executando'), ['B', 'A'])
  assert.deepEqual(coluna(moverTarefa(entrada, 'A', 'executando', -8), 'executando'), ['A', 'B'])
  assert.deepEqual(moverTarefa(entrada, 'inexistente', 'executando', 0), entrada)
})

test('os contadores do quadro permanecem coerentes depois de uma movimentação', () => {
  const entrada = [tarefa('A', 'pendente'), tarefa('B', 'executando'), tarefa('C', 'pausado')]
  const resultado = contarTarefas(moverTarefa(entrada, 'A', 'executando', 1))
  assert.deepEqual(resultado, { pendente: 0, executando: 2, pausado: 1 })
  assert.equal(Object.values(resultado).reduce((total, valor) => total + valor, 0), entrada.length)
})
