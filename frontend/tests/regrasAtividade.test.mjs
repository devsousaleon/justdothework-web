import assert from 'node:assert/strict'
import { test } from 'node:test'
import { permissoesAtividade, validarAtividade } from '../src/features/atividades/regras.ts'

const historiador = { id: 101, nome: 'Historiador', tipoUsuario: 'Historiador', tipoUsuarioId: 11, ehTechLead: false }
const atividade = { id: 8, nome: 'Atividade', status: 2, etapa: 1, usuarioResponsavelId: 101, temExecucoes: false }

test('gravar inclusão e edição exige apenas nome e projeto; avançar exige descrição', () => {
  assert.equal(validarAtividade('', '7').campo, 'nome')
  assert.equal(validarAtividade('  ', '7').campo, 'nome')
  assert.equal(validarAtividade('Nome', '').campo, 'projeto')
  assert.equal(validarAtividade('Nome', '0').campo, 'projeto')
  assert.equal(validarAtividade('Nome', 'abc').campo, 'projeto')
  assert.equal(validarAtividade('Nome', '1.5').campo, 'projeto')
  assert.equal(validarAtividade('Nome', '7'), null)
  assert.equal(validarAtividade('Nome', '7', true, false).campo, 'descricao')
  assert.equal(validarAtividade('Nome', '7', true, true), null)
})

test('qualquer perfil edita atividades abertas independentemente da etapa e do responsável', () => {
  for (const tipoUsuario of ['Historiador', 'Desenvolvedor', 'QA Tester', 'Tech Lead']) {
    const usuario = { ...historiador, tipoUsuario, ehTechLead: tipoUsuario === 'Tech Lead' }
    for (const etapa of [1, 2, 3]) {
      for (const usuarioResponsavelId of [historiador.id, 999, null]) {
        for (const status of [1, 2, 3, 4, 5, 6]) {
          assert.equal(permissoesAtividade({ ...atividade, etapa, usuarioResponsavelId, status }, usuario).editar, status <= 4)
        }
      }
    }
  }
})

test('liberar edição não permite ao historiador avançar atividades de outro responsável ou etapa', () => {
  assert.equal(permissoesAtividade(atividade, historiador).avancar, true)
  assert.equal(permissoesAtividade({ ...atividade, usuarioResponsavelId: 999 }, historiador).avancar, false)
  assert.equal(permissoesAtividade({ ...atividade, etapa: 2 }, historiador).avancar, false)
  assert.equal(permissoesAtividade({ ...atividade, status: 6 }, historiador).avancar, false)
})

test('excluir permite apenas Pendente ou Análise e bloqueia qualquer execução anterior', () => {
  for (const status of [1, 2]) assert.equal(permissoesAtividade({ ...atividade, status }, historiador).excluir, true)
  for (const status of [3, 4, 5, 6]) assert.equal(permissoesAtividade({ ...atividade, status }, historiador).excluir, false)
  assert.equal(permissoesAtividade({ ...atividade, temExecucoes: true }, historiador).excluir, false)
})

test('Tech Lead edita, cancela e exclui conforme validações, sem avançar nem devolver etapas', () => {
  const lead = { ...historiador, id: 404, tipoUsuario: 'Tech Lead', ehTechLead: true }
  const permissoes = permissoesAtividade({ ...atividade, usuarioResponsavelId: null }, lead)
  assert.equal(permissoes.vincular, true)
  assert.equal(permissoes.editar, true)
  assert.equal(permissoes.avancar, false)
  assert.equal(permissoes.cancelar, true)
  assert.equal(permissoesAtividade({ ...atividade, etapa: 3, status: 3, usuarioResponsavelId: 404 }, lead).avancar, false)
  assert.equal(permissoesAtividade({ ...atividade, etapa: 3, status: 3, usuarioResponsavelId: 404 }, lead).devolver, false)
  assert.equal(permissoes.excluir, true)
  assert.equal(permissoesAtividade({ ...atividade, status: 5 }, lead).editar, false)
  assert.equal(permissoesAtividade({ ...atividade, status: 6 }, lead).editar, false)
  assert.equal(permissoesAtividade({ ...atividade, status: 6 }, lead).avancar, false)
  assert.equal(permissoesAtividade({ ...atividade, temExecucoes: true }, lead).excluir, false)
  assert.equal(permissoesAtividade({ ...atividade, status: 6, usuarioResponsavelId: null }, lead).vincular, false)
})

test('devolução ao desenvolvedor pertence ao tester responsável na etapa de testes', () => {
  const tester = { ...historiador, id: 303, tipoUsuario: 'QA Tester' }
  assert.equal(permissoesAtividade({ ...atividade, etapa: 3, status: 3, usuarioResponsavelId: 303 }, tester).devolver, true)
  assert.equal(permissoesAtividade({ ...atividade, etapa: 3, usuarioResponsavelId: 303 }, tester).avancar, false)
  assert.equal(permissoesAtividade({ ...atividade, etapa: 2, usuarioResponsavelId: 303 }, tester).devolver, false)
  assert.equal(permissoesAtividade({ ...atividade, etapa: 3, usuarioResponsavelId: 101 }, tester).devolver, false)
})
