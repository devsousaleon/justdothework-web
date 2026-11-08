import { useEffect, useId, useRef, useState } from 'react'
import type { UsuarioSessao } from '../../lib/contratos'
import type { Tema } from '../../lib/tema'
import { IconePrincipal as Icone } from './IconePrincipal'
import './MenuUsuario.css'

export function MenuUsuario({ usuario, tema, aoAlternarTema }: { usuario: UsuarioSessao; tema: Tema; aoAlternarTema: () => void }) {
  const [aberto, definirAberto] = useState(false)
  const area = useRef<HTMLDivElement>(null)
  const botao = useRef<HTMLButtonElement>(null)
  const alternador = useRef<HTMLButtonElement>(null)
  const id = useId()

  useEffect(() => {
    if (!aberto) return
    alternador.current?.focus({ preventScroll: true })
    const fecharFora = (evento: PointerEvent) => { if (evento.target instanceof Node && !area.current?.contains(evento.target)) definirAberto(false) }
    const fecharComEsc = (evento: KeyboardEvent) => {
      if (evento.key !== 'Escape') return
      evento.preventDefault(); definirAberto(false); botao.current?.focus({ preventScroll: true })
    }
    document.addEventListener('pointerdown', fecharFora)
    document.addEventListener('keydown', fecharComEsc)
    return () => { document.removeEventListener('pointerdown', fecharFora); document.removeEventListener('keydown', fecharComEsc) }
  }, [aberto])

  const proximoClaro = tema === 'escuro'
  return <div className="menu-usuario" ref={area} onBlur={(evento) => { if (!evento.currentTarget.contains(evento.relatedTarget)) definirAberto(false) }}>
    <button ref={botao} type="button" className={`menu-usuario-gatilho ${aberto ? 'menu-usuario-gatilho--aberto' : ''}`} aria-label={`Preferências de ${usuario.nome}`} aria-expanded={aberto} aria-controls={id} onClick={() => definirAberto(!aberto)}>
      <span className="menu-usuario-identidade"><strong>{usuario.nome}</strong><span>{usuario.tipoUsuario}</span></span>
      <span className="avatar-cabecalho" aria-hidden="true">{usuario.nome.charAt(0)}</span>
      <span className="menu-usuario-seta" aria-hidden="true"><Icone nome="seta" /></span>
    </button>
    {aberto && <section className="menu-usuario-painel" id={id} aria-label="Preferências e informações do sistema">
      <header><span className="sobre-titulo">SEU ESPAÇO</span><h2>Preferências</h2></header>
      <button ref={alternador} type="button" className="menu-usuario-tema" onClick={aoAlternarTema} aria-label={proximoClaro ? 'Ativar tema claro' : 'Ativar tema escuro'}>
        <span className={`menu-usuario-icone-tema ${proximoClaro ? 'menu-usuario-icone-tema--sol' : 'menu-usuario-icone-tema--lua'}`} aria-hidden="true"><span className="menu-usuario-simbolo menu-usuario-simbolo--sol"><Icone nome="sol" /></span><span className="menu-usuario-simbolo menu-usuario-simbolo--lua"><Icone nome="lua" /></span></span>
        <span><strong>{proximoClaro ? 'Tema claro' : 'Tema escuro'}</strong><small>{proximoClaro ? 'Clarear o seu espaço' : 'Escurecer o seu espaço'}</small></span>
        <Icone nome="seta" />
      </button>
      <dl className="menu-usuario-informacoes"><div><dt>Sistema</dt><dd>JustDoTheWork</dd></div><div><dt>Versão</dt><dd><span className="menu-usuario-versao">1.0</span></dd></div></dl>
    </section>}
  </div>
}
