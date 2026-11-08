export type SecaoPrincipal = 'inicio' | 'atividades' | 'usuarios' | 'modelos' | 'tarefas' | 'relatorios'

export const secoes = {
  inicio: 'Visão geral',
  atividades: 'Cadastro de Atividades',
  usuarios: 'Cadastro de Usuários',
  modelos: 'Cadastro de Modelos de Impressões',
  tarefas: 'Visualização de Tarefas',
  relatorios: 'Relatório de Execuções',
} satisfies Record<SecaoPrincipal, string>

export const projetoDemonstracao = {
  nome: 'JustDoTheWork Web',
  totalCasos: 28,
  concluidos: 18,
  emExecucao: 2,
  pausados: 2,
  pendentes: 6,
  semana: [
    { dia: 'Seg', nome: 'Segunda-feira', casos: 2 },
    { dia: 'Ter', nome: 'Terça-feira', casos: 4 },
    { dia: 'Qua', nome: 'Quarta-feira', casos: 3 },
    { dia: 'Qui', nome: 'Quinta-feira', casos: 5 },
    { dia: 'Sex', nome: 'Sexta-feira', casos: 4 },
  ],
}

