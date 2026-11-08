import { useCallback, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { IconePrincipal as Icone } from '../principal/IconePrincipal'
import { api } from '../../lib/api'
import { statusAtividade } from '../../lib/contratos'
import type { UsuarioSessao } from '../../lib/contratos'
import { useConsulta } from '../../lib/useConsulta'
import { EstadoConsulta, Paginacao } from '../../lib/EstadoConsulta'

interface FiltrosAtividades { inicio: string; fim: string; nome: string; status: string; projeto: string }
const filtrosVazios: FiltrosAtividades = { inicio: '', fim: '', nome: '', status: '', projeto: '' }
import { FichaAtividade } from './FichaAtividade'
import { usePainelDeslizante } from '../../lib/usePainelDeslizante'
import './CadastroAtividades.css'

function StatusAtividade({ status }: { status: number }) {
  const classe = ({ 1: 'analise', 2: 'pendente', 3: 'executando', 4: 'pausado', 5: 'cancelado', 6: 'finalizado' } as Record<number, string>)[status] ?? 'pendente'
  return <span className={`atividade-status atividade-status--${classe}`}><i />{statusAtividade[status] ?? 'Não informado'}</span>
}

export function CadastroAtividades({ usuario }: { usuario: UsuarioSessao }) {
  const [mensagem, definirMensagem] = useState('')
  const [abertura, definirAbertura] = useState(0)
  const [pagina, definirPagina] = useState(1)
  const [campos, definirCampos] = useState<FiltrosAtividades>(filtrosVazios)
  const [filtros, definirFiltros] = useState<FiltrosAtividades>(filtrosVazios)
  const [erro, definirErro] = useState(false)
  const [idSelecionado, definirIdSelecionado] = useState<number | null>(null)
  const [detalhesAbertos, definirDetalhesAbertos] = useState(false)
  const [modoInclusao, definirModoInclusao] = useState(false)
  const [numeroInclusao, definirNumeroInclusao] = useState(0)
  const dataInicial = useRef<HTMLInputElement>(null)
  const consulta = useConsulta(useCallback((signal: AbortSignal) => api.atividades({
    nome: filtros.nome, status: filtros.status, projetoId: filtros.projeto,
    dataInicioCriacao: filtros.inicio, dataFimCriacao: filtros.fim, pagina, tamanhoPagina: 25,
  }, signal), [filtros, pagina]))
  const listaProjetos = useConsulta(api.projetos)
  const detalhes = useConsulta(useCallback((signal: AbortSignal) => idSelecionado === null ? Promise.resolve(null) : api.atividade(idSelecionado, signal), [idSelecionado]), false, abertura)
  const resultados = consulta.dados?.itens ?? []
  const atividade = detalhes.dados
  const { altura, janela, painelConsulta, painelDetalhes, tituloDetalhes, registrarOrigem, finalizarTransicao } = usePainelDeslizante(detalhesAbertos, atividade)
  const projetos = listaProjetos.dados ?? []
  const filtrosAtivos = Object.values(filtros).filter((valor) => valor.trim()).length

  function alterarCampo<K extends keyof FiltrosAtividades>(campo: K, valor: FiltrosAtividades[K]) {
    definirCampos((atuais) => ({ ...atuais, [campo]: valor }))
    if (campo === 'inicio' || campo === 'fim') definirErro(false)
  }

  function buscar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    if (campos.inicio && campos.fim && campos.inicio > campos.fim) {
      definirErro(true)
      dataInicial.current?.focus()
      return
    }
    definirErro(false)
    definirPagina(1)
    definirFiltros({ ...campos })
  }

  function limpar() {
    definirCampos(filtrosVazios)
    definirPagina(1)
    definirFiltros({ ...filtrosVazios })
    definirErro(false)
  }

  function abrirAtividade(id: number, botao: HTMLButtonElement) {
    registrarOrigem(botao)
    definirAbertura((valor) => valor + 1)
    definirModoInclusao(false)
    definirIdSelecionado(id)
    definirDetalhesAbertos(true)
  }

  function incluirAtividade(botao: HTMLButtonElement) {
    registrarOrigem(botao)
    definirModoInclusao(true)
    definirNumeroInclusao((numero) => numero + 1)
    definirDetalhesAbertos(true)
  }

  return (
    <div className={`cadastro-atividades ${detalhesAbertos ? 'cadastro-atividades--detalhes' : ''}`}>
      <div className="atividades-etapas" aria-label="Etapas da consulta">
        <span className={!detalhesAbertos ? 'atividade-etapa--atual' : ''} aria-current={!detalhesAbertos ? 'step' : undefined}><i>01</i>Consultar atividades</span>
        <Icone nome="seta" />
        <span className={detalhesAbertos ? 'atividade-etapa--atual' : ''} aria-current={detalhesAbertos ? 'step' : undefined}><i>02</i>{modoInclusao ? 'Incluir atividade' : 'Detalhes da atividade'}</span>
      </div>

      {mensagem && <div className="atividade-notificacao-sucesso" role="status"><Icone nome="concluido" /><p>{mensagem}</p><button type="button" aria-label="Fechar aviso de sucesso" onClick={() => definirMensagem('')}>×</button></div>}
      <div ref={janela} className="atividades-janela" style={{ height: altura }}>
        <div className="atividades-trilho" onTransitionEnd={finalizarTransicao}>
          <section ref={painelConsulta} className="atividades-consulta" aria-label="Consulta de atividades" aria-hidden={detalhesAbertos} inert={detalhesAbertos}>
            <form className="atividades-filtros" onSubmit={buscar}>
              <div className="atividades-titulo-filtros"><span className="atividades-emblema"><Icone nome="filtro" /></span><div><h2>Encontre uma atividade</h2><p>Combine os filtros para localizar o que precisa.</p></div><span className="atividades-legenda-filtros">BUSCA DE ATIVIDADES</span></div>
              <div className="atividades-campos">
                <label className="atividade-campo atividade-campo--nome" htmlFor="atividade-nome">Nome da atividade<span className="atividade-campo-busca"><Icone nome="buscar" /><input id="atividade-nome" type="search" placeholder="Busque pelo nome da atividade" value={campos.nome} onChange={(evento) => alterarCampo('nome', evento.target.value)} /></span></label>
                <label className="atividade-campo" htmlFor="atividade-status">Status<select id="atividade-status" value={campos.status} onChange={(evento) => alterarCampo('status', evento.target.value)}><option value="">Todos os status</option>{Object.entries(statusAtividade).map(([valor, nome]) => <option key={valor} value={valor}>{nome}</option>)}</select></label>
                <label className="atividade-campo" htmlFor="atividade-projeto">Projeto<select id="atividade-projeto" value={campos.projeto} onChange={(evento) => alterarCampo('projeto', evento.target.value)}><option value="">Todos os projetos</option>{projetos.map((projeto) => <option key={projeto.id} value={projeto.id}>{projeto.nome}</option>)}</select></label>
                <fieldset className="atividade-periodo"><legend>Data de criação</legend><div><label className="atividade-campo" htmlFor="atividade-inicio">De<input ref={dataInicial} id="atividade-inicio" type="date" value={campos.inicio} aria-invalid={erro} aria-describedby={erro ? 'atividade-erro-periodo' : undefined} onChange={(evento) => alterarCampo('inicio', evento.target.value)} /></label><span className="atividade-periodo-separador">—</span><label className="atividade-campo" htmlFor="atividade-fim">Até<input id="atividade-fim" type="date" value={campos.fim} aria-invalid={erro} aria-describedby={erro ? 'atividade-erro-periodo' : undefined} onChange={(evento) => alterarCampo('fim', evento.target.value)} /></label></div></fieldset>
                <div className="atividades-acoes-filtro"><button className="atividade-botao-buscar" type="submit"><Icone nome="buscar" />Buscar atividades</button></div>
              </div>
              {erro && <p className="atividade-erro-periodo" id="atividade-erro-periodo" role="alert">A data inicial deve ser anterior ou igual à data final.</p>}
            </form>

            <div className="atividades-listagem">
              <aside className="atividades-painel-acoes" aria-labelledby="atividades-titulo-acoes">
                <div className="atividades-painel-apresentacao">
                  <span className="sobre-titulo">GERENCIAR ATIVIDADES</span>
                  <h2 id="atividades-titulo-acoes">Ações</h2>
                  <p>Seu próximo passo começa aqui.</p>
                </div>
                <div className="atividades-botoes-acoes">
                  <button className="atividade-acao atividade-acao--incluir" type="button" disabled={!usuario.ehTechLead && usuario.tipoUsuario.toLowerCase() !== 'historiador'} onClick={(evento) => incluirAtividade(evento.currentTarget)}><Icone nome="adicionar" /><span>Nova atividade</span></button>
                  <button className="atividade-acao atividade-acao--limpar" type="button" onClick={limpar}><Icone nome="limpar" /><span>Limpar filtros</span></button>
                </div>
                <span className="atividades-acoes-legenda"><Icone nome="atividades" />Organize cada novo passo.</span>
              </aside>
              <div className="atividades-resultados">
              <div className="atividades-titulo-resultados">
                <div><span className="sobre-titulo">SUAS ATIVIDADES</span><h2>Atividades cadastradas<span>{consulta.dados?.total ?? 0}</span></h2></div>
                <p role="status">{resultados.length} de {consulta.dados?.total ?? 0} atividades encontradas{filtrosAtivos > 0 && <span> · {filtrosAtivos} {filtrosAtivos === 1 ? 'filtro aplicado' : 'filtros aplicados'}</span>}</p>
              </div>
              <EstadoConsulta carregando={listaProjetos.carregando} erro={listaProjetos.erro} tentarNovamente={listaProjetos.recarregar} />
              <EstadoConsulta carregando={consulta.carregando} erro={consulta.erro} tentarNovamente={consulta.recarregar} />
              {!consulta.carregando && !consulta.erro && (resultados.length > 0 ? <>
                <p className="atividades-ajuda-movel">Deslize a tabela para ver todas as informações.</p>
                <div className="atividades-tabela-rolagem" role="region" aria-label="Atividades encontradas" tabIndex={0}>
                  <table className="atividades-tabela">
                    <caption className="somente-leitor">Atividades encontradas na consulta. Use Abrir para consultar os detalhes.</caption>
                    <thead><tr><th scope="col">Id</th><th scope="col">Nome Atividade</th><th scope="col">Status</th><th scope="col">Projeto</th><th scope="col"><span className="somente-leitor">Ações</span></th></tr></thead>
                    <tbody>{resultados.map((tarefa) => <tr key={tarefa.id}>
                      <td className="atividade-id">{tarefa.id}</td>
                      <th scope="row">{tarefa.nome}</th>
                      <td><StatusAtividade status={tarefa.status} /></td>
                      <td><span className="atividade-projeto"><Icone nome="projeto" />{tarefa.projeto}</span></td>
                      <td><button className="atividade-botao-abrir" type="button" aria-label={`Abrir atividade ${tarefa.id}`} title={`Abrir ${tarefa.nome}`} onClick={(evento) => abrirAtividade(tarefa.id, evento.currentTarget)}><Icone nome="buscar" /><span>Abrir</span></button></td>
                    </tr>)}</tbody>
                  </table>
                </div>
              </> : <div className="atividades-vazio">
                <span><Icone nome="buscar" /></span><h3>Nenhuma atividade encontrada</h3>
                <p>Experimente outro nome ou ajuste o período, o status e o projeto.</p>
              </div>)}
              {consulta.dados && <Paginacao pagina={pagina} total={consulta.dados.total} tamanhoPagina={consulta.dados.tamanhoPagina} aoMudar={definirPagina} />}
              <div className="atividades-base-tabela"><span><Icone nome="atividades" />Abra uma atividade para consultar todos os detalhes.</span><span>Consulta ao banco</span></div>
              </div>
            </div>
          </section>

          <section ref={painelDetalhes} className="atividades-detalhes" aria-label={modoInclusao ? 'Inclusão de atividade' : 'Detalhes da atividade'} aria-hidden={!detalhesAbertos} inert={!detalhesAbertos}>
            {modoInclusao || atividade ? <FichaAtividade
              key={modoInclusao ? `nova-${numeroInclusao}` : `${atividade!.id}-${abertura}-${atividade!.revisao}`}
              atividade={modoInclusao ? null : atividade}
              projetos={projetos}
              usuario={usuario}
              tituloRef={tituloDetalhes}
              ativa={detalhesAbertos}
              aoCancelar={() => definirDetalhesAbertos(false)}
              aoRecarregar={detalhes.recarregar}
              aoConcluir={(aviso) => { definirMensagem(aviso); definirDetalhesAbertos(false); if (pagina > 1 && resultados.length === 1) definirPagina(pagina - 1); else consulta.recarregar() }}
            /> : <div className="atividade-ficha"><button type="button" className="atividade-botao-voltar" onClick={() => definirDetalhesAbertos(false)}>Voltar à consulta</button><h2 ref={tituloDetalhes} tabIndex={-1}>Detalhes da atividade</h2><EstadoConsulta carregando={detalhes.carregando} erro={detalhes.erro} tentarNovamente={detalhes.recarregar} /></div>}
          </section>
        </div>
      </div>
    </div>
  )
}
