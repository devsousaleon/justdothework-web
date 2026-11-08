import { useEffect, useRef, useState } from 'react'
import type { CSSProperties, FormEvent } from 'react'
import { IconeAutenticacao as Icone } from './IconeAutenticacao'
import { api, ErroApi, mensagemErro } from '../../lib/api'
import type { UsuarioSessao } from '../../lib/contratos'
import './TelaLogin.css'

type Painel = 'login' | 'recuperacao'
type Notificacao = { id: number; tipo: 'erro' | 'sucesso'; titulo: string; mensagem: string }

const pontosDeLuz = [
  [8, 22, 0], [17, 72, 1.4], [23, 38, 3], [32, 13, .8],
  [39, 85, 2.4], [57, 8, 1.2], [66, 78, 3.6], [74, 26, 2],
  [82, 64, .4], [90, 38, 2.7], [94, 82, 1.7], [12, 91, 3.3],
]

export function TelaLogin({ aoEntrar }: { aoEntrar: (usuario: UsuarioSessao) => void }) {
  const [painel, definirPainel] = useState<Painel>('login')
  const [logon, definirLogon] = useState('')
  const [senha, definirSenha] = useState('')
  const [logonRecuperacao, definirLogonRecuperacao] = useState('')
  const [senhaVisivel, definirSenhaVisivel] = useState(false)
  const [enviando, definirEnviando] = useState(false)
  const [credenciaisInvalidas, definirCredenciaisInvalidas] = useState(false)
  const [notificacao, definirNotificacao] = useState<Notificacao | null>(null)
  const campoLogon = useRef<HTMLInputElement>(null)
  const campoSenha = useRef<HTMLInputElement>(null)
  const campoRecuperacao = useRef<HTMLInputElement>(null)
  const requisicaoLogin = useRef<AbortController | null>(null)
  const sequenciaNotificacao = useRef(0)

  useEffect(() => () => {
    requisicaoLogin.current?.abort()
  }, [])

  useEffect(() => {
    if (!notificacao) return
    const temporizador = window.setTimeout(() => definirNotificacao(null), 6500)
    return () => window.clearTimeout(temporizador)
  }, [notificacao])

  useEffect(() => {
    const campo = painel === 'recuperacao' ? campoRecuperacao.current : campoLogon.current
    campo?.focus({ preventScroll: true })
  }, [painel])

  useEffect(() => {
    if (credenciaisInvalidas) campoSenha.current?.focus({ preventScroll: true })
  }, [credenciaisInvalidas])

  function trocarPainel(destino: Painel) {
    definirPainel(destino)
    definirNotificacao(null)
    if (destino === 'recuperacao') {
      definirLogonRecuperacao(logon)
    }
  }

  async function entrar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    if (enviando) return
    definirEnviando(true)
    definirNotificacao(null)
    definirCredenciaisInvalidas(false)

    const controle = new AbortController()
    requisicaoLogin.current = controle
    try {
      const usuario = await api.entrar(logon, senha, controle.signal)
      if (!controle.signal.aborted) aoEntrar(usuario)
    } catch (erro) {
      if (controle.signal.aborted) return
      definirCredenciaisInvalidas(erro instanceof ErroApi && erro.status === 401)
      definirNotificacao({
        id: ++sequenciaNotificacao.current,
        tipo: 'erro',
        titulo: 'Não foi possível entrar',
        mensagem: mensagemErro(erro),
      })
    } finally { if (!controle.signal.aborted) definirEnviando(false) }
  }

  return (
    <main className="pagina-login">
      <div className="cenario-login" aria-hidden="true">
        <div className="cenario-grade" />
        <div className="cenario-brilho cenario-brilho--azul" />
        <div className="cenario-brilho cenario-brilho--violeta" />
        <div className="cenario-orbita cenario-orbita--externa" />
        <div className="cenario-orbita cenario-orbita--interna" />
        {pontosDeLuz.map(([x, y, atraso], indice) => (
          <span key={indice} className={`ponto-luz ponto-luz--${indice % 3}`} style={{ '--x': `${x}%`, '--y': `${y}%`, '--atraso': `${atraso}s` } as CSSProperties} />
        ))}
        <span className="cenario-traco cenario-traco--primeiro" />
        <span className="cenario-traco cenario-traco--segundo" />
      </div>

      <header className="cabecalho-login">
        <div className="marca-login" aria-label="JustDoTheWork">
          <span className="marca-simbolo"><Icone nome="marca" /></span>
          <span>just<span className="marca-destaque">do</span>thework<span className="marca-ponto">.</span></span>
        </div>
        <span className="cabecalho-legenda">MENOS DISTRAÇÃO. MAIS DIREÇÃO.</span>
      </header>

      <div className="login-centro">
        <section className={`cartao-login ${painel === 'recuperacao' ? 'cartao-login--recuperacao' : ''}`} aria-label="Acesso ao JustDoTheWork">
          <div className="cartao-detalhe" aria-hidden="true" />
          <div className="paineis-janela">
            <div className="paineis-trilho">
              <section className="painel-acesso" aria-labelledby="titulo-login" aria-hidden={painel !== 'login'} inert={painel !== 'login'}>
                <div className="painel-emblema"><Icone nome="marca" /></div>
                <span className="painel-etiqueta">SEU ESPAÇO DE FOCO</span>
                <h1 id="titulo-login">Bom te ver de novo<span>.</span></h1>
                <p className="painel-descricao">Entre e dê o próximo passo no seu trabalho.</p>

                <form className="formulario-login" onSubmit={entrar} aria-busy={enviando}>
                  <div className="grupo-campo">
                    <label htmlFor="logon">Logon</label>
                    <div className={`campo-login ${credenciaisInvalidas ? 'campo-login--invalido' : ''}`}>
                      <Icone nome="usuario" />
                      <input ref={campoLogon} id="logon" name="logon" type="text" placeholder="Seu logon" value={logon} onChange={(evento) => { definirLogon(evento.target.value); definirCredenciaisInvalidas(false) }} autoComplete="username" autoCapitalize="none" spellCheck={false} required disabled={enviando} aria-invalid={credenciaisInvalidas} aria-describedby={credenciaisInvalidas ? 'erro-credenciais' : undefined} />
                    </div>
                  </div>

                  <div className="grupo-campo">
                    <label htmlFor="senha">Senha</label>
                    <div className={`campo-login ${credenciaisInvalidas ? 'campo-login--invalido' : ''}`}>
                      <Icone nome="cadeado" />
                      <input ref={campoSenha} id="senha" name="senha" type={senhaVisivel ? 'text' : 'password'} placeholder="Sua senha" value={senha} onChange={(evento) => { definirSenha(evento.target.value); definirCredenciaisInvalidas(false) }} autoComplete="current-password" required disabled={enviando} aria-invalid={credenciaisInvalidas} aria-describedby={credenciaisInvalidas ? 'erro-credenciais' : undefined} />
                      <button className="botao-olho" type="button" onClick={() => definirSenhaVisivel(!senhaVisivel)} aria-label={senhaVisivel ? 'Ocultar senha' : 'Mostrar senha'} aria-pressed={senhaVisivel} disabled={enviando}><Icone nome={senhaVisivel ? 'olho-fechado' : 'olho'} /></button>
                    </div>
                  </div>

                  {credenciaisInvalidas && <p className="somente-leitor" id="erro-credenciais">Logon ou senha incorretos.</p>}

                  <div className="linha-recuperacao">
                    <button type="button" className="botao-texto" onClick={() => trocarPainel('recuperacao')} disabled={enviando}>Esqueci a senha</button>
                  </div>

                  <button className="botao-entrar" type="submit" disabled={enviando}>
                    <span>{enviando ? 'Entrando…' : 'Entrar'}</span>
                    {enviando ? <span className="indicador-carregando" aria-hidden="true" /> : <Icone nome="seta" />}
                  </button>
                </form>

                <div className="painel-rodape"><span aria-hidden="true" /><p>Organize. Execute. Evolua.</p><span aria-hidden="true" /></div>
              </section>

              <section className="painel-acesso painel-recuperacao" aria-labelledby="titulo-recuperacao" aria-hidden={painel !== 'recuperacao'} inert={painel !== 'recuperacao'}>
                <div className="painel-emblema painel-emblema--chave"><Icone nome="chave" /></div>
                <span className="painel-etiqueta">VAMOS RECOMEÇAR</span>
                <h1 id="titulo-recuperacao">Recupere seu acesso<span>.</span></h1>
                <p className="painel-descricao">Acontece. Informe seu logon para recuperar sua senha.</p>

                <div className="formulario-recuperacao grupo-campo">
                  <label htmlFor="logon-recuperacao">Logon</label>
                  <div className="campo-login">
                    <Icone nome="usuario" />
                    <input ref={campoRecuperacao} id="logon-recuperacao" name="logonRecuperacao" type="text" placeholder="Informe seu logon" value={logonRecuperacao} onChange={(evento) => definirLogonRecuperacao(evento.target.value)} autoComplete="username" autoCapitalize="none" spellCheck={false} />
                  </div>
                </div>

                <button className="botao-voltar" type="button" onClick={() => trocarPainel('login')}><Icone nome="voltar" />Voltar para o login</button>
                <div className="painel-rodape"><span aria-hidden="true" /><p>Seu próximo passo está aqui.</p><span aria-hidden="true" /></div>
              </section>
            </div>
          </div>
        </section>
        <p className="legenda-login">Um passo de cada vez. Um trabalho bem feito.</p>
      </div>

      <footer className="rodape-login"><span>JUSTDOTHEWORK</span><span>FEITO PARA MANTER O FOCO</span></footer>

      {notificacao && (
        <aside key={notificacao.id} className={`notificacao-login notificacao-login--${notificacao.tipo}`} role={notificacao.tipo === 'erro' ? 'alert' : 'status'} aria-atomic="true">
          <span className="notificacao-icone"><Icone nome={notificacao.tipo === 'erro' ? 'erro' : 'sucesso'} /></span>
          <div className="notificacao-conteudo"><strong>{notificacao.titulo}</strong><p>{notificacao.mensagem}</p></div>
          <button className="notificacao-fechar" type="button" aria-label="Fechar notificação" onClick={() => definirNotificacao(null)}><Icone nome="fechar" /></button>
          <span className="notificacao-tempo" aria-hidden="true" />
        </aside>
      )}
    </main>
  )
}
