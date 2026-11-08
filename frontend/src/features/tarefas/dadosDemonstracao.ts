import type { CategoriaTarefa, StatusTarefa, Tarefa } from './tipos'

export function criarTarefasDemonstracao(nomeUsuario: string): Tarefa[] {
  const dados: [string, string, string, StatusTarefa, CategoriaTarefa][] = [
    ['ATV-026', 'Preparar o cadastro de atividades', 'Organizar os campos de nome, projeto e descrição da atividade.', 'pendente', 'Cadastros'],
    ['ATV-027', 'Definir o formulário de usuários', 'Preparar a apresentação dos dados e dos perfis de acesso.', 'pendente', 'Cadastros'],
    ['ATV-028', 'Organizar os modelos de impressão', 'Reunir as informações necessárias para criar e consultar modelos.', 'pendente', 'Relatórios'],
    ['ATV-029', 'Revisar os filtros das consultas', 'Facilitar a busca de atividades por projeto e situação.', 'pendente', 'Interface'],
    ['ATV-030', 'Melhorar o retorno das validações', 'Deixar as mensagens dos formulários claras e fáceis de entender.', 'pendente', 'Interface'],
    ['ATV-031', 'Conferir a navegação no celular', 'Revisar a apresentação do menu e dos painéis em telas menores.', 'pendente', 'Navegação'],
    ['ATV-024', 'Montar o painel principal', 'Organizar o resumo do dia e os indicadores de progresso do projeto.', 'executando', 'Interface'],
    ['ATV-025', 'Organizar a navegação lateral', 'Reunir os acessos do sistema em um menu simples e consistente.', 'executando', 'Navegação'],
    ['ATV-021', 'Revisar os estados dos formulários', 'Conferir como os campos aparecem durante o preenchimento e a validação.', 'pausado', 'Cadastros'],
    ['ATV-022', 'Ajustar a apresentação dos relatórios', 'Melhorar a leitura das informações do histórico de execuções.', 'pausado', 'Relatórios'],
  ]

  return dados.map(([id, nome, descricao, status, categoria], indice) => ({
    id, nome, descricao, status, categoria, etapa: 'Desenvolvedor', responsavel: nomeUsuario,
    projeto: 'JustDoTheWork Web', dataCriacao: `2026-10-${String(10 + indice).padStart(2, '0')}`,
  }))
}
