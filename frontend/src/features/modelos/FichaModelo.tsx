import { lazy, Suspense, useEffect, useRef, useState } from 'react'
import type { FormEvent, Ref } from 'react'
import type { CampoModelo, Modelo, TipoModelo } from '../../lib/contratos'
import { api, mensagemErro } from '../../lib/api'
import { IconePrincipal as Icone } from '../principal/IconePrincipal'
import { DialogoUsuario } from '../usuarios/DialogoUsuario'
import { limparHtml, temConteudo } from '../atividades/documento'
import { dadosModelo, validarModelo } from './regras'
import '../usuarios/FichaUsuario.css'

const EditorDocumento = lazy(() => import('../atividades/EditorDescricao'))

export function FichaModelo({ modelo, tipos, campos, carregando, erroAuxiliar, tentarAuxiliares, ativa, tituloRef, aoCancelar, aoConcluir }: {
  modelo: Modelo | null; tipos: readonly TipoModelo[]; campos: readonly CampoModelo[]; carregando: boolean; erroAuxiliar: string
  tentarAuxiliares: () => void; ativa: boolean; tituloRef: Ref<HTMLHeadingElement>; aoCancelar: () => void; aoConcluir: (mensagem: string, excluido?: boolean) => void
}) {
  const [nome, definirNome] = useState(modelo?.descricao ?? '')
  const [tipo, definirTipo] = useState(modelo ? String(modelo.tipoModeloId) : '')
  const [ativo, definirAtivo] = useState(modelo?.ativo ?? true)
  const [htmlEditado, definirHtmlEditado] = useState<string | null>(null)
  const [editor, definirEditor] = useState(false)
  const [erro, definirErro] = useState('')
  const [ocupado, definirOcupado] = useState(false)
  const [dialogo, definirDialogo] = useState<'descartar' | 'excluir' | null>(null)
  const trava = useRef(false)
  const [concluido, definirConcluido] = useState(false)
  const alterado = !concluido && (nome !== (modelo?.descricao ?? '') || tipo !== (modelo ? String(modelo.tipoModeloId) : '') || ativo !== (modelo?.ativo ?? true) || htmlEditado !== null)
  const html = htmlEditado ?? modelo?.documento?.html ?? '<p></p>'
  useEffect(() => {
    if (!ativa || !alterado) return
    const avisar = (evento: BeforeUnloadEvent) => evento.preventDefault()
    window.addEventListener('beforeunload', avisar)
    return () => window.removeEventListener('beforeunload', avisar)
  }, [ativa, alterado])
  function fechar() { definirDialogo(null); definirConcluido(true); aoCancelar() }
  function voltar() { if (!ocupado) { if (alterado) definirDialogo('descartar'); else fechar() } }
  async function gravar(evento: FormEvent) {
    evento.preventDefault()
    if (trava.current || carregando || erroAuxiliar) return
    const falha = validarModelo(nome, tipo, tipos)
    definirErro(falha)
    if (falha) return
    trava.current = true; definirOcupado(true)
    try {
      const dados = dadosModelo(nome, tipo, ativo, htmlEditado, modelo)
      if (modelo) await api.editarModelo(modelo.id, { ...dados, revisao: modelo.revisao })
      else await api.incluirModelo(dados)
      definirConcluido(true)
      aoConcluir(modelo ? 'Modelo de impressão atualizado.' : 'Modelo de impressão incluído.')
    } catch (falha) { definirErro(mensagemErro(falha)) }
    finally { trava.current = false; definirOcupado(false) }
  }
  async function excluir() {
    if (!modelo || trava.current) return
    trava.current = true; definirOcupado(true); definirErro('')
    try { await api.excluirModelo(modelo.id, modelo.revisao); definirConcluido(true); definirDialogo(null); aoConcluir('Modelo de impressão excluído.', true) }
    catch (falha) { definirErro(mensagemErro(falha)) }
    finally { trava.current = false; definirOcupado(false) }
  }
  function baixar() {
    if (!modelo?.texto) return
    const bytes = Uint8Array.from(atob(modelo.texto), (letra) => letra.charCodeAt(0))
    const url = URL.createObjectURL(new Blob([bytes], { type: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document' }))
    const link = document.createElement('a'); link.href = url; link.download = `modelo-${modelo.id}.docx`; link.click()
    window.setTimeout(() => URL.revokeObjectURL(url), 1000)
  }
  return <div onKeyDown={(evento) => { if (evento.key === 'Escape' && !dialogo && !editor) { evento.stopPropagation(); voltar() } }}>
    <div className="usuario-detalhes-navegacao"><button className="usuario-botao-voltar" type="button" disabled={ocupado} onClick={voltar}><Icone nome="voltar" />Voltar à consulta</button><span>Seu filtro continua aqui.</span></div>
    <article className="usuario-ficha" aria-labelledby="titulo-ficha-modelo">
      <header className="usuario-ficha-cabecalho"><span className="usuario-ficha-icone"><Icone nome="modelos" /></span><div><span className="sobre-titulo">{modelo ? `MODELO ${modelo.id}` : 'INCLUSÃO DE MODELO'}</span><p>Um documento para os relatórios da equipe.</p></div><span className="usuario-indicador-inclusao">{modelo ? 'Edição de cadastro' : 'Novo registro'}</span></header>
      <form onSubmit={gravar} noValidate aria-busy={ocupado}>
        <div className="usuario-ficha-conteudo">
          <h2 id="titulo-ficha-modelo" ref={tituloRef} tabIndex={-1}>{modelo ? 'Dados do modelo' : 'Incluir modelo de impressão'}</h2>
          <p className="usuario-orientacao-inclusao">Informe nome e tipo. O documento define o conteúdo do relatório e precisa estar preenchido para imprimir.</p>
          <fieldset className="usuario-campos-inclusao" disabled={ocupado}>
            <label className="usuario-campo usuario-campo--completo">Nome do modelo <span className="usuario-obrigatorio">*</span><input value={nome} required maxLength={50} onChange={(evento) => definirNome(evento.target.value)} autoComplete="off" placeholder="Ex.: Histórico de execuções da equipe" /></label>
            <label className="usuario-campo">Tipo <span className="usuario-obrigatorio">*</span><select value={tipo} required disabled={carregando || Boolean(erroAuxiliar)} onChange={(evento) => definirTipo(evento.target.value)}><option value="">Selecione o tipo</option>{tipos.map((item) => <option key={item.id} value={item.id}>{item.descricao}</option>)}</select></label>
            <label className="modelo-check"><input type="checkbox" checked={ativo} onChange={(evento) => definirAtivo(evento.target.checked)} /><span>Modelo ativo<small>Disponível para impressão no relatório correspondente.</small></span></label>
          </fieldset>
          {carregando && <p className="estado-consulta" role="status">Carregando tipos e campos do modelo…</p>}
          {erroAuxiliar && <div className="usuario-erro-ficha" role="alert">{erroAuxiliar}<button type="button" className="usuario-botao-secundario" onClick={tentarAuxiliares}>Tentar novamente</button></div>}
          {!carregando && !erroAuxiliar && tipos.length === 0 && <p className="usuario-erro-ficha" role="alert">Nenhum tipo de modelo foi encontrado no banco.</p>}
          <section className="modelo-documento" aria-label="Documento do modelo"><header><div><span className="sobre-titulo">CONTEÚDO DA IMPRESSÃO</span><h3>Documento do modelo</h3></div><div>{modelo?.texto && <button type="button" className="usuario-botao-secundario" onClick={baixar}>Baixar original</button>}<button type="button" className="usuario-botao-primario" disabled={ocupado || carregando || Boolean(erroAuxiliar)} onClick={() => definirEditor(true)}>{temConteudo(html) ? 'Editar documento' : 'Criar documento'}</button></div></header>
            {modelo && !modelo.documentoValido && htmlEditado === null ? <p className="usuario-erro-ficha">O documento original contém recursos ou campos incompatíveis. Baixe o original para conferência ou crie um novo conteúdo no editor.</p> : temConteudo(html) ? <div className="modelo-miniatura" dangerouslySetInnerHTML={{ __html: limparHtml(html) }} /> : <p className="modelo-conteudo-vazio">Abra o editor, escreva o modelo e insira os campos do sistema. Por exemplo: Atividade.Nome e Execucao.Usuario.</p>}
            {modelo?.texto && htmlEditado !== null && <p className="modelo-aviso">Ao gravar, o conteúdo editado substituirá o documento anterior. A edição Web usa página A4 e o conteúdo principal; baixe o original para preservar layouts com cabeçalhos ou rodapés.</p>}
          </section>
          {erro && !dialogo && <p className="usuario-erro-ficha" role="alert">{erro}</p>}
        </div>
        <footer className="usuario-ficha-acoes"><div>{modelo && <button type="button" className="usuario-botao-texto usuario-botao-texto--perigo" disabled={ocupado} onClick={() => { definirErro(''); definirDialogo('excluir') }}>Excluir modelo</button>}</div><div><button type="button" className="usuario-botao-secundario" disabled={ocupado} onClick={voltar}>Cancelar</button><button className="usuario-botao-primario" type="submit" disabled={ocupado || carregando || Boolean(erroAuxiliar) || !tipos.length}>{ocupado ? 'Gravando…' : 'Gravar'}</button></div></footer>
      </form>
    </article>
    {editor && ativa && <Suspense fallback={<p role="status">Abrindo editor…</p>}><EditorDocumento titulo="Modelo de impressão" rotuloAplicar="Aplicar documento" html={html} somenteLeitura={false} campos={campos} aoFechar={() => definirEditor(false)} aoAplicar={(valor) => { definirHtmlEditado(valor); definirEditor(false) }} /></Suspense>}
    {dialogo && ativa && <DialogoUsuario titulo={dialogo === 'excluir' ? 'Excluir modelo de impressão?' : 'Descartar alterações?'} confirmar={dialogo === 'excluir' ? 'Excluir modelo' : 'Descartar e voltar'} ocupado={ocupado} aoFechar={() => definirDialogo(null)} aoConfirmar={() => { if (dialogo === 'excluir') void excluir(); else fechar() }}><p>{dialogo === 'excluir' ? `O modelo “${modelo?.descricao}” deixará de estar disponível para novas impressões.` : 'As alterações feitas nesta ficha não serão gravadas.'}</p>{erro && <p role="alert">{erro}</p>}</DialogoUsuario>}
  </div>
}
