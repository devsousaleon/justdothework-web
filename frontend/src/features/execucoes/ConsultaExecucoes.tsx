import { useCallback, useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { api, mensagemErro } from '../../lib/api'
import { useConsulta } from '../../lib/useConsulta'
import { EstadoConsulta, Paginacao } from '../../lib/EstadoConsulta'
import { etapasAtividade } from '../../lib/contratos'
import type { ImpressaoExecucoes } from '../../lib/contratos'
import { PreviaImpressao } from './PreviaImpressao'
import { alternarSelecao } from './impressao'
import { filtrosExecucoesVazios, mesmosFiltrosExecucoes, validarFiltrosExecucoes } from './filtros'
import { IconePrincipal as Icone } from '../principal/IconePrincipal'
import '../usuarios/CadastroUsuarios.css'
import '../usuarios/FichaUsuario.css'
import './ConsultaExecucoes.css'

const dataHora = (valor: string) => new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'medium' }).format(new Date(valor))

export function ConsultaExecucoes({ somenteProprias, aoGerenciarModelos }: { somenteProprias: boolean; aoGerenciarModelos: () => void }) {
  const [filtros, definirFiltros] = useState(filtrosExecucoesVazios)
  const [busca, definirBusca] = useState(filtrosExecucoesVazios)
  const [erroFiltros, definirErroFiltros] = useState('')
  const [selecionados, definirSelecionados] = useState<number[]>([])
  const [modeloId, definirModeloId] = useState('')
  const [previa, definirPrevia] = useState<ImpressaoExecucoes | null>(null)
  const [erro, definirErro] = useState('')
  const [preparando, definirPreparando] = useState(false)
  const requisicao = useRef<AbortController | null>(null)
  const consulta = useConsulta(useCallback((signal: AbortSignal) => api.historicoExecucoes(busca, signal), [busca]))
  const projetos = useConsulta(api.projetos)
  const usuarios = useConsulta(api.usuariosExecucoes)
  const modelos = useConsulta(useCallback((signal: AbortSignal) => somenteProprias ? Promise.resolve([]) : api.modelosExecucao(signal), [somenteProprias]))
  const modeloEscolhido = modeloId || (modelos.dados?.length === 1 ? String(modelos.dados[0].id) : '')
  const idsPagina = consulta.dados?.itens.map((execucao) => execucao.id) ?? []
  const todosMarcados = idsPagina.length > 0 && idsPagina.every((id) => selecionados.includes(id))
  useEffect(() => () => requisicao.current?.abort(), [])
  function selecionar(ids: number[], marcar: boolean) {
    try { definirSelecionados(alternarSelecao(selecionados, ids, marcar)); definirErro('') }
    catch (falha) { definirErro(mensagemErro(falha)) }
  }
  async function preparar() {
    if (requisicao.current) return
    if (!modelos.dados?.length) { definirErro('Nenhum modelo ativo de Histórico Execução foi encontrado. Cadastre ou ative um modelo antes de imprimir.'); return }
    if (!modeloEscolhido) { definirErro('Selecione o modelo de impressão.'); return }
    if (!selecionados.length) { definirErro('Selecione pelo menos uma execução para imprimir.'); return }
    const controle = new AbortController(); requisicao.current = controle; definirPreparando(true); definirErro('')
    try { const dados = await api.prepararImpressao(selecionados, Number(modeloEscolhido), controle.signal); if (!controle.signal.aborted) definirPrevia(dados) }
    catch (falha) { if (!controle.signal.aborted) definirErro(mensagemErro(falha)) }
    finally { if (!controle.signal.aborted) definirPreparando(false); requisicao.current = null }
  }
  function buscar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    const falha = validarFiltrosExecucoes(filtros)
    definirErroFiltros(falha)
    if (falha) return
    if (!mesmosFiltrosExecucoes(filtros, busca)) definirSelecionados([])
    definirErro('')
    definirBusca({ ...filtros, pagina: 1 })
  }
  function limparFiltros() {
    if (!mesmosFiltrosExecucoes(filtrosExecucoesVazios, busca)) definirSelecionados([])
    definirFiltros({ ...filtrosExecucoesVazios })
    definirBusca({ ...filtrosExecucoesVazios })
    definirErroFiltros(''); definirErro('')
  }
  function atualizar() { consulta.recarregar(); projetos.recarregar(); usuarios.recarregar(); if (!somenteProprias) modelos.recarregar() }
  return <section className="consulta-execucoes" aria-labelledby="titulo-consulta-execucoes">
    <header><div><span className="sobre-titulo">HISTÓRICO DE TRABALHO</span><h2 id="titulo-consulta-execucoes">{somenteProprias ? 'Minhas execuções' : 'Execuções da equipe'}</h2><p>{somenteProprias ? 'Seus períodos permanecem aqui mesmo depois que a tarefa avança para outra etapa.' : 'Acompanhe quem executou cada etapa e selecione os períodos para imprimir.'}</p></div><button type="button" disabled={consulta.carregando || preparando} onClick={atualizar}>Atualizar</button></header>
    <form className="execucoes-filtros" onSubmit={buscar} aria-label="Filtros do relatório de execuções">
      <div className="execucoes-titulo-filtros"><Icone nome="filtro" /><div><h3>Filtrar execuções</h3><p>Combine os campos para encontrar os períodos de trabalho.</p></div></div>
      <fieldset disabled={preparando}>
        <label className="usuario-campo">Projeto<select value={filtros.projetoId} disabled={projetos.carregando || Boolean(projetos.erro)} onChange={(evento) => definirFiltros({ ...filtros, projetoId: evento.target.value })}><option value="">Todos os projetos</option>{projetos.dados?.map((projeto) => <option key={projeto.id} value={projeto.id}>{projeto.nome}</option>)}</select></label>
        <label className="usuario-campo">Início da execução (a partir de)<input type="date" min="1753-01-01" max="9999-12-31" value={filtros.dataInicio} aria-invalid={Boolean(erroFiltros)} aria-describedby="execucoes-ajuda-datas" onChange={(evento) => { definirFiltros({ ...filtros, dataInicio: evento.target.value }); definirErroFiltros('') }} /></label>
        <label className="usuario-campo">Fim da execução (até)<input type="date" min="1753-01-01" max="9999-12-31" value={filtros.dataFim} aria-invalid={Boolean(erroFiltros)} aria-describedby="execucoes-ajuda-datas" onChange={(evento) => { definirFiltros({ ...filtros, dataFim: evento.target.value }); definirErroFiltros('') }} /></label>
        <label className="usuario-campo">Etapa<select value={filtros.etapa} onChange={(evento) => definirFiltros({ ...filtros, etapa: evento.target.value })}><option value="">Todas as etapas</option>{Object.entries(etapasAtividade).map(([id, nome]) => <option key={id} value={id}>{nome}</option>)}</select></label>
        <label className="usuario-campo">Usuário<select value={filtros.usuarioId} disabled={usuarios.carregando || Boolean(usuarios.erro)} onChange={(evento) => definirFiltros({ ...filtros, usuarioId: evento.target.value })}><option value="">{somenteProprias ? 'Todos os meus períodos' : 'Todos os usuários'}</option>{usuarios.dados?.map((usuario) => <option key={usuario.id} value={usuario.id}>{usuario.nome}</option>)}</select></label>
      </fieldset>
      <p id="execucoes-ajuda-datas" className="execucoes-ajuda-filtros">As datas incluem o dia inteiro. Ao informar uma data de fim, serão exibidas somente execuções encerradas.{!somenteProprias && ' Alterar os filtros da busca limpa a seleção para impressão.'}</p>
      {erroFiltros && <p className="usuario-erro-ficha" role="alert">{erroFiltros}</p>}
      <EstadoConsulta carregando={projetos.carregando || usuarios.carregando} erro={projetos.erro || usuarios.erro} tentarNovamente={() => { projetos.recarregar(); usuarios.recarregar() }} />
      <div className="execucoes-botoes-filtros"><button type="button" className="usuario-botao-secundario" disabled={preparando} onClick={limparFiltros}><Icone nome="limpar" />Limpar filtros</button><button type="submit" className="usuario-botao-primario" disabled={preparando}><Icone nome="buscar" />Buscar execuções</button></div>
    </form>
    {!somenteProprias && <><div className="execucoes-impressao"><label className="usuario-campo">Modelo de impressão<select value={modeloEscolhido} disabled={modelos.carregando || preparando} onChange={(evento) => definirModeloId(evento.target.value)}><option value="">Selecione um modelo ativo</option>{modelos.dados?.map((modelo) => <option key={modelo.id} value={modelo.id}>{modelo.descricao}</option>)}</select></label><p role="status">{selecionados.length} de 100 selecionadas</p><button type="button" className="usuario-botao-secundario" disabled={!selecionados.length || preparando} onClick={() => definirSelecionados([])}>Limpar seleção</button><button type="button" className="usuario-botao-primario" disabled={preparando || modelos.carregando || Boolean(modelos.erro)} onClick={() => { void preparar() }}>{preparando ? 'Preparando documento…' : 'Visualizar impressão'}</button></div>
      <EstadoConsulta carregando={modelos.carregando} erro={modelos.erro} tentarNovamente={modelos.recarregar} />
      {!modelos.carregando && !modelos.erro && !modelos.dados?.length && <div className="execucoes-modelo-ausente" role="status"><span>Nenhum modelo ativo de Histórico Execução foi encontrado. Cadastre ou ative um modelo antes de imprimir.</span><button type="button" className="usuario-botao-secundario" onClick={aoGerenciarModelos}>Cadastrar modelo</button></div>}
      {erro && <p className="estado-consulta" role="alert">{erro}</p>}
    </>}
    <EstadoConsulta carregando={consulta.carregando} erro={consulta.erro} tentarNovamente={consulta.recarregar} />
    {consulta.dados && <p className="execucoes-total" role="status">{consulta.dados.total} {consulta.dados.total === 1 ? 'execução encontrada' : 'execuções encontradas'}</p>}
    {consulta.dados && (consulta.dados.itens.length ? <><div className="execucoes-rolagem" role="region" aria-label="Histórico de execuções" tabIndex={0}><table><caption className="somente-leitor">Períodos de execução registrados no sistema. A seleção para impressão é mantida entre páginas.</caption><thead><tr>{!somenteProprias && <th scope="col"><input type="checkbox" aria-label="Selecionar todas as execuções desta página" checked={todosMarcados} disabled={preparando} onChange={(evento) => selecionar(idsPagina, evento.target.checked)} /></th>}<th scope="col">Atividade</th><th scope="col">Usuário</th><th scope="col">Etapa</th><th scope="col">Início</th><th scope="col">Fim</th></tr></thead><tbody>{consulta.dados.itens.map((execucao) => <tr key={execucao.id}>{!somenteProprias && <td><input type="checkbox" aria-label={`Selecionar execução ${execucao.id} da atividade ${execucao.atividade}`} checked={selecionados.includes(execucao.id)} disabled={preparando} onChange={(evento) => selecionar([execucao.id], evento.target.checked)} /></td>}<th scope="row"><small>#{execucao.atividadeId} · Execução {execucao.id}</small>{execucao.atividade}</th><td>{execucao.usuario}</td><td>{execucao.etapa === null ? 'Não registrada' : etapasAtividade[execucao.etapa]}</td><td><time dateTime={execucao.dataInicio}>{dataHora(execucao.dataInicio)}</time></td><td>{execucao.dataFim ? <time dateTime={execucao.dataFim}>{dataHora(execucao.dataFim)}</time> : <span className="execucao-em-andamento">Em execução</span>}</td></tr>)}</tbody></table></div><Paginacao pagina={busca.pagina} total={consulta.dados.total} tamanhoPagina={consulta.dados.tamanhoPagina} aoMudar={(pagina) => definirBusca({ ...busca, pagina })} /></> : <p className="execucoes-vazio">Nenhum período de execução encontrado.</p>)}
    {previa && <PreviaImpressao dados={previa} aoFechar={() => definirPrevia(null)} />}
  </section>
}
