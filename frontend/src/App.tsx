import { useEffect, useState } from 'react'
import { TelaLogin } from './features/autenticacao/TelaLogin'
import { TelaPrincipal } from './features/principal/TelaPrincipal'
import { api, ErroApi, mensagemErro } from './lib/api'
import type { UsuarioSessao } from './lib/contratos'
import { useTema } from './lib/useTema'
import { configurarNavegacaoPorEnter } from './lib/navegacaoPorEnter'

function App() {
  const { tema, alternarTema } = useTema()
  const [usuario, definirUsuario] = useState<UsuarioSessao | null>(null)
  const [verificando, definirVerificando] = useState(true)
  const [erro, definirErro] = useState('')
  const [tentativa, definirTentativa] = useState(0)

  useEffect(() => configurarNavegacaoPorEnter(document), [])

  useEffect(() => {
    const controle = new AbortController()
    api.sessao(controle.signal).then((sessao) => { if (!controle.signal.aborted) definirUsuario(sessao) })
      .catch((falha: unknown) => {
        if (!controle.signal.aborted && !(falha instanceof ErroApi && falha.status === 401)) definirErro(mensagemErro(falha))
      }).finally(() => { if (!controle.signal.aborted) definirVerificando(false) })
    return () => controle.abort()
  }, [tentativa])

  useEffect(() => {
    function expirar() { definirUsuario(null) }
    window.addEventListener('sessao-expirada', expirar)
    return () => window.removeEventListener('sessao-expirada', expirar)
  }, [])

  useEffect(() => {
    if (!usuario) document.title = 'Entrar | JustDoTheWork'
  }, [usuario])

  async function atualizarSessao() {
    try { definirUsuario(await api.sessao()) }
    catch (falha) {
      if (falha instanceof ErroApi && falha.status === 401) {
        await api.sair().catch(() => {})
        definirUsuario(null)
      } else definirErro('O cadastro foi gravado, mas não foi possível atualizar seu acesso. Tente carregar a sessão novamente.')
    }
  }

  if (verificando || erro) return <main className="pagina-sessao"><div role={erro ? 'alert' : 'status'}><h1>justdothework.</h1><p>{erro || 'Verificando seu acesso…'}</p>{erro && <button type="button" onClick={() => { definirVerificando(true); definirErro(''); definirTentativa((valor) => valor + 1) }}>Tentar novamente</button>}</div></main>

  return usuario
    ? <TelaPrincipal key={`${usuario.id}-${usuario.tipoUsuarioId}`} usuario={usuario} tema={tema} aoAlternarTema={alternarTema} aoAtualizarSessao={atualizarSessao} aoSair={async () => { await api.sair(); definirUsuario(null) }} />
    : <TelaLogin aoEntrar={definirUsuario} />
}

export default App
