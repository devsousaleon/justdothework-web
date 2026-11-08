import { useCallback, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { api } from '../../lib/api'
import type { FiltroModelo } from '../../lib/contratos'
import { useConsulta } from '../../lib/useConsulta'
import { usePainelDeslizante } from '../../lib/usePainelDeslizante'
import { EstadoConsulta, Paginacao } from '../../lib/EstadoConsulta'
import { IconePrincipal as Icone } from '../principal/IconePrincipal'
import { FichaModelo } from './FichaModelo'
import '../usuarios/CadastroUsuarios.css'
import './CadastroModelos.css'

const filtrosVazios: FiltroModelo = { nome: '', ativo: '', tipoModeloId: '', pagina: 1 }
type Ficha = { id: number } | { novo: number }

export function CadastroModelos() {
  const [filtros, definirFiltros] = useState(filtrosVazios)
  const [busca, definirBusca] = useState(filtrosVazios)
  const [ficha, definirFicha] = useState<Ficha | null>(null)
  const [aberto, definirAberto] = useState(false)
  const [mensagem, definirMensagem] = useState('')
  const sequencia = useRef(0)
  const consulta = useConsulta(useCallback((signal: AbortSignal) => api.modelos(busca, signal), [busca]))
  const tipos = useConsulta(api.tiposModelo)
  const campos = useConsulta(api.camposModelo)
  const detalhes = useConsulta(useCallback((signal: AbortSignal) => ficha && 'id' in ficha ? api.modelo(ficha.id, signal) : Promise.resolve(null), [ficha]))
  const { altura, janela, painelConsulta, painelDetalhes, tituloDetalhes, registrarOrigem, finalizarTransicao } = usePainelDeslizante(aberto, detalhes.dados)
  const inclusao = Boolean(ficha && 'novo' in ficha)
  function buscar(evento: FormEvent) { evento.preventDefault(); definirBusca({ ...filtros, nome: filtros.nome.trim(), pagina: 1 }) }
  function abrir(botao: HTMLButtonElement, id?: number) { registrarOrigem(botao); definirFicha(id === undefined ? { novo: ++sequencia.current } : { id }); definirAberto(true) }
  const resultados = consulta.dados?.itens ?? []
  return <div className={`cadastro-usuarios cadastro-modelos ${aberto ? 'cadastro-usuarios--aberto' : ''}`}>
    <div className="usuarios-etapas" aria-label="Etapas do cadastro de modelos"><span className={!aberto ? 'usuario-etapa--atual' : ''} aria-current={!aberto ? 'step' : undefined}><i>01</i>Consultar modelos</span><Icone nome="seta" /><span className={aberto ? 'usuario-etapa--atual' : ''} aria-current={aberto ? 'step' : undefined}><i>02</i>{inclusao ? 'Incluir modelo' : 'Dados do modelo'}</span></div>
    {mensagem && <div className="usuario-notificacao-sucesso" role="status"><Icone nome="concluido" /><p>{mensagem}</p><button type="button" aria-label="Fechar aviso" onClick={() => definirMensagem('')}>×</button></div>}
    <div ref={janela} className="usuarios-janela" style={{ height: altura }}><div className="usuarios-trilho" onTransitionEnd={finalizarTransicao}>
      <section ref={painelConsulta} className="usuarios-consulta" aria-label="Consulta de modelos de impressão" aria-hidden={aberto} inert={aberto}>
        <form className="usuarios-filtros" onSubmit={buscar}><div className="usuarios-titulo-filtros"><span className="usuarios-emblema"><Icone nome="filtro" /></span><div><h2>Encontre um modelo</h2><p>Seus documentos, prontos para cada relatório.</p></div><span className="usuarios-legenda-filtros">MODELOS DE IMPRESSÃO</span></div>
          <div className="modelos-linha-filtro"><label className="usuario-campo">Nome do modelo<span className="usuario-campo-busca"><Icone nome="buscar" /><input type="search" maxLength={50} value={filtros.nome} onChange={(evento) => definirFiltros({ ...filtros, nome: evento.target.value })} placeholder="Busque pelo nome do modelo" /></span></label><label className="usuario-campo">Ativo<select value={filtros.ativo} onChange={(evento) => definirFiltros({ ...filtros, ativo: evento.target.value })}><option value="">Todos</option><option value="true">Sim</option><option value="false">Não</option></select></label><label className="usuario-campo">Tipo<select value={filtros.tipoModeloId} disabled={tipos.carregando || Boolean(tipos.erro)} onChange={(evento) => definirFiltros({ ...filtros, tipoModeloId: evento.target.value })}><option value="">Todos os tipos</option>{tipos.dados?.map((tipo) => <option key={tipo.id} value={tipo.id}>{tipo.descricao}</option>)}</select></label><button className="usuario-botao-buscar" type="submit"><Icone nome="buscar" />Buscar modelos</button></div>
          <EstadoConsulta carregando={tipos.carregando} erro={tipos.erro} tentarNovamente={tipos.recarregar} />
        </form>
        <div className="usuarios-listagem"><aside className="usuarios-painel-acoes" aria-labelledby="modelos-acoes"><div className="usuarios-painel-apresentacao"><span className="sobre-titulo">GERENCIAR MODELOS</span><h2 id="modelos-acoes">Ações</h2><p>Personalize os documentos da sua equipe.</p></div><div className="usuarios-botoes-acoes"><button type="button" className="usuario-acao usuario-acao--incluir" onClick={(evento) => abrir(evento.currentTarget)}><Icone nome="adicionar" /><span>Novo modelo</span></button><button type="button" className="usuario-acao" onClick={() => { definirFiltros({ ...filtrosVazios }); definirBusca({ ...filtrosVazios }) }}><Icone nome="limpar" /><span>Limpar filtro</span></button></div><span className="usuarios-acoes-legenda"><Icone nome="modelos" />Uma identidade para cada relatório.</span></aside>
          <div className="usuarios-resultados"><div className="usuarios-titulo-resultados"><div><span className="sobre-titulo">SEUS DOCUMENTOS</span><h2>Modelos cadastrados<span>{consulta.dados?.total ?? 0}</span></h2></div><p role="status">Exibindo {resultados.length} de {consulta.dados?.total ?? 0} encontrados</p></div><EstadoConsulta carregando={consulta.carregando} erro={consulta.erro} tentarNovamente={consulta.recarregar} />
            {!consulta.carregando && !consulta.erro && (resultados.length ? <div className="usuarios-tabela-rolagem" role="region" aria-label="Modelos encontrados" tabIndex={0}><table className="usuarios-tabela"><caption className="somente-leitor">Modelos de impressão cadastrados. Use Abrir para editar.</caption><thead><tr><th scope="col">Id</th><th scope="col">Nome do modelo</th><th scope="col">Tipo</th><th scope="col">Ativo</th><th scope="col"><span className="somente-leitor">Ações</span></th></tr></thead><tbody>{resultados.map((modelo) => <tr key={modelo.id}><td className="usuario-logon">#{modelo.id}</td><th scope="row">{modelo.descricao}</th><td>{modelo.tipoModelo}</td><td><span className={`usuario-tipo ${modelo.ativo ? 'usuario-tipo--qa' : ''}`}><i />{modelo.ativo ? 'Sim' : 'Não'}</span></td><td><button className="usuario-botao-abrir" type="button" aria-label={`Abrir modelo ${modelo.descricao}`} onClick={(evento) => abrir(evento.currentTarget, modelo.id)}><Icone nome="buscar" />Abrir</button></td></tr>)}</tbody></table></div> : <div className="usuarios-vazio"><span><Icone nome="modelos" /></span><h3>Nenhum modelo encontrado</h3><p>Ajuste os filtros ou inclua um novo modelo no painel de ações.</p></div>)}
            {consulta.dados && <Paginacao pagina={busca.pagina} total={consulta.dados.total} tamanhoPagina={consulta.dados.tamanhoPagina} aoMudar={(pagina) => definirBusca({ ...busca, pagina })} />}<div className="usuarios-base-tabela"><span><Icone nome="modelos" />Abra um modelo para visualizar seu documento.</span><span>Consulta ao banco</span></div>
          </div>
        </div>
      </section>
      <section ref={painelDetalhes} className="usuarios-detalhes" aria-label={inclusao ? 'Inclusão de modelo' : 'Dados do modelo'} aria-hidden={!aberto} inert={!aberto}>
        {!inclusao && !detalhes.dados && <div className="usuario-ficha usuario-ficha-conteudo"><button className="usuario-botao-voltar" type="button" onClick={() => definirAberto(false)}>Voltar à consulta</button><h2 ref={tituloDetalhes} tabIndex={-1}>Dados do modelo</h2><EstadoConsulta carregando={detalhes.carregando} erro={detalhes.erro} tentarNovamente={detalhes.recarregar} /></div>}
        {ficha && (inclusao || detalhes.dados) && <FichaModelo key={'novo' in ficha ? `novo-${ficha.novo}` : `modelo-${ficha.id}`} modelo={inclusao ? null : detalhes.dados} tipos={tipos.dados ?? []} campos={campos.dados ?? []} carregando={tipos.carregando || campos.carregando} erroAuxiliar={tipos.erro || campos.erro} tentarAuxiliares={() => { tipos.recarregar(); campos.recarregar() }} ativa={aberto} tituloRef={tituloDetalhes} aoCancelar={() => { definirAberto(false) }} aoConcluir={(aviso, excluido) => { definirMensagem(aviso); definirAberto(false); if (excluido && busca.pagina > 1 && resultados.length === 1) definirBusca({ ...busca, pagina: busca.pagina - 1 }); else consulta.recarregar() }} />}
      </section>
    </div></div>
  </div>
}
