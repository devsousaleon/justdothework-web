import { useEffect, useRef, useState } from 'react'
import { IconePrincipal as Icone } from './IconePrincipal'
import type { NomeIconePrincipal } from './IconePrincipal'
import { secoes } from './dadosDemonstracao'
import type { SecaoPrincipal } from './dadosDemonstracao'
import { GraficoProjeto } from './GraficoProjeto'
import { QuadroTarefas } from '../tarefas/QuadroTarefas'
import { CadastroAtividades } from '../atividades/CadastroAtividades'
import { CadastroUsuarios } from '../usuarios/CadastroUsuarios'
import { CadastroModelos } from '../modelos/CadastroModelos'
import { ConsultaExecucoes } from '../execucoes/ConsultaExecucoes'
import { DetalhesTarefa } from '../tarefas/DetalhesTarefa'
import { ehOperacional, podeAcessarSecao, secaoInicial } from '../../lib/perfis'
import { criarTarefas, numeroStatus } from '../tarefas/integracao'
import { aplicarOrdemTarefas, contarTarefas, moverTarefa } from '../tarefas/movimentacao'
import type { PosicaoTarefa } from '../tarefas/movimentacao'
import type { StatusTarefa } from '../tarefas/tipos'
import { api, mensagemErro } from '../../lib/api'
import type { Painel, UsuarioSessao } from '../../lib/contratos'
import { useConsulta } from '../../lib/useConsulta'
import { EstadoConsulta } from '../../lib/EstadoConsulta'
import { MenuUsuario } from './MenuUsuario'
import type { Tema } from '../../lib/tema'
import './TelaPrincipal.css'

const itensMenu: { secao: SecaoPrincipal; icone: NomeIconePrincipal; grupo: 'cadastros' | 'trabalho' }[] = [
  { secao: 'atividades', icone: 'atividades', grupo: 'cadastros' },
  { secao: 'usuarios', icone: 'usuarios', grupo: 'cadastros' },
  { secao: 'modelos', icone: 'modelos', grupo: 'cadastros' },
  { secao: 'tarefas', icone: 'tarefas', grupo: 'trabalho' },
  { secao: 'relatorios', icone: 'relatorio', grupo: 'trabalho' },
]

export function TelaPrincipal({ usuario, tema, aoAlternarTema, aoSair, aoAtualizarSessao }: { usuario: UsuarioSessao; tema: Tema; aoAlternarTema: () => void; aoSair: () => Promise<void>; aoAtualizarSessao: () => Promise<void> }) {
  const nomeUsuario = usuario.nome
  const operacional = ehOperacional(usuario)
  const [secaoSolicitada, definirSecao] = useState<SecaoPrincipal>(() => secaoInicial(usuario))
  const secao = podeAcessarSecao(usuario, secaoSolicitada) ? secaoSolicitada : secaoInicial(usuario)
  const tituloSecao = operacional && secao === 'relatorios' ? 'Minhas execuções' : secoes[secao]
  const itensVisiveis = itensMenu.filter((item) => podeAcessarSecao(usuario, item.secao))
  const [recolhido, definirRecolhido] = useState(false)
  const [idTarefa, definirIdTarefa] = useState<number | null>(null)
  const [avisoTarefa, definirAvisoTarefa] = useState('')
  const [menuMovelAberto, definirMenuMovelAberto] = useState(false)
  const painel = useConsulta(api.painel, true)
  const recarregarPainel = painel.recarregar
  const [quadro, definirQuadro] = useState<{ origem: Painel; ordem: PosicaoTarefa[] } | null>(null)
  const tarefasDoServidor = criarTarefas(painel.dados?.tarefas ?? [], usuario)
  const tarefas = quadro ? aplicarOrdemTarefas(tarefasDoServidor, quadro.ordem, quadro.origem === painel.dados) : tarefasDoServidor
  const [gravando, definirGravando] = useState(false)
  const gravacaoEmCurso = useRef(false)
  const [saindo, definirSaindo] = useState(false)
  const [erroSaida, definirErroSaida] = useState('')
  const idsProprios = new Set(painel.dados?.tarefas.filter((item) => item.usuarioResponsavelId === usuario.id).map((item) => String(item.id)))
  const tarefasProprias = tarefasDoServidor.filter((tarefa) => idsProprios.has(tarefa.id))
  const atividadesDoDia = tarefasProprias.filter((tarefa) => tarefa.status !== 'pendente')
  const contagensProprias = contarTarefas(tarefasProprias)
  const botaoMenu = useRef<HTMLButtonElement>(null)
  const primeiraOpcao = useRef<HTMLButtonElement>(null)
  const barraLateral = useRef<HTMLElement>(null)
  const tituloPagina = useRef<HTMLHeadingElement>(null)
  const primeiraRenderizacao = useRef(true)
  const [dataHoje] = useState(() => new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: 'long' }).format(new Date()))
  const iconeSecao = itensMenu.find((item) => item.secao === secao)?.icone ?? 'visao-geral'

  useEffect(() => {
    document.title = `${tituloSecao} | JustDoTheWork`
    if (primeiraRenderizacao.current) {
      primeiraRenderizacao.current = false
    } else {
      tituloPagina.current?.focus({ preventScroll: true })
    }
  }, [tituloSecao])

  useEffect(() => {
    if (secao !== 'tarefas') return
    const atualizar = () => { if (document.visibilityState === 'visible' && !gravacaoEmCurso.current) recarregarPainel() }
    const intervalo = window.setInterval(atualizar, 10000)
    window.addEventListener('focus', atualizar)
    return () => { window.clearInterval(intervalo); window.removeEventListener('focus', atualizar) }
  }, [secao, recarregarPainel])

  useEffect(() => {
    if (!menuMovelAberto) return
    const temporizadorFoco = window.setTimeout(() => primeiraOpcao.current?.focus({ preventScroll: true }), 0)
    const overflowAnterior = document.body.style.overflow
    document.body.style.overflow = 'hidden'

    function controlarTeclado(evento: KeyboardEvent) {
      if (evento.key === 'Escape') {
        evento.preventDefault()
        definirMenuMovelAberto(false)
        window.setTimeout(() => botaoMenu.current?.focus({ preventScroll: true }), 0)
      }
      if (evento.key === 'Tab') {
        const botoesVisiveis = Array.from(barraLateral.current?.querySelectorAll<HTMLButtonElement>('button:not([disabled])') ?? [])
          .filter((botao) => botao.offsetParent !== null)
        const primeiro = botoesVisiveis[0]
        const ultimo = botoesVisiveis[botoesVisiveis.length - 1]
        if (evento.shiftKey && document.activeElement === primeiro) {
          evento.preventDefault()
          ultimo?.focus()
        } else if (!evento.shiftKey && document.activeElement === ultimo) {
          evento.preventDefault()
          primeiro?.focus()
        }
      }
    }

    document.addEventListener('keydown', controlarTeclado)
    return () => {
      window.clearTimeout(temporizadorFoco)
      document.body.style.overflow = overflowAnterior
      document.removeEventListener('keydown', controlarTeclado)
    }
  }, [menuMovelAberto])

  useEffect(() => {
    const telaMaior = window.matchMedia('(min-width: 821px)')
    function ajustarMenu(evento: MediaQueryListEvent) {
      if (evento.matches) definirMenuMovelAberto(false)
    }
    telaMaior.addEventListener('change', ajustarMenu)
    return () => telaMaior.removeEventListener('change', ajustarMenu)
  }, [])

  function navegar(destino: SecaoPrincipal) {
    if (!podeAcessarSecao(usuario, destino)) return
    if (destino === 'inicio' || destino === 'tarefas') painel.recarregar()
    definirSecao(destino)
    definirMenuMovelAberto(false)
    if (menuMovelAberto) window.setTimeout(() => tituloPagina.current?.focus({ preventScroll: true }), 0)
  }

  function fecharMenuMovel() {
    definirMenuMovelAberto(false)
    window.setTimeout(() => botaoMenu.current?.focus({ preventScroll: true }), 0)
  }

  async function movimentarTarefa(id: string, destino: StatusTarefa, indice: number) {
    const origem = painel.dados
    const atividade = origem?.tarefas.find((item) => String(item.id) === id)
    const tarefa = tarefas.find((item) => item.id === id)
    if (!origem || !atividade || !tarefa?.podeMover || gravacaoEmCurso.current || painel.carregando) throw new Error('Aguarde a atualização do quadro e tente novamente.')
    const ordem = moverTarefa(tarefas, id, destino, indice).map(({ id, status }) => ({ id, status }))
    if (tarefa.status === destino) {
      definirQuadro({ origem, ordem })
      return
    }
    gravacaoEmCurso.current = true
    definirGravando(true)
    try {
      await api.alterarStatus(atividade, numeroStatus[destino])
      definirQuadro({ origem, ordem })
    } finally {
      gravacaoEmCurso.current = false
      definirGravando(false)
      painel.recarregar()
    }
  }

  async function sair() {
    if (saindo) return
    definirSaindo(true)
    definirErroSaida('')
    try { await aoSair() }
    catch (erro) { definirErroSaida(mensagemErro(erro)); definirSaindo(false) }
  }

  return (
    <div className={`sistema-principal ${recolhido ? 'sistema-principal--recolhido' : ''} ${menuMovelAberto ? 'sistema-principal--menu-aberto' : ''}`}>
      <a className="pular-conteudo" href="#conteudo-principal">Ir para o conteúdo</a>
      <button className="fundo-menu-movel" type="button" aria-label="Fechar menu lateral" onClick={fecharMenuMovel} tabIndex={menuMovelAberto ? 0 : -1} />

      <aside ref={barraLateral} className="barra-lateral" id="menu-principal" aria-label="Menu principal">
        <div className="lateral-topo">
          <button type="button" className="marca-sistema" onClick={() => navegar(secaoInicial(usuario))} aria-label="Meu espaço de trabalho" title="Meu espaço de trabalho"><span className="simbolo-sistema"><Icone nome="marca" /></span><span className="texto-marca">Meu espaço<span>de trabalho</span></span></button>
          <button type="button" className="botao-fechar-movel" aria-label="Fechar navegação" onClick={fecharMenuMovel}><Icone nome="fechar" /></button>
        </div>

        <nav className="navegacao-sistema" aria-label="Navegação do sistema">
          {podeAcessarSecao(usuario, 'inicio') && <button ref={primeiraOpcao} type="button" className={`item-navegacao ${secao === 'inicio' ? 'item-navegacao--ativo' : ''}`} onClick={() => navegar('inicio')} aria-current={secao === 'inicio' ? 'page' : undefined} aria-label="Visão geral" title={recolhido ? 'Visão geral' : undefined}><Icone nome="visao-geral" /><span className="texto-navegacao">Visão geral</span><span className="marcador-ativo" /></button>}

          {(['cadastros', 'trabalho'] as const).filter((grupo) => itensVisiveis.some((item) => item.grupo === grupo)).map((grupo) => <div className="grupo-navegacao" key={grupo}><span className="titulo-grupo">{grupo === 'cadastros' ? 'GERENCIAR' : 'ACOMPANHAR'}</span>{itensVisiveis.filter((item) => item.grupo === grupo).map((item) => {
            const rotulo = operacional && item.secao === 'relatorios' ? 'Minhas execuções' : secoes[item.secao]
            return <button ref={operacional && item.secao === 'tarefas' ? primeiraOpcao : undefined} type="button" key={item.secao} className={`item-navegacao ${secao === item.secao ? 'item-navegacao--ativo' : ''}`} onClick={() => navegar(item.secao)} aria-current={secao === item.secao ? 'page' : undefined} aria-label={rotulo} title={recolhido ? rotulo : undefined}><Icone nome={item.icone} /><span className="texto-navegacao">{rotulo}</span><span className="marcador-ativo" /></button>
          })}</div>)}
        </nav>

        <div className="lateral-inferior">
          <button type="button" className="botao-recolher" onClick={() => definirRecolhido(!recolhido)} aria-label={recolhido ? 'Expandir menu lateral' : 'Recolher menu lateral'} aria-expanded={!recolhido} title={recolhido ? 'Expandir menu lateral' : undefined}><Icone nome={recolhido ? 'expandir' : 'recolher'} /><span className="texto-navegacao">Recolher menu</span></button>
          <div className="usuario-lateral"><span className="avatar-sistema">{nomeUsuario.charAt(0)}<span /></span><div className="dados-usuario-lateral"><strong>{nomeUsuario}</strong><span>{usuario.tipoUsuario}</span></div><button type="button" className="botao-sair" disabled={saindo || gravando} onClick={sair} aria-label="Sair do sistema" title="Sair do sistema"><Icone nome="sair" /></button></div>
        </div>
      </aside>

      <div className="area-sistema" inert={menuMovelAberto}>
        <header className="barra-superior-sistema">
          <div className="caminho-sistema"><button ref={botaoMenu} className="botao-abrir-movel" type="button" onClick={() => definirMenuMovelAberto(true)} aria-label="Abrir menu lateral" aria-expanded={menuMovelAberto} aria-controls="menu-principal"><Icone nome="menu" /></button><Icone nome="visao-geral" /><span>Meu espaço</span><span className="separador-caminho">/</span><strong>{tituloSecao}</strong></div>
          <div className="contexto-sistema"><MenuUsuario usuario={usuario} tema={tema} aoAlternarTema={aoAlternarTema} /></div>
        </header>

        <main className="conteudo-sistema" id="conteudo-principal">
          <div className="saudacao-sistema"><div><span className="sobre-titulo">SEU TRABALHO, EM MOVIMENTO</span><h1 ref={tituloPagina} tabIndex={-1}>{secao === 'inicio' ? <>Bem-vindo, <span>{nomeUsuario}</span><span className="ponto-saudacao">.</span></> : tituloSecao}</h1><p>{secao === 'inicio' ? 'Um novo dia para organizar, executar e fazer acontecer.' : 'Seu espaço para manter tudo organizado.'}</p></div><span className="data-sistema"><Icone nome="calendario" />{dataHoje}</span></div>

          {erroSaida && <p className="estado-consulta estado-consulta--erro" role="alert">{erroSaida}</p>}
          {(secao === 'inicio' || secao === 'tarefas') && <EstadoConsulta carregando={painel.carregando} erro={painel.erro} tentarNovamente={painel.recarregar} />}
          {secao === 'inicio' && painel.dados ? <div className="grade-resumos">
            <section className="painel-resumo painel-pendencias" aria-labelledby="titulo-pendencias">
              <div className="titulo-painel"><div><span className="sobre-titulo">MERECE SUA ATENÇÃO</span><h2 id="titulo-pendencias">Pendências do dia<span className="contador-pendencias">{atividadesDoDia.length}</span></h2></div><span className="icone-painel"><Icone nome="pendente" /></span></div>
              <p className="descricao-painel">O que já começou e precisa do seu próximo passo.</p>
              <div className="resumo-pendencias"><span><i className="ponto-situacao ponto-situacao--execucao" /><strong>{contagensProprias.executando}</strong>em execução</span><span><i className="ponto-situacao ponto-situacao--pausado" /><strong>{contagensProprias.pausado}</strong>pausadas</span></div>
              <ul className="lista-pendencias">{atividadesDoDia.slice(0, 4).map((atividade) => <li key={atividade.id} className={`pendencia pendencia--${atividade.status}`}><span className="icone-pendencia"><Icone nome={atividade.status === 'executando' ? 'execucao' : 'pausa'} /></span><div><h3>{atividade.nome}</h3><div className="detalhes-pendencia"><span className="codigo-pendencia">{atividade.id}</span><span className={`etiqueta-status etiqueta-status--${atividade.status}`}><i />{atividade.status === 'executando' ? 'Em execução' : 'Pausada'}</span></div></div></li>)}</ul>
              {atividadesDoDia.length > 4 && <p className="resumo-excedentes">Mais {atividadesDoDia.length - 4} {atividadesDoDia.length === 5 ? 'atividade' : 'atividades'} no quadro.</p>}
              {atividadesDoDia.length === 0 && <p className="estado-consulta">Você não tem atividades em execução ou pausadas.</p>}
              <button type="button" className="ver-tarefas" onClick={() => navegar('tarefas')}>Visualizar todas as tarefas<Icone nome="seta" /></button>
            </section>

            <GraficoProjeto nomeUsuario={nomeUsuario} projeto={painel.dados.projeto} />
          </div> : secao === 'tarefas' && painel.dados ? <>
            {avisoTarefa && <p className="estado-consulta" role="status">{avisoTarefa}</p>}
            <QuadroTarefas tarefas={tarefas.map((tarefa) => ({ ...tarefa, podeMover: tarefa.podeMover && !gravando && !painel.carregando && !painel.erro }))} nomeUsuario={nomeUsuario} nomeProjeto="Atividades dos seus projetos" aoMover={movimentarTarefa} aoAbrir={(id) => { definirAvisoTarefa(''); definirIdTarefa(id) }} />
          </> : secao === 'atividades' ? <CadastroAtividades usuario={usuario} /> : secao === 'usuarios' ? <CadastroUsuarios usuarioAtual={usuario} aoAtualizarSessao={aoAtualizarSessao} /> : secao === 'modelos' ? <CadastroModelos /> : secao === 'relatorios' ? <ConsultaExecucoes somenteProprias={operacional} aoGerenciarModelos={() => navegar('modelos')} /> : secao !== 'inicio' && secao !== 'tarefas' ? <section className="area-reservada" aria-labelledby="titulo-area-reservada"><span className="area-reservada-icone"><Icone nome={iconeSecao} /></span><span className="sobre-titulo">ESPAÇO RESERVADO</span><h2 id="titulo-area-reservada">{secoes[secao]}</h2><p>Esta área receberá sua própria tela nas próximas etapas.</p><button type="button" className="voltar-visao-geral" onClick={() => navegar('inicio')}>Voltar à visão geral<Icone nome="seta" /></button></section> : null}

          {idTarefa !== null && secao === 'tarefas' && <DetalhesTarefa id={idTarefa} usuario={usuario} aoFechar={() => definirIdTarefa(null)} aoAtualizar={painel.recarregar} aoConcluir={(mensagem) => { definirIdTarefa(null); definirAvisoTarefa(mensagem); painel.recarregar() }} />}

          <footer className="rodape-sistema"><span><span className="ponto-rodape" />Cada coisa no seu lugar. Cada passo com um propósito.</span><span>JustDoTheWork</span></footer>
        </main>
      </div>
    </div>
  )
}
