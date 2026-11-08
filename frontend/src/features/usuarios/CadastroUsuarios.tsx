import { useCallback, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { usePainelDeslizante } from '../../lib/usePainelDeslizante'
import { IconePrincipal as Icone } from '../principal/IconePrincipal'
import { api } from '../../lib/api'
import { useConsulta } from '../../lib/useConsulta'
import { EstadoConsulta, Paginacao } from '../../lib/EstadoConsulta'
import type { Usuario, UsuarioSessao } from '../../lib/contratos'
import { FichaUsuario } from './FichaUsuario'
import './CadastroUsuarios.css'

type FichaUsuario = { modo: 'visualizacao'; id: number } | { modo: 'inclusao'; numero: number }
const classesTipo: Record<string, string> = {
  Historiador: 'historiador', Desenvolvedor: 'desenvolvedor', 'QA Tester': 'qa', 'Tech Lead': 'tech-lead',
}

function TipoUsuarioEtiqueta({ tipo }: { tipo: string }) {
  return <span className={`usuario-tipo usuario-tipo--${classesTipo[tipo] ?? 'historiador'}`}><i />{tipo}</span>
}

function iniciais(nome: string) {
  return nome === 'ADMIN' ? 'A' : nome.split(' ').map((parte) => parte.charAt(0)).slice(0, 2).join('')
}

export function CadastroUsuarios({ usuarioAtual, aoAtualizarSessao }: { usuarioAtual: UsuarioSessao; aoAtualizarSessao: () => Promise<void> }) {
  const [mensagem, definirMensagem] = useState('')
  const [nomeFiltro, definirNomeFiltro] = useState('')
  const [busca, definirBusca] = useState({ nome: '', pagina: 1 })
  const nomeAplicado = busca.nome
  const [ficha, definirFicha] = useState<FichaUsuario | null>(null)
  const [aberto, definirAberto] = useState(false)
  const sequenciaInclusao = useRef(0)
  const consulta = useConsulta(useCallback((signal: AbortSignal) => api.usuarios(busca.nome, busca.pagina, signal), [busca]))
  const tipos = useConsulta(api.tiposUsuario)
  const detalhes = useConsulta(useCallback((signal: AbortSignal) => ficha?.modo === 'visualizacao' ? api.usuario(ficha.id, signal) : Promise.resolve(null), [ficha]))
  const fichaExibida = ficha?.modo === 'inclusao' ? ficha : detalhes.dados ? { modo: 'visualizacao' as const, usuario: detalhes.dados } : null
  const resultados = consulta.dados?.itens ?? []
  const { altura, janela, painelConsulta, painelDetalhes, tituloDetalhes, registrarOrigem, finalizarTransicao } = usePainelDeslizante(aberto, detalhes.dados)
  const inclusao = ficha?.modo === 'inclusao'

  function buscar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    definirBusca({ nome: nomeFiltro.trim(), pagina: 1 })
  }

  function limparFiltro() {
    definirNomeFiltro('')
    definirBusca({ nome: '', pagina: 1 })
  }

  function abrirUsuario(usuario: Usuario, botao: HTMLButtonElement) {
    registrarOrigem(botao)
    definirFicha({ modo: 'visualizacao', id: usuario.id })
    definirAberto(true)
  }

  function incluirUsuario(botao: HTMLButtonElement) {
    registrarOrigem(botao)
    sequenciaInclusao.current += 1
    definirFicha({ modo: 'inclusao', numero: sequenciaInclusao.current })
    definirAberto(true)
  }

  return (
    <div className={`cadastro-usuarios ${aberto ? 'cadastro-usuarios--aberto' : ''}`}>
      <div className="usuarios-etapas" aria-label="Etapas do cadastro de usuários">
        <span className={!aberto ? 'usuario-etapa--atual' : ''} aria-current={!aberto ? 'step' : undefined}><i>01</i>Consultar usuários</span>
        <Icone nome="seta" />
        <span className={aberto ? 'usuario-etapa--atual' : ''} aria-current={aberto ? 'step' : undefined}><i>02</i>{inclusao ? 'Incluir usuário' : 'Detalhes do usuário'}</span>
      </div>

      {mensagem && <div className="usuario-notificacao-sucesso" role="status"><Icone nome="concluido" /><p>{mensagem}</p><button type="button" aria-label="Fechar aviso de sucesso" onClick={() => definirMensagem('')}>×</button></div>}
      <div ref={janela} className="usuarios-janela" style={{ height: altura }}>
        <div className="usuarios-trilho" onTransitionEnd={finalizarTransicao}>
          <section ref={painelConsulta} className="usuarios-consulta" aria-label="Consulta de usuários" aria-hidden={aberto} inert={aberto}>
            <form className="usuarios-filtros" onSubmit={buscar}>
              <div className="usuarios-titulo-filtros">
                <span className="usuarios-emblema"><Icone nome="filtro" /></span>
                <div><h2>Encontre um usuário</h2><p>Busque pelo nome para consultar um cadastro.</p></div>
                <span className="usuarios-legenda-filtros">BUSCA DE USUÁRIOS</span>
              </div>
              <div className="usuarios-linha-filtro">
                <label className="usuario-campo" htmlFor="usuario-filtro-nome">
                  Nome do usuário
                  <span className="usuario-campo-busca"><Icone nome="buscar" /><input id="usuario-filtro-nome" type="search" placeholder="Busque pelo nome do usuário" value={nomeFiltro} onChange={(evento) => definirNomeFiltro(evento.target.value)} /></span>
                </label>
                <button className="usuario-botao-buscar" type="submit"><Icone nome="buscar" />Buscar usuários</button>
              </div>
            </form>

            <div className="usuarios-listagem">
              <aside className="usuarios-painel-acoes" aria-labelledby="usuarios-titulo-acoes">
                <div className="usuarios-painel-apresentacao">
                  <span className="sobre-titulo">GERENCIAR USUÁRIOS</span>
                  <h2 id="usuarios-titulo-acoes">Ações</h2>
                  <p>Organize os usuários do seu espaço.</p>
                </div>
                <div className="usuarios-botoes-acoes">
                  <button className="usuario-acao usuario-acao--incluir" type="button" disabled={!usuarioAtual.ehTechLead} onClick={(evento) => incluirUsuario(evento.currentTarget)}><Icone nome="adicionar" /><span>Novo usuário</span></button>
                  <button className="usuario-acao" type="button" onClick={limparFiltro}><Icone nome="limpar" /><span>Limpar filtro</span></button>
                </div>
                <span className="usuarios-acoes-legenda"><Icone nome="usuarios" />Cada pessoa no seu papel.</span>
              </aside>

              <div className="usuarios-resultados">
                <div className="usuarios-titulo-resultados">
                  <div><span className="sobre-titulo">SEUS USUÁRIOS</span><h2>Usuários cadastrados<span>{consulta.dados?.total ?? 0}</span></h2></div>
                  <p role="status">Exibindo {resultados.length} de {consulta.dados?.total ?? 0} encontrados{nomeAplicado && <span> · Filtro aplicado</span>}</p>
                </div>
                <EstadoConsulta carregando={consulta.carregando} erro={consulta.erro} tentarNovamente={consulta.recarregar} />
                {!consulta.carregando && !consulta.erro && (resultados.length > 0 ? <>
                  <p className="usuarios-ajuda-movel">Deslize a tabela para ver todas as informações.</p>
                  <div className="usuarios-tabela-rolagem" role="region" aria-label="Usuários encontrados" tabIndex={0}>
                    <table className="usuarios-tabela">
                      <caption className="somente-leitor">Usuários encontrados. Use Abrir para visualizar o cadastro.</caption>
                      <thead><tr><th scope="col">Nome</th><th scope="col">Logon</th><th scope="col">Tipo de usuário</th><th scope="col"><span className="somente-leitor">Ações</span></th></tr></thead>
                      <tbody>{resultados.map((usuario) => <tr key={usuario.id}>
                        <th scope="row"><span className="usuario-nome-tabela"><span className="usuario-avatar" aria-hidden="true">{iniciais(usuario.nome)}</span>{usuario.nome}</span></th>
                        <td className="usuario-logon">{usuario.logon}</td>
                        <td><TipoUsuarioEtiqueta tipo={usuario.tipoUsuario} /></td>
                        <td><button className="usuario-botao-abrir" type="button" aria-label={`Abrir usuário ${usuario.nome}`} title={`Visualizar cadastro de ${usuario.nome}`} onClick={(evento) => abrirUsuario(usuario, evento.currentTarget)}><Icone nome="buscar" /><span>Abrir</span></button></td>
                      </tr>)}</tbody>
                    </table>
                  </div>
                </> : <div className="usuarios-vazio">
                  <span><Icone nome="buscar" /></span><h3>Nenhum usuário encontrado</h3>
                  <p>Experimente outro nome ou use Limpar filtro no painel de ações.</p>
                </div>)}
                {consulta.dados && <Paginacao pagina={busca.pagina} total={consulta.dados.total} tamanhoPagina={consulta.dados.tamanhoPagina} aoMudar={(pagina) => definirBusca({ ...busca, pagina })} />}
                <div className="usuarios-base-tabela"><span><Icone nome="usuarios" />Abra um usuário para visualizar seu cadastro.</span><span>Consulta ao banco</span></div>
              </div>
            </div>
          </section>

          <section ref={painelDetalhes} className="usuarios-detalhes" aria-label={inclusao ? 'Inclusão de usuário' : 'Detalhes do usuário'} aria-hidden={!aberto} inert={!aberto}>
            {ficha?.modo === 'visualizacao' && !detalhes.dados && <div className="usuario-ficha">
              <button type="button" className="usuario-botao-voltar" onClick={() => definirAberto(false)}>Voltar à consulta</button>
              <h2 ref={tituloDetalhes} tabIndex={-1}>Detalhes do usuário</h2>
              <EstadoConsulta carregando={detalhes.carregando} erro={detalhes.erro} tentarNovamente={detalhes.recarregar} />
            </div>}
            {fichaExibida && <FichaUsuario
              key={fichaExibida.modo === 'inclusao' ? `novo-${fichaExibida.numero}` : `usuario-${fichaExibida.usuario.id}`}
              usuario={fichaExibida.modo === 'visualizacao' ? fichaExibida.usuario : null}
              usuarioAtual={usuarioAtual}
              tipos={tipos.dados ?? []}
              carregandoTipos={tipos.carregando}
              erroTipos={tipos.erro}
              tentarTipos={tipos.recarregar}
              ativa={aberto}
              tituloRef={tituloDetalhes}
              aoCancelar={() => definirAberto(false)}
              aoConcluir={(aviso, excluido) => {
                definirMensagem(aviso)
                definirAberto(false)
                if (excluido && fichaExibida.modo === 'visualizacao' && fichaExibida.usuario.id === usuarioAtual.id) { void aoAtualizarSessao(); return }
                if (excluido && busca.pagina > 1 && resultados.length === 1) definirBusca({ ...busca, pagina: busca.pagina - 1 })
                else consulta.recarregar()
                if (fichaExibida.modo === 'visualizacao' && fichaExibida.usuario.id === usuarioAtual.id) void aoAtualizarSessao()
              }}
            />}
          </section>
        </div>
      </div>
    </div>
  )
}
