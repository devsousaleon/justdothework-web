import { lazy, Suspense, useCallback, useEffect, useRef, useState } from 'react'
import type { FormEvent, Ref } from 'react'
import type { Atividade, DadosAtividade, Projeto, UsuarioSessao, VersaoAtividade } from '../../lib/contratos'
import { etapasAtividade, statusAtividade } from '../../lib/contratos'
import { api, ErroApi, mensagemErro } from '../../lib/api'
import { useConsulta } from '../../lib/useConsulta'
import { EstadoConsulta } from '../../lib/EstadoConsulta'
import { IconePrincipal as Icone } from '../principal/IconePrincipal'
import { carregarDescricao, baixarDocumento, temConteudo } from './documento'
import { permissoesAtividade, validarAtividade } from './regras'
import { DialogoAtividade } from './DialogoAtividade'
import { HistoricoExecucoes } from './HistoricoExecucoes'
import './FichaAtividade.css'

const EditorDescricao = lazy(() => import('./EditorDescricao'))
type Acao = 'descartar' | 'excluir' | 'cancelar' | 'avancar' | 'devolver' | 'vincular' | 'recarregar'

export function FichaAtividade({ atividade, projetos, usuario, tituloRef, ativa, aoCancelar, aoConcluir, aoRecarregar, aoAlterarEdicao, modoTarefa = false }: {
  atividade: Atividade | null; projetos: readonly Projeto[]; usuario: UsuarioSessao; tituloRef: Ref<HTMLHeadingElement>
  ativa: boolean; aoCancelar: () => void; aoConcluir: (mensagem: string) => void; aoRecarregar: () => void
  aoAlterarEdicao?: (alterado: boolean) => void
  modoTarefa?: boolean
}) {
  const [nome, definirNome] = useState(atividade?.nome ?? '')
  const [projeto, definirProjeto] = useState(atividade?.projetoId?.toString() ?? '')
  const [responsavel, definirResponsavel] = useState('')
  const [descricaoEditada, definirDescricaoEditada] = useState<string | null>(null)
  const [editorAberto, definirEditorAberto] = useState(false)
  const [acao, definirAcao] = useState<Acao | null>(null)
  const [destino, definirDestino] = useState('')
  const [ocupado, definirOcupado] = useState(false)
  const [erro, definirErro] = useState('')
  const [campoInvalido, definirCampoInvalido] = useState('')
  const [conflito, definirConflito] = useState(false)
  const trava = useRef(false)
  const conteudo = useConsulta(useCallback((signal: AbortSignal) => carregarDescricao(atividade, signal), [atividade]))
  const html = descricaoEditada ?? conteudo.dados?.html ?? ''
  const permissoes = atividade ? permissoesAtividade(atividade, usuario) : { editar: usuario.ehTechLead || usuario.tipoUsuario.toLowerCase() === 'historiador', avancar: false, cancelar: false, devolver: false, excluir: false, vincular: false }
  const podeEditar = permissoes.editar
  const alterado = nome !== (atividade?.nome ?? '') || projeto !== (atividade?.projetoId?.toString() ?? '') || descricaoEditada !== null || responsavel !== ''
  const tipoSelecao = !atividade && usuario.ehTechLead ? 'Historiador' : acao === 'vincular' ? etapasAtividade[atividade?.etapa ?? 1] : acao === 'avancar' && atividade && atividade.etapa < 3 ? etapasAtividade[atividade.etapa + 1] : ''
  const selecao = useConsulta(useCallback((signal: AbortSignal) => tipoSelecao ? api.responsaveis(tipoSelecao, signal) : Promise.resolve([]), [tipoSelecao]))
  const versao: VersaoAtividade | null = atividade ? { statusAtual: atividade.status, etapaAtual: atividade.etapa, usuarioResponsavelAtualId: atividade.usuarioResponsavelId, revisao: atividade.revisao } : null

  useEffect(() => { aoAlterarEdicao?.(alterado) }, [aoAlterarEdicao, alterado])

  useEffect(() => {
    if (!alterado || !ativa) return
    const avisar = (evento: BeforeUnloadEvent) => evento.preventDefault()
    window.addEventListener('beforeunload', avisar)
    return () => window.removeEventListener('beforeunload', avisar)
  }, [alterado, ativa])

  function voltar() { if (!ocupado) { if (alterado) definirAcao('descartar'); else aoCancelar() } }

  function validar(avancar = false) {
    const falha = validarAtividade(nome, projeto, avancar, temConteudo(html) || (!conteudo.dados && !conteudo.erro && Boolean(atividade?.descricao)))
    definirCampoInvalido(falha?.campo ?? '')
    definirErro(falha?.mensagem ?? '')
    if (falha) document.getElementById(`ficha-atividade-${falha.campo}`)?.focus()
    return !falha
  }

  function preparar(operacao: Acao) {
    definirErro('')
    definirDestino('')
    if ((operacao === 'avancar' || operacao === 'devolver') && !validar(operacao === 'avancar')) return
    definirAcao(operacao)
  }

  async function executar(operacao: 'gravar' | Acao) {
    if (trava.current) return
    if (operacao === 'descartar') { aoCancelar(); return }
    if (operacao === 'recarregar') { aoRecarregar(); return }
    if (['gravar', 'avancar', 'devolver'].includes(operacao) && !validar(operacao === 'avancar')) return
    if ((operacao === 'vincular' || (operacao === 'avancar' && atividade && atividade.etapa < 3)) && !destino) { definirErro(`Selecione um responsável do tipo ${tipoSelecao}.`); return }
    const dados: DadosAtividade = { nome: nome.trim(), projetoId: Number(projeto), ...(descricaoEditada !== null ? { descricaoHtml: descricaoEditada } : {}) }
    trava.current = true
    definirOcupado(true)
    definirErro('')
    try {
      let mensagem = ''
      if (operacao === 'gravar' && !atividade) {
        const criado = await api.incluirAtividade({ ...dados, ...(responsavel ? { usuarioResponsavelId: Number(responsavel) } : {}) })
        mensagem = `Atividade ${criado.id} incluída com sucesso.`
      } else if (atividade && versao) {
        const alteracao = { ...dados, versao, ...(descricaoEditada === null ? { preservarDescricao: true } : {}) }
        if (operacao === 'gravar') { await api.editarAtividade(atividade.id, alteracao); mensagem = 'Atividade atualizada com sucesso.' }
        if (operacao === 'excluir') { await api.excluirAtividade(atividade.id, versao); mensagem = 'Atividade excluída com sucesso.' }
        if (operacao === 'cancelar') { await api.cancelarAtividade(atividade.id, versao); mensagem = 'Atividade cancelada. Os períodos abertos foram encerrados.' }
        if (operacao === 'avancar') { await api.avancarAtividade(atividade.id, { ...alteracao, ...(destino ? { usuarioDestinoId: Number(destino) } : {}) }); mensagem = atividade.etapa === 3 ? 'Atividade finalizada pelo tester.' : `Atividade encaminhada para ${etapasAtividade[atividade.etapa + 1]}.` }
        if (operacao === 'devolver') { await api.devolverDesenvolvedor(atividade.id, alteracao); mensagem = 'Atividade devolvida ao desenvolvedor anterior, com status Pendente.' }
        if (operacao === 'vincular') { await api.vincularResponsavel(atividade.id, versao, Number(destino)); mensagem = 'Responsável vinculado com sucesso.' }
      }
      definirAcao(null)
      aoConcluir(mensagem)
    } catch (falha) {
      definirErro(mensagemErro(falha))
      definirConflito(falha instanceof ErroApi && falha.status === 409)
    } finally { trava.current = false; definirOcupado(false) }
  }

  function gravar(evento: FormEvent<HTMLFormElement>) { evento.preventDefault(); void executar('gravar') }
  const rotuloAvanco = atividade?.etapa === 3 ? 'Finalizar atividade' : atividade?.etapa === 2 ? 'Concluir desenvolvimento' : 'Avançar atividade'
  const titulos: Record<Acao, string> = { descartar: 'Descartar alterações?', excluir: 'Excluir atividade?', cancelar: 'Cancelar atividade?', avancar: rotuloAvanco, devolver: 'Devolver ao desenvolvedor?', vincular: 'Vincular responsável', recarregar: 'Recarregar dados da atividade?' }
  const botoes: Record<Acao, string> = { descartar: 'Descartar e voltar', excluir: 'Excluir atividade', cancelar: 'Cancelar atividade', avancar: atividade?.etapa === 3 ? 'Finalizar atividade' : atividade?.etapa === 2 ? 'Encaminhar para testes' : 'Encaminhar atividade', devolver: 'Devolver ao desenvolvedor', vincular: 'Vincular responsável', recarregar: 'Descartar edição e recarregar' }

  return <div onKeyDown={(evento) => { if (evento.key === 'Escape' && !editorAberto && !acao) { evento.preventDefault(); evento.stopPropagation(); voltar() } }}>
    <div className="atividade-detalhes-navegacao"><button type="button" className="atividade-botao-voltar" disabled={ocupado} onClick={voltar}><Icone nome="voltar" />{modoTarefa ? 'Voltar ao quadro' : 'Voltar à consulta'}</button><span>{modoTarefa ? 'Acompanhe seu trabalho no quadro.' : 'Seus filtros continuam aqui.'}</span></div>
    <article className={`atividade-ficha ${!atividade ? 'atividade-ficha--inclusao' : ''}`}>
      <header className="atividade-ficha-cabecalho"><span className="atividade-ficha-icone"><Icone nome={atividade ? 'atividades' : 'adicionar'} /></span><div><span className="sobre-titulo">{atividade ? `ATIVIDADE ${atividade.id}` : 'INCLUSÃO DE ATIVIDADE'}</span><p>{atividade ? `${etapasAtividade[atividade.etapa]} · ${atividade.responsavel}` : 'Início na etapa de Análise / Historiador'}</p></div><span className="atividade-indicador-inclusao"><i />{atividade ? statusAtividade[atividade.status] : 'Novo registro'}</span></header>
      <form onSubmit={gravar} noValidate aria-busy={ocupado}>
        <div className="atividade-ficha-conteudo">
          <h2 ref={tituloRef} id="atividade-titulo-detalhes" tabIndex={-1}>{atividade ? 'Dados da atividade' : 'Incluir nova atividade'}</h2>
          <p className="atividade-inclusao-orientacao">Nome e projeto são obrigatórios. A descrição é necessária para avançar.</p>
          {atividade && !podeEditar && <p className="atividade-aviso-permissao">Atividades finalizadas ou canceladas não podem ser editadas.</p>}
          <fieldset className="atividade-formulario-campos" disabled={ocupado || !podeEditar}>
            <label className="atividade-campo atividade-campo--completo" htmlFor="ficha-atividade-nome">Nome da atividade <span className="atividade-obrigatorio">*</span><input id="ficha-atividade-nome" value={nome} onChange={(evento) => { definirNome(evento.target.value); definirCampoInvalido('') }} maxLength={50} required aria-invalid={campoInvalido === 'nome'} aria-describedby={campoInvalido === 'nome' ? 'ficha-atividade-erro' : undefined} autoComplete="off" placeholder="Dê um nome à atividade" /></label>
            <label className="atividade-campo" htmlFor="ficha-atividade-projeto">Projeto <span className="atividade-obrigatorio">*</span><select id="ficha-atividade-projeto" value={projeto} onChange={(evento) => { definirProjeto(evento.target.value); definirCampoInvalido('') }} required aria-invalid={campoInvalido === 'projeto'} aria-describedby={campoInvalido === 'projeto' ? 'ficha-atividade-erro' : undefined}><option value="">Selecione um projeto</option>{projetos.map((item) => <option key={item.id} value={item.id}>{item.nome}</option>)}</select></label>
            {!atividade && usuario.ehTechLead ? <label className="atividade-campo" htmlFor="ficha-atividade-responsavel">Historiador responsável (opcional)<select id="ficha-atividade-responsavel" value={responsavel} onChange={(evento) => definirResponsavel(evento.target.value)}><option value="">Vincular depois</option>{selecao.dados?.map((item) => <option key={item.id} value={item.id}>{item.nome}</option>)}</select></label> : <label className="atividade-campo">Responsável<input value={atividade?.responsavel ?? usuario.nome} readOnly /></label>}
          </fieldset>
          {!atividade && usuario.ehTechLead && <EstadoConsulta carregando={selecao.carregando} erro={selecao.erro} tentarNovamente={selecao.recarregar} />}
          <section className={`atividade-documento ${campoInvalido === 'descricao' ? 'atividade-documento--invalido' : ''}`} aria-labelledby="atividade-descricao-titulo">
            <div className="atividade-documento-cabecalho"><div><h3 id="atividade-descricao-titulo">Descrição da atividade</h3><p>Documento com formatação, listas, tabelas e imagens.</p></div><div><button id="ficha-atividade-descricao" className="atividade-botao-secundario" type="button" disabled={ocupado || conteudo.carregando || Boolean(conteudo.erro)} onClick={() => definirEditorAberto(true)}><Icone nome="modelos" />{podeEditar ? 'Editar descrição' : 'Visualizar descrição'}</button>{atividade?.descricao && <button className="atividade-botao-texto" type="button" onClick={() => baixarDocumento(atividade)}>Baixar original</button>}</div></div>
            <EstadoConsulta carregando={conteudo.carregando} erro={conteudo.erro} tentarNovamente={conteudo.recarregar} />
            {conteudo.dados && (temConteudo(html) ? <div className="atividade-documento-previa" dangerouslySetInnerHTML={{ __html: html }} /> : <p className="atividade-documento-vazio">Sem descrição. Você pode gravar agora e escrevê-la depois.</p>)}
            {conteudo.dados?.legado && <p className="atividade-documento-legado">Documento do desktop. Confira a formatação ao editar; o original é preservado ao alterar somente nome ou projeto.</p>}
          </section>
          {erro && !acao && <p id="ficha-atividade-erro" className="atividade-erro-ficha" role="alert">{erro}</p>}
          {conflito && <button type="button" className="atividade-botao-secundario" onClick={() => definirAcao('recarregar')}>Recarregar dados do banco</button>}
          {atividade && <HistoricoExecucoes atividadeId={atividade.id} somenteProprias={modoTarefa} />}
        </div>
        <footer className="atividade-ficha-acoes">
          <div className="atividade-acoes-destrutivas">{atividade && !modoTarefa && <><button type="button" className="atividade-botao-texto atividade-botao-texto--perigo" disabled={ocupado || !permissoes.excluir} title={atividade.temExecucoes ? 'Uma atividade com execuções anteriores não pode ser excluída.' : 'Exclusão disponível em Pendente ou Análise, sem execuções.'} onClick={() => preparar('excluir')}>Excluir</button>{permissoes.cancelar && <button type="button" className="atividade-botao-texto" disabled={ocupado} onClick={() => preparar('cancelar')}>Cancelar atividade</button>}</>}</div>
          <div className="atividade-acoes-gravacao">
            <button type="button" className="atividade-botao-secundario" disabled={ocupado} onClick={voltar}>{modoTarefa ? 'Fechar tarefa' : 'Cancelar'}</button>
            {permissoes.vincular && !modoTarefa && <button type="button" className="atividade-botao-secundario" disabled={ocupado} onClick={() => preparar('vincular')}>Vincular responsável</button>}
            {permissoes.devolver && <button type="button" className="atividade-botao-secundario" disabled={ocupado} onClick={() => preparar('devolver')}>Devolver ao desenvolvedor</button>}
            {permissoes.avancar && <button type="button" className="atividade-botao-secundario" disabled={ocupado || conteudo.carregando} onClick={() => preparar('avancar')}>{rotuloAvanco}<Icone nome="seta" /></button>}
            <button type="submit" className="atividade-botao-primario" disabled={ocupado || !podeEditar}>{ocupado ? 'Gravando…' : 'Gravar'}</button>
          </div>
        </footer>
      </form>
    </article>
    {editorAberto && ativa && <Suspense fallback={<p role="status">Abrindo editor…</p>}><EditorDescricao html={html} somenteLeitura={!podeEditar} aoFechar={() => definirEditorAberto(false)} aoAplicar={(valor) => { definirDescricaoEditada(valor); definirEditorAberto(false); definirCampoInvalido(''); definirErro('') }} /></Suspense>}
    {acao && ativa && <DialogoAtividade titulo={titulos[acao]} confirmar={botoes[acao]} aoConfirmar={() => { void executar(acao) }} aoFechar={() => { definirAcao(null); definirErro('') }} ocupado={ocupado} desabilitado={(acao === 'vincular' || (acao === 'avancar' && Boolean(atividade && atividade.etapa < 3))) && (selecao.carregando || !destino)} perigo={['excluir', 'cancelar', 'descartar', 'recarregar'].includes(acao)}>
      {acao === 'descartar' && <p>As alterações desta ficha não foram gravadas. Deseja descartá-las e voltar à consulta?</p>}
      {acao === 'excluir' && <p>A atividade será excluída permanentemente. Essa operação só é permitida em Pendente ou Análise e sem nenhuma execução anterior.</p>}
      {acao === 'cancelar' && <p>A atividade ficará Cancelada e os períodos em execução serão encerrados. Alterações não gravadas nos campos serão descartadas.</p>}
      {acao === 'avancar' && <p>{atividade?.etapa === 3 ? 'O tester concluirá todo o processo e a atividade ficará Finalizada.' : `A atividade passará para ${tipoSelecao}, com status Pendente e o responsável selecionado.`} O documento e os campos desta ficha serão gravados juntos.</p>}
      {acao === 'devolver' && <p>A etapa voltará a Desenvolvimento, com status Pendente. O sistema selecionará o desenvolvedor registrado na última execução dessa etapa e encerrará o período atual de testes.</p>}
      {acao === 'vincular' && <p>Escolha um responsável do tipo {tipoSelecao} para assumir esta etapa.</p>}
      {acao === 'recarregar' && <p>O banco possui uma versão diferente. Ao recarregar, as alterações não gravadas desta ficha serão descartadas.</p>}
      {(acao === 'vincular' || (acao === 'avancar' && atividade && atividade.etapa < 3)) && <><EstadoConsulta carregando={selecao.carregando} erro={selecao.erro} tentarNovamente={selecao.recarregar} /><label className="atividade-campo" htmlFor="atividade-proximo-responsavel">{tipoSelecao} responsável<select id="atividade-proximo-responsavel" value={destino} onChange={(evento) => definirDestino(evento.target.value)} required><option value="">Selecione um responsável</option>{selecao.dados?.map((item) => <option key={item.id} value={item.id}>{item.nome}</option>)}</select></label>{selecao.dados?.length === 0 && <p>Nenhum usuário deste perfil está cadastrado.</p>}</>}
      {erro && <p className="atividade-erro-ficha" role="alert">{erro}</p>}
    </DialogoAtividade>}
  </div>
}
