export interface UsuarioSessao { id: number; nome: string; tipoUsuarioId: number; tipoUsuario: string; ehTechLead: boolean }
export interface Usuario { id: number; nome: string; logon: string; tipoUsuarioId: number; tipoUsuario: string }
export interface DadosUsuario { nome: string; logon: string; tipoUsuarioId: number; senha?: string }
export interface TipoUsuario { id: number; tipo: string }
export interface Projeto { id: number; nome: string }
export interface Pagina<T> { itens: T[]; total: number; pagina: number; tamanhoPagina: number }
export interface AtividadeResumo {
  id: number; nome: string; status: number; projetoId: number | null; projeto: string
  dataCriacao: string; etapa: number; usuarioResponsavelId: number | null; responsavel: string
  retornoExclusivo: boolean
}
export interface Atividade extends AtividadeResumo {
  descricao: string | null; descricaoHtml: string | null; descricaoValida: boolean; dataFinalizacao: string | null
  temExecucoes: boolean; revisao: string; ultimoDesenvolvedorId: number | null
}
export interface UsuarioSelecao { id: number; nome: string }
export interface VersaoAtividade { statusAtual: number; etapaAtual: number; usuarioResponsavelAtualId: number | null; revisao?: string }
export interface DadosAtividade { nome: string; projetoId: number; descricao?: string | null; descricaoHtml?: string }
export interface AlterarDadosAtividade extends DadosAtividade { versao: VersaoAtividade; preservarDescricao?: boolean }
export interface Execucao { id: number; atividadeId: number; atividade: string; dataInicio: string; dataFim: string | null; usuarioId: number | null; usuario: string; etapa: number | null }
export interface FiltroExecucoes { projetoId: string; dataInicio: string; dataFim: string; etapa: string; usuarioId: string; pagina: number }
export interface ProjetoPainel { id: number | null; nome: string; situacoes: { status: number; quantidade: number }[] }
export interface Painel { tarefas: AtividadeResumo[]; projeto: ProjetoPainel | null }
export interface TipoModelo { id: number; descricao: string }
export interface CampoModelo { nome: string; grupo: string; rotulo: string }
export interface ModeloResumo { id: number; descricao: string; tipoModeloId: number; tipoModelo: string; ativo: boolean }
export interface PaginaModelo { larguraMm: number; alturaMm: number; margemSuperiorMm: number; margemDireitaMm: number; margemInferiorMm: number; margemEsquerdaMm: number }
export interface DocumentoModelo { html: string; cabecalho: string; rodape: string; pagina: PaginaModelo }
export interface Modelo extends ModeloResumo { texto: string | null; revisao: string; documento: DocumentoModelo | null; documentoValido: boolean }
export interface DadosModelo { descricao: string; tipoModeloId: number; ativo: boolean; texto?: string | null; textoHtml?: string }
export interface FiltroModelo { nome: string; ativo: string; tipoModeloId: string; pagina: number }
export interface ImpressaoExecucoes { nomeModelo: string; pagina: PaginaModelo; registros: DocumentoModelo[] }
export const statusAtividade: Record<number, string> = { 1: 'Análise', 2: 'Pendente', 3: 'Executando', 4: 'Pausado', 5: 'Cancelado', 6: 'Finalizado' }
export const etapasAtividade: Record<number, string> = { 1: 'Historiador', 2: 'Desenvolvedor', 3: 'QA Tester', 4: 'Finalizada' }
