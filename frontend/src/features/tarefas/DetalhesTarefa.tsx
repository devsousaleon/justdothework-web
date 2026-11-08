import { useCallback, useEffect, useRef, useState } from 'react'
import { createPortal } from 'react-dom'
import { api, ErroApi, mensagemErro } from '../../lib/api'
import { useConsulta } from '../../lib/useConsulta'
import { EstadoConsulta } from '../../lib/EstadoConsulta'
import { ehOperacional } from '../../lib/perfis'
import type { UsuarioSessao } from '../../lib/contratos'
import { FichaAtividade } from '../atividades/FichaAtividade'
import { criarTarefas } from './integracao'
import './DetalhesTarefa.css'

export function DetalhesTarefa({ id, usuario, aoFechar, aoAtualizar, aoConcluir }: {
  id: number; usuario: UsuarioSessao; aoFechar: () => void; aoAtualizar: () => void; aoConcluir: (mensagem: string) => void
}) {
  const dialogo = useRef<HTMLDialogElement>(null)
  const titulo = useRef<HTMLHeadingElement>(null)
  const trava = useRef(false)
  const [ocupado, definirOcupado] = useState(false)
  const [editando, definirEditando] = useState(false)
  const [erro, definirErro] = useState('')
  const consulta = useConsulta(useCallback((signal: AbortSignal) => api.atividade(id, signal), [id]))
  const projetos = useConsulta(api.projetos)
  const atividade = consulta.dados
  const operacional = ehOperacional(usuario)
  const podeMover = atividade && criarTarefas([atividade], usuario)[0]?.podeMover
  useEffect(() => {
    const elemento = dialogo.current
    const foco = document.activeElement instanceof HTMLElement ? document.activeElement : null
    const overflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    elemento?.showModal()
    return () => { elemento?.close(); document.body.style.overflow = overflow; foco?.focus({ preventScroll: true }) }
  }, [])

  async function alterarStatus(status: number) {
    if (!atividade || trava.current) return
    trava.current = true
    definirOcupado(true)
    definirErro('')
    try { await api.alterarStatus(atividade, status); consulta.recarregar(); aoAtualizar() }
    catch (falha) { definirErro(mensagemErro(falha)); if (falha instanceof ErroApi && [404, 409].includes(falha.status)) consulta.recarregar(); aoAtualizar() }
    finally { trava.current = false; definirOcupado(false) }
  }

  return createPortal(<dialog ref={dialogo} className="detalhes-tarefa-modal" aria-label={`Tarefa ${id}`} onCancel={(evento) => { evento.preventDefault(); if (!atividade && !ocupado) aoFechar() }}>
    {(!atividade || consulta.erro) && <div className="detalhes-tarefa-estado"><button type="button" className="atividade-botao-secundario" onClick={aoFechar}>Fechar tarefa</button><EstadoConsulta carregando={consulta.carregando} erro={consulta.erro} tentarNovamente={consulta.recarregar} /></div>}
    {atividade && <>
      {operacional && podeMover && <div className="tarefa-acoes-execucao"><span>{editando ? 'Grave ou descarte as alterações antes de alterar a execução.' : atividade.status === 2 ? 'Iniciar assume esta tarefa para você.' : 'Esta tarefa está sob sua responsabilidade.'}</span>{atividade.status !== 3 && <button type="button" className="atividade-botao-primario" disabled={ocupado || editando} onClick={() => { void alterarStatus(3) }}>{atividade.status === 4 ? 'Retomar execução' : 'Iniciar execução'}</button>}{atividade.status === 3 && <button type="button" className="atividade-botao-secundario" disabled={ocupado || editando} onClick={() => { void alterarStatus(4) }}>Pausar execução</button>}{[3, 4].includes(atividade.status) && <button type="button" className="atividade-botao-secundario" disabled={ocupado || editando} onClick={() => { void alterarStatus(2) }}>Voltar para Pendente</button>}</div>}
      {erro && <p className="atividade-erro-ficha" role="alert">{erro}</p>}
      <div inert={ocupado}><FichaAtividade key={`${atividade.id}-${atividade.revisao}`} atividade={atividade} usuario={usuario} projetos={projetos.dados ?? []} tituloRef={titulo} ativa modoTarefa={operacional} aoCancelar={aoFechar} aoConcluir={aoConcluir} aoRecarregar={consulta.recarregar} aoAlterarEdicao={definirEditando} /></div>
    </>}
  </dialog>, document.body)
}
