import { useEffect, useRef, useState } from 'react'
import type { FormEvent, Ref } from 'react'
import type { TipoUsuario, Usuario, UsuarioSessao } from '../../lib/contratos'
import { api, mensagemErro } from '../../lib/api'
import { IconePrincipal as Icone } from '../principal/IconePrincipal'
import { DialogoUsuario } from './DialogoUsuario'
import { camposDoUsuario, dadosDoUsuario, validarUsuario } from './regras'
import type { CamposUsuario, CampoUsuario } from './regras'
import './FichaUsuario.css'

export function FichaUsuario({ usuario, usuarioAtual, tipos, carregandoTipos, erroTipos, tentarTipos, ativa, tituloRef, aoCancelar, aoConcluir }: {
  usuario: Usuario | null; usuarioAtual: UsuarioSessao; tipos: readonly TipoUsuario[]; carregandoTipos: boolean; erroTipos: string
  tentarTipos: () => void; ativa: boolean; tituloRef: Ref<HTMLHeadingElement>; aoCancelar: () => void; aoConcluir: (mensagem: string, excluido?: boolean) => void
}) {
  const [campos, definirCampos] = useState<CamposUsuario>(() => camposDoUsuario(usuario))
  const [ocupado, definirOcupado] = useState(false)
  const [erro, definirErro] = useState('')
  const [invalido, definirInvalido] = useState<CampoUsuario | null>(null)
  const [dialogo, definirDialogo] = useState<'descartar' | 'excluir' | null>(null)
  const trava = useRef(false)
  const inclusao = usuario === null
  const iniciais = camposDoUsuario(usuario)
  const alterado = (Object.keys(campos) as CampoUsuario[]).some((campo) => campos[campo] !== iniciais[campo])

  useEffect(() => {
    if (!ativa || !alterado) return
    const avisar = (evento: BeforeUnloadEvent) => evento.preventDefault()
    window.addEventListener('beforeunload', avisar)
    return () => window.removeEventListener('beforeunload', avisar)
  }, [ativa, alterado])

  function alterar(campo: CampoUsuario, valor: string) {
    definirCampos((anteriores) => ({ ...anteriores, [campo]: valor }))
    definirInvalido(null)
    definirErro('')
  }

  function fechar() { definirCampos(camposDoUsuario(usuario)); definirDialogo(null); aoCancelar() }
  function voltar() { if (!ocupado) { if (alterado) definirDialogo('descartar'); else fechar() } }

  async function gravar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    if (trava.current || !usuarioAtual.ehTechLead || carregandoTipos || erroTipos) return
    const falha = validarUsuario(campos, inclusao, tipos)
    definirInvalido(falha?.campo ?? null)
    definirErro(falha?.mensagem ?? '')
    if (falha) { document.getElementById(`ficha-usuario-${falha.campo}`)?.focus(); return }
    trava.current = true
    definirOcupado(true)
    try {
      const dados = dadosDoUsuario(campos)
      if (usuario) await api.editarUsuario(usuario.id, dados)
      else await api.incluirUsuario({ ...dados, senha: campos.senha })
      definirCampos(camposDoUsuario(usuario))
      aoConcluir(usuario ? 'Usuário atualizado com sucesso.' : 'Usuário incluído com sucesso.')
    } catch (falha) { definirErro(mensagemErro(falha)) }
    finally { trava.current = false; definirOcupado(false) }
  }

  async function excluir() {
    if (trava.current || !usuario || !usuarioAtual.ehTechLead) return
    trava.current = true
    definirOcupado(true)
    definirErro('')
    try {
      await api.excluirUsuario(usuario.id)
      definirDialogo(null)
      definirCampos(camposDoUsuario(usuario))
      aoConcluir('Usuário excluído com sucesso.', true)
    } catch (falha) { definirErro(mensagemErro(falha)) }
    finally { trava.current = false; definirOcupado(false) }
  }

  const atributos = (campo: CampoUsuario) => ({ id: `ficha-usuario-${campo}`, 'aria-invalid': invalido === campo, 'aria-describedby': invalido === campo ? 'ficha-usuario-erro' : undefined })

  return <div onKeyDown={(evento) => { if (evento.key === 'Escape' && !dialogo) { evento.preventDefault(); evento.stopPropagation(); voltar() } }}>
    <div className="usuario-detalhes-navegacao"><button type="button" className="usuario-botao-voltar" disabled={ocupado} onClick={voltar}><Icone nome="voltar" />Voltar à consulta</button><span>Seu filtro continua aqui.</span></div>
    <article className={`usuario-ficha ${inclusao ? 'usuario-ficha--inclusao' : ''}`} aria-labelledby="usuario-titulo-detalhes">
      <header className="usuario-ficha-cabecalho"><span className="usuario-ficha-icone"><Icone nome={inclusao ? 'adicionar' : 'usuarios'} /></span><div><span className="sobre-titulo">{inclusao ? 'INCLUSÃO DE USUÁRIO' : `USUÁRIO ${usuario.id}`}</span><p>{inclusao ? 'Um novo acesso para a equipe' : `@${usuario.logon}`}</p></div><span className="usuario-indicador-inclusao"><i />{inclusao ? 'Novo registro' : 'Edição de cadastro'}</span></header>
      <form className="usuario-formulario" onSubmit={gravar} noValidate aria-busy={ocupado}>
        <div className="usuario-ficha-conteudo">
          <h2 ref={tituloRef} id="usuario-titulo-detalhes" tabIndex={-1}>{inclusao ? 'Incluir novo usuário' : 'Dados do usuário'}</h2>
          <p className="usuario-orientacao-inclusao">{inclusao ? 'Informe nome, logon, tipo e senha para criar o acesso.' : 'Atualize os dados do cadastro. Deixe a senha em branco para manter a atual.'}</p>
          <fieldset className="usuario-campos-inclusao" disabled={ocupado || !usuarioAtual.ehTechLead}>
            <label className="usuario-campo usuario-campo--completo" htmlFor="ficha-usuario-nome">Nome do usuário <span className="usuario-obrigatorio">*</span><input {...atributos('nome')} name="nome" value={campos.nome} onChange={(evento) => alterar('nome', evento.target.value)} required maxLength={30} autoComplete="off" placeholder="Informe o nome do usuário" /></label>
            <label className="usuario-campo" htmlFor="ficha-usuario-logon">Logon <span className="usuario-obrigatorio">*</span><input {...atributos('logon')} name="logon" value={campos.logon} onChange={(evento) => alterar('logon', evento.target.value)} required maxLength={30} autoComplete="off" autoCapitalize="none" spellCheck={false} placeholder="Informe o logon de acesso" /></label>
            <label className="usuario-campo" htmlFor="ficha-usuario-tipoUsuarioId">Tipo de usuário <span className="usuario-obrigatorio">*</span><select {...atributos('tipoUsuarioId')} name="tipoUsuarioId" value={campos.tipoUsuarioId} onChange={(evento) => alterar('tipoUsuarioId', evento.target.value)} required disabled={carregandoTipos || Boolean(erroTipos)}><option value="">Selecione um tipo</option>{tipos.map((tipo) => <option key={tipo.id} value={tipo.id}>{tipo.tipo}</option>)}</select></label>
            <label className="usuario-campo" htmlFor="ficha-usuario-senha">{inclusao ? 'Senha' : 'Nova senha (opcional)'}{inclusao && <span className="usuario-obrigatorio">*</span>}<input {...atributos('senha')} name="senha" type="password" value={campos.senha} onChange={(evento) => alterar('senha', evento.target.value)} required={inclusao} maxLength={72} autoComplete="new-password" placeholder={inclusao ? 'Informe uma senha' : 'Deixe em branco para manter a atual'} /></label>
            <label className="usuario-campo" htmlFor="ficha-usuario-confirmacao">Confirmar {inclusao ? 'senha' : 'nova senha'}{(inclusao || Boolean(campos.senha.trim())) && <span className="usuario-obrigatorio">*</span>}<input {...atributos('confirmacao')} name="confirmacao" type="password" value={campos.confirmacao} onChange={(evento) => alterar('confirmacao', evento.target.value)} required={inclusao || Boolean(campos.senha.trim())} maxLength={72} autoComplete="new-password" placeholder="Repita a senha informada" /></label>
          </fieldset>
          {carregandoTipos && <p className="usuario-aviso-tipos" role="status">Carregando tipos de usuário…</p>}
          {erroTipos && <div className="usuario-erro-ficha" role="alert"><p>{erroTipos}</p><button type="button" className="usuario-botao-secundario" disabled={ocupado} onClick={tentarTipos}>Tentar novamente</button></div>}
          {!carregandoTipos && !erroTipos && tipos.length === 0 && <p className="usuario-erro-ficha" role="alert">Nenhum tipo de usuário válido foi encontrado no banco.</p>}
          {erro && !dialogo && <p id="ficha-usuario-erro" className="usuario-erro-ficha" role="alert">{erro}</p>}
          <p className="usuario-orientacao-senha">{inclusao ? 'A senha será protegida antes de ser gravada.' : 'A senha atual não é exibida. Preencha e confirme uma nova senha somente se quiser alterá-la.'}</p>
        </div>
        <footer className="usuario-ficha-acoes"><div>{usuario && <button type="button" className="usuario-botao-texto usuario-botao-texto--perigo" disabled={ocupado || !usuarioAtual.ehTechLead} onClick={() => { definirErro(''); definirDialogo('excluir') }}>Excluir usuário</button>}</div><div><button type="button" className="usuario-botao-secundario" disabled={ocupado} onClick={voltar}>Cancelar</button><button type="submit" className="usuario-botao-primario" disabled={ocupado || !usuarioAtual.ehTechLead || carregandoTipos || Boolean(erroTipos) || tipos.length === 0}>{ocupado ? 'Gravando…' : 'Gravar'}</button></div></footer>
      </form>
    </article>
    {dialogo && ativa && <DialogoUsuario titulo={dialogo === 'excluir' ? 'Excluir usuário?' : 'Descartar alterações?'} confirmar={dialogo === 'excluir' ? 'Excluir usuário' : 'Descartar e voltar'} ocupado={ocupado} aoFechar={() => { definirDialogo(null); definirErro('') }} aoConfirmar={() => { if (dialogo === 'excluir') void excluir(); else fechar() }}>
      <p>{dialogo === 'excluir' ? `O cadastro de ${usuario?.nome} será excluído permanentemente. Usuários com atividades ou execuções vinculadas não podem ser excluídos.` : 'As alterações desta ficha não foram gravadas. Deseja descartá-las e voltar à consulta?'}</p>
      {dialogo === 'excluir' && usuario?.id === usuarioAtual.id && <p>Este é o usuário conectado. Após a exclusão, sua sessão será encerrada.</p>}
      {erro && <p className="usuario-erro-ficha" role="alert">{erro}</p>}
    </DialogoUsuario>}
  </div>
}
