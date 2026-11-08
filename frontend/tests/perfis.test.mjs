import assert from 'node:assert/strict'
import { test } from 'node:test'
import { criarTarefas } from '../src/features/tarefas/integracao.ts'
import { podeAcessarSecao, secaoInicial } from '../src/lib/perfis.ts'

const usuario = (tipoUsuario, id = 20) => ({ id, nome: tipoUsuario, tipoUsuario, ehTechLead: tipoUsuario === 'Tech Lead', tipoUsuarioId: id })
const tarefa = { id: 8, nome: 'Fila', projeto: 'Projeto', projetoId: 7, etapa: 2, status: 2, dataCriacao: '2026-10-19T12:00:00', usuarioResponsavelId: 90, responsavel: 'Outro dev', retornoExclusivo: false }

test('dev e tester entram nas tarefas e têm apenas tarefas e execuções no menu', () => {
  for (const perfil of ['Desenvolvedor', 'QA Tester']) {
    const sessao = usuario(perfil)
    assert.equal(secaoInicial(sessao), 'tarefas')
    for (const secao of ['inicio', 'atividades', 'usuarios', 'modelos']) assert.equal(podeAcessarSecao(sessao, secao), false)
    for (const secao of ['tarefas', 'relatorios']) assert.equal(podeAcessarSecao(sessao, secao), true)
  }
  assert.equal(podeAcessarSecao(usuario('Historiador'), 'atividades'), true)
  assert.equal(podeAcessarSecao(usuario('Historiador'), 'usuarios'), false)
  assert.equal(podeAcessarSecao(usuario('Tech Lead'), 'usuarios'), true)
})

test('pendente da própria etapa pode ser assumida sem ser o responsável anterior', () => {
  const dev = usuario('Desenvolvedor')
  assert.equal(criarTarefas([tarefa], dev)[0].podeMover, true)
  assert.equal(criarTarefas([tarefa], dev)[0].responsavel, 'Disponível para a equipe')
  assert.equal(criarTarefas([tarefa], usuario('QA Tester'))[0].podeMover, false)
  assert.equal(criarTarefas([{ ...tarefa, etapa: 3 }], usuario('QA Tester'))[0].podeMover, true)
  for (const status of [3, 4]) {
    assert.equal(criarTarefas([{ ...tarefa, status }], dev)[0].podeMover, false)
    assert.equal(criarTarefas([{ ...tarefa, status, usuarioResponsavelId: dev.id }], dev)[0].podeMover, true)
  }
})

test('devolução reservada pelo tester só pode ser iniciada pelo dev anterior', () => {
  const devolvida = { ...tarefa, retornoExclusivo: true }
  assert.equal(criarTarefas([devolvida], usuario('Desenvolvedor'))[0].podeMover, false)
  assert.equal(criarTarefas([devolvida], usuario('Desenvolvedor', 90))[0].podeMover, true)
  assert.equal(criarTarefas([devolvida], usuario('Tech Lead'))[0].podeMover, false)
})
