import type { AlterarDadosAtividade, Atividade, AtividadeResumo, DadosAtividade, DadosUsuario, Execucao, Pagina, Painel, Projeto, TipoUsuario, Usuario, UsuarioSelecao, UsuarioSessao, VersaoAtividade } from './contratos'
import type { CampoModelo, DadosModelo, FiltroModelo, ImpressaoExecucoes, Modelo, ModeloResumo, TipoModelo } from './contratos'
import type { FiltroExecucoes } from './contratos'

export class ErroApi extends Error {
  readonly status: number
  constructor(mensagem: string, status: number) { super(mensagem); this.status = status }
}

export function mensagemErro(erro: unknown) {
  return erro instanceof Error ? erro.message : 'Não foi possível concluir a solicitação.'
}

async function requisitar<T>(caminho: string, opcoes: RequestInit = {}): Promise<T> {
  const signalConsulta = opcoes.signal
  if ((opcoes.method ?? 'GET') === 'GET' && signalConsulta) {
    signalConsulta.throwIfAborted()
    // O cleanup imediato do React pode descartar a consulta antes de enviá-la ao servidor.
    await new Promise<void>((resolver) => setTimeout(resolver, 0))
    signalConsulta.throwIfAborted()
  }
  const headers = new Headers(opcoes.headers)
  headers.set('Accept', 'application/json')
  if (opcoes.body) headers.set('Content-Type', 'application/json')
  const prazo = AbortSignal.timeout(15000)
  const signal = signalConsulta ? AbortSignal.any([signalConsulta, prazo]) : prazo
  let resposta: Response | undefined
  let corpo: unknown
  try {
    resposta = await fetch(caminho, { ...opcoes, headers, signal, credentials: 'same-origin', cache: 'no-store' })
    if (resposta.status === 204) return undefined as T
    if (resposta.status === 401 && !caminho.includes('/autenticacao/')) window.dispatchEvent(new Event('sessao-expirada'))
    corpo = await resposta.json()
  } catch (erro) {
    if (signal.aborted && prazo.aborted && signal.reason === prazo.reason)
      throw new ErroApi('O servidor demorou para responder. Tente novamente em instantes.', 0)
    signal.throwIfAborted()
    if (!resposta) throw new ErroApi('Não foi possível acessar o servidor. Confira a conexão e tente novamente.', 0)
    if (resposta.ok) throw erro
  }
  if (!resposta.ok) {
    const problema = corpo as { detail?: string; title?: string } | null | undefined
    const mensagens: Record<number, string> = {
      400: 'Verifique os campos informados e tente novamente.', 401: 'Sua sessão expirou. Entre novamente.',
      403: 'Seu perfil não possui permissão para esta operação.', 404: 'O registro não foi encontrado ou não está mais disponível.',
      409: 'O registro foi alterado por outra pessoa. Atualize a consulta.',
      429: 'Muitas tentativas de acesso. Aguarde um minuto e tente novamente.',
      503: 'O banco de dados está indisponível. Tente novamente em instantes.',
    }
    throw new ErroApi(problema?.detail || problema?.title || mensagens[resposta.status] || 'Não foi possível concluir a solicitação.', resposta.status)
  }
  return corpo as T
}

// Obter na identidade atual também evita reutilizar o token anônimo depois de entrar.
async function gravar<T>(caminho: string, dados?: unknown, signal?: AbortSignal, metodo = 'POST'): Promise<T> {
  const { token } = await requisitar<{ token: string }>('/api/v1/antiforgery', { signal })
  return requisitar<T>(caminho, { method: metodo, headers: { 'X-CSRF-TOKEN': token },
    body: dados === undefined ? undefined : JSON.stringify(dados), signal })
}

export function parametros(filtros: Record<string, string | number | undefined>) {
  const busca = new URLSearchParams()
  for (const [chave, valor] of Object.entries(filtros)) if (valor !== undefined && String(valor).trim()) busca.set(chave, String(valor).trim())
  return busca.toString()
}

export const api = {
  entrar: (logon: string, senha: string, signal?: AbortSignal) => gravar<UsuarioSessao>('/api/v1/autenticacao/entrar', { logon: logon.trim(), senha }, signal),
  sessao: (signal?: AbortSignal) => requisitar<UsuarioSessao>('/api/v1/autenticacao/sessao', { signal }),
  sair: async () => {
    try { await gravar<void>('/api/v1/autenticacao/sair') }
    catch (erro) { if (!(erro instanceof ErroApi && erro.status === 401)) throw erro }
  },
  painel: (signal?: AbortSignal) => requisitar<Painel>('/api/v1/painel', { signal }),
  atividades: (filtros: Record<string, string | number>, signal?: AbortSignal) => requisitar<Pagina<AtividadeResumo>>(`/api/v1/atividades?${parametros(filtros)}`, { signal }),
  atividade: (id: number, signal?: AbortSignal) => requisitar<Atividade>(`/api/v1/atividades/${id}`, { signal }),
  incluirAtividade: (dados: DadosAtividade & { usuarioResponsavelId?: number }) => gravar<{ id: number }>('/api/v1/atividades', dados),
  editarAtividade: (id: number, dados: AlterarDadosAtividade) => gravar<void>(`/api/v1/atividades/${id}`, dados, undefined, 'PUT'),
  excluirAtividade: (id: number, versao: VersaoAtividade) => gravar<void>(`/api/v1/atividades/${id}`, versao, undefined, 'DELETE'),
  cancelarAtividade: (id: number, versao: VersaoAtividade) => gravar<void>(`/api/v1/atividades/${id}/cancelar`, versao),
  avancarAtividade: (id: number, dados: AlterarDadosAtividade & { usuarioDestinoId?: number }) => gravar<void>(`/api/v1/atividades/${id}/avancar-etapa`, dados),
  devolverDesenvolvedor: (id: number, dados: AlterarDadosAtividade) => gravar<void>(`/api/v1/atividades/${id}/devolver-desenvolvedor`, dados),
  vincularResponsavel: (id: number, versao: VersaoAtividade, usuarioResponsavelId: number) => gravar<void>(`/api/v1/atividades/${id}/responsavel`, { ...versao, usuarioResponsavelId }),
  responsaveis: (tipo: string, signal?: AbortSignal) => requisitar<UsuarioSelecao[]>(`/api/v1/usuarios/selecao?${parametros({ tipo })}`, { signal }),
  execucoes: (atividadeId: number, pagina: number, signal?: AbortSignal) => requisitar<Pagina<Execucao>>(`/api/v1/execucoes?${parametros({ atividadeId, pagina, tamanhoPagina: 25 })}`, { signal }),
  historicoExecucoes: (filtros: FiltroExecucoes, signal?: AbortSignal) => requisitar<Pagina<Execucao>>(`/api/v1/execucoes?${parametros({ ...filtros, tamanhoPagina: 25 })}`, { signal }),
  usuariosExecucoes: (signal?: AbortSignal) => requisitar<UsuarioSelecao[]>('/api/v1/execucoes/usuarios', { signal }),
  usuarios: (nome: string, pagina: number, signal?: AbortSignal) => requisitar<Pagina<Usuario>>(`/api/v1/usuarios?${parametros({ nome, pagina, tamanhoPagina: 25 })}`, { signal }),
  usuario: (id: number, signal?: AbortSignal) => requisitar<Usuario>(`/api/v1/usuarios/${id}`, { signal }),
  incluirUsuario: (dados: DadosUsuario & { senha: string }) => gravar<{ id: number }>('/api/v1/usuarios', dados),
  editarUsuario: (id: number, dados: DadosUsuario) => gravar<void>(`/api/v1/usuarios/${id}`, dados, undefined, 'PUT'),
  excluirUsuario: (id: number) => gravar<void>(`/api/v1/usuarios/${id}`, undefined, undefined, 'DELETE'),
  tiposUsuario: (signal?: AbortSignal) => requisitar<TipoUsuario[]>('/api/v1/tipos-usuario', { signal }),
  modelos: (filtros: FiltroModelo, signal?: AbortSignal) => requisitar<Pagina<ModeloResumo>>(`/api/v1/modelos-impressao?${parametros({ ...filtros, tamanhoPagina: 25 })}`, { signal }),
  modelo: (id: number, signal?: AbortSignal) => requisitar<Modelo>(`/api/v1/modelos-impressao/${id}`, { signal }),
  tiposModelo: (signal?: AbortSignal) => requisitar<TipoModelo[]>('/api/v1/modelos-impressao/tipos', { signal }),
  camposModelo: (signal?: AbortSignal) => requisitar<CampoModelo[]>('/api/v1/modelos-impressao/campos', { signal }),
  incluirModelo: (dados: DadosModelo) => gravar<{ id: number }>('/api/v1/modelos-impressao', dados),
  editarModelo: (id: number, dados: DadosModelo & { revisao: string }) => gravar<void>(`/api/v1/modelos-impressao/${id}`, dados, undefined, 'PUT'),
  excluirModelo: (id: number, revisao: string) => gravar<void>(`/api/v1/modelos-impressao/${id}`, { revisao }, undefined, 'DELETE'),
  modelosExecucao: (signal?: AbortSignal) => requisitar<ModeloResumo[]>('/api/v1/relatorios/execucoes/modelos', { signal }),
  prepararImpressao: (execucaoIds: number[], modeloId: number, signal?: AbortSignal) => gravar<ImpressaoExecucoes>('/api/v1/relatorios/execucoes/impressao', { execucaoIds, modeloId }, signal),
  projetos: async (signal?: AbortSignal) => {
    const projetos: Projeto[] = []
    let pagina = 1
    while (true) {
      const resultado = await requisitar<Pagina<Projeto>>(`/api/v1/projetos?pagina=${pagina}&tamanhoPagina=100`, { signal })
      projetos.push(...resultado.itens)
      if (pagina * resultado.tamanhoPagina >= resultado.total) return projetos
      pagina++
    }
  },
  alterarStatus: (atividade: AtividadeResumo, novoStatus: number) => gravar<void>(`/api/v1/atividades/${atividade.id}/status`, {
    statusAtual: atividade.status, etapaAtual: atividade.etapa, usuarioResponsavelAtualId: atividade.usuarioResponsavelId, novoStatus,
  }),
}

export function consultarStatusApi(signal: AbortSignal): Promise<{ nome: string; status: string }> {
  return requisitar('/api/status', { signal })
}
