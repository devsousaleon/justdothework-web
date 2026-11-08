import { useEffect, useRef, useState } from 'react'
import type { ReactNode } from 'react'
import type { CampoModelo } from '../../lib/contratos'
import { createPortal } from 'react-dom'
import { EditorContent, useEditor, useEditorState } from '@tiptap/react'
import StarterKit from '@tiptap/starter-kit'
import { TextStyleKit } from '@tiptap/extension-text-style'
import TextAlign from '@tiptap/extension-text-align'
import { TableKit } from '@tiptap/extension-table'
import Image from '@tiptap/extension-image'
import { limparHtml, temConteudo } from './documento'
import './EditorDescricao.css'

export default function EditorDescricao({ html, somenteLeitura, aoAplicar, aoFechar, titulo = 'Descrição da atividade', rotuloAplicar = 'Aplicar descrição', campos = [] }: {
  html: string; somenteLeitura: boolean; aoAplicar: (html: string) => void; aoFechar: () => void
  titulo?: string; rotuloAplicar?: string; campos?: readonly CampoModelo[]
}) {
  const dialogo = useRef<HTMLDialogElement>(null)
  const arquivoImagem = useRef<HTMLInputElement>(null)
  const [erro, definirErro] = useState('')
  const editor = useEditor({
    extensions: [StarterKit.configure({ heading: { levels: [1, 2, 3] }, link: { openOnClick: false } }),
      TextStyleKit, TextAlign.configure({ types: ['heading', 'paragraph'] }), TableKit.configure({ table: { resizable: true } }), Image.configure({ allowBase64: true })],
    content: html, editable: !somenteLeitura, immediatelyRender: false, shouldRerenderOnTransaction: false,
    editorProps: { attributes: { role: 'textbox', 'aria-label': 'Conteúdo da descrição', 'aria-multiline': 'true', spellcheck: 'true' }, transformPastedHTML: limparHtml },
  })
  const estado = useEditorState({ editor, selector: ({ editor: atual }) => atual ? {
    negrito: atual.isActive('bold'), italico: atual.isActive('italic'), sublinhado: atual.isActive('underline'), tachado: atual.isActive('strike'),
    marcadores: atual.isActive('bulletList'), numeracao: atual.isActive('orderedList'), tabela: atual.isActive('table'),
    alinhamento: atual.getAttributes('paragraph').textAlign ?? atual.getAttributes('heading').textAlign ?? 'left',
    fonte: atual.getAttributes('textStyle').fontFamily ?? 'Calibri', tamanho: atual.getAttributes('textStyle').fontSize ?? '12pt',
    cor: atual.getAttributes('textStyle').color ?? '#202b40', destaque: atual.getAttributes('textStyle').backgroundColor,
    titulo: atual.isActive('heading') ? String(atual.getAttributes('heading').level) : '0',
    palavras: atual.getText().trim() ? atual.getText().trim().split(/\s+/).length : 0,
    desfazer: atual.can().undo(), refazer: atual.can().redo(),
  } : null })

  useEffect(() => {
    const elemento = dialogo.current
    const foco = document.activeElement instanceof HTMLElement ? document.activeElement : null
    const overflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    elemento?.showModal()
    return () => { elemento?.close(); document.body.style.overflow = overflow; foco?.focus({ preventScroll: true }) }
  }, [])

  function botao(nome: string, conteudo: ReactNode, executar: () => void, ativo = false, desabilitado = false) {
    return <button type="button" title={nome} aria-label={nome} aria-pressed={ativo} disabled={somenteLeitura || desabilitado || !editor} className={ativo ? 'editor-controle editor-controle--ativo' : 'editor-controle'} onMouseDown={(evento) => evento.preventDefault()} onClick={executar}>{conteudo}</button>
  }

  async function inserirImagem(arquivo?: File) {
    if (!arquivo || !editor) return
    if (!['image/png', 'image/jpeg'].includes(arquivo.type) || arquivo.size > 2 * 1024 * 1024) { definirErro('Escolha uma imagem PNG ou JPEG de até 2 MB.'); return }
    const leitor = new FileReader()
    leitor.onload = () => { if (typeof leitor.result === 'string') editor.chain().focus().setImage({ src: leitor.result, alt: arquivo.name }).run() }
    leitor.onerror = () => definirErro('Não foi possível abrir a imagem.')
    leitor.readAsDataURL(arquivo)
    definirErro('')
  }
  function selecionarImagem() { arquivoImagem.current?.click() }

  return createPortal(<dialog ref={dialogo} className="editor-descricao-modal" aria-labelledby="editor-descricao-titulo" onKeyDown={(evento) => evento.stopPropagation()} onCancel={(evento) => { evento.preventDefault(); aoFechar() }}>
    <header className="editor-descricao-cabecalho"><div><span className="editor-simbolo">W</span><div><h2 id="editor-descricao-titulo">{titulo}</h2><p>{somenteLeitura ? 'Visualização do documento' : 'Suas alterações serão aplicadas à ficha antes de gravar.'}</p></div></div><div className="editor-descricao-acoes"><button type="button" className="atividade-botao-secundario" onClick={aoFechar}>{somenteLeitura ? 'Fechar' : 'Cancelar edição'}</button>{!somenteLeitura && <button type="button" className="atividade-botao-primario" disabled={!editor} onClick={() => { if (editor) aoAplicar(temConteudo(editor.getHTML()) ? limparHtml(editor.getHTML()) : '<p></p>') }}>{rotuloAplicar}</button>}</div></header>
    <div className="editor-faixa"><span>Página inicial</span><small>Documento</small></div>
    <div className="editor-ferramentas" role="group" aria-label="Formatação do texto">
      <div className="editor-grupo"><div className="editor-grupo-controles">
        {botao('Desfazer', '↶', () => editor?.chain().focus().undo().run(), false, !estado?.desfazer)}
        {botao('Refazer', '↷', () => editor?.chain().focus().redo().run(), false, !estado?.refazer)}
      </div><small>Histórico</small></div>
      <div className="editor-grupo editor-grupo--fonte"><div className="editor-grupo-controles">
        <select aria-label="Fonte do texto" value={estado?.fonte ?? 'Calibri'} disabled={somenteLeitura} onChange={(evento) => editor?.chain().focus().setFontFamily(evento.target.value).run()}>{['Calibri', 'Arial', 'Segoe UI', 'Times New Roman', 'Georgia', 'Courier New'].map((fonte) => <option key={fonte}>{fonte}</option>)}</select>
        <select aria-label="Tamanho da fonte" value={estado?.tamanho ?? '12pt'} disabled={somenteLeitura} onChange={(evento) => editor?.chain().focus().setFontSize(evento.target.value).run()}>{[8, 10, 11, 12, 14, 16, 18, 20, 24, 28, 32, 36, 48, 72].map((tamanho) => <option key={tamanho} value={`${tamanho}pt`}>{tamanho}</option>)}</select>
      </div><div className="editor-grupo-controles">
        {botao('Negrito', <strong>B</strong>, () => editor?.chain().focus().toggleBold().run(), estado?.negrito)}
        {botao('Itálico', <i>I</i>, () => editor?.chain().focus().toggleItalic().run(), estado?.italico)}
        {botao('Sublinhado', <u>U</u>, () => editor?.chain().focus().toggleUnderline().run(), estado?.sublinhado)}
        {botao('Tachado', <s>S</s>, () => editor?.chain().focus().toggleStrike().run(), estado?.tachado)}
        <label className="editor-cor" title="Cor do texto"><span>A</span><input type="color" aria-label="Cor do texto" disabled={somenteLeitura} value={/^#[a-f\d]{6}$/i.test(estado?.cor ?? '') ? estado!.cor : '#202b40'} onChange={(evento) => editor?.chain().focus().setColor(evento.target.value).run()} /></label>
        {botao('Marca-texto', <mark>A</mark>, () => estado?.destaque ? editor?.chain().focus().unsetBackgroundColor().run() : editor?.chain().focus().setBackgroundColor('#fff2a8').run(), Boolean(estado?.destaque))}
      </div><small>Fonte</small></div>
      <div className="editor-grupo"><div className="editor-grupo-controles">
        {botao('Lista com marcadores', '• ≡', () => editor?.chain().focus().toggleBulletList().run(), estado?.marcadores)}
        {botao('Lista numerada', '1. ≡', () => editor?.chain().focus().toggleOrderedList().run(), estado?.numeracao)}
        {botao('Diminuir recuo da lista', '⇤', () => editor?.chain().focus().liftListItem('listItem').run())}
        {botao('Aumentar recuo da lista', '⇥', () => editor?.chain().focus().sinkListItem('listItem').run())}
      </div><div className="editor-grupo-controles">{(['left', 'center', 'right', 'justify'] as const).map((alinhamento, indice) => <span key={alinhamento}>{botao(['Alinhar à esquerda', 'Centralizar', 'Alinhar à direita', 'Justificar'][indice], <span className={`editor-alinhamento editor-alinhamento--${alinhamento}`}><i /><i /><i /></span>, () => editor?.chain().focus().setTextAlign(alinhamento).run(), estado?.alinhamento === alinhamento)}</span>)}</div><small>Parágrafo</small></div>
      <div className="editor-grupo"><div className="editor-grupo-controles"><select aria-label="Estilo do parágrafo" disabled={somenteLeitura} value={estado?.titulo ?? '0'} onChange={(evento) => { const nivel = Number(evento.target.value); if (nivel === 0) editor?.chain().focus().setParagraph().run(); else editor?.chain().focus().setHeading({ level: nivel as 1 | 2 | 3 }).run() }}><option value="0">Normal</option><option value="1">Título 1</option><option value="2">Título 2</option><option value="3">Título 3</option></select></div><div className="editor-grupo-controles">{botao('Limpar formatação', 'Tₓ', () => editor?.chain().focus().unsetAllMarks().clearNodes().run())}</div><small>Estilos</small></div>
      <div className="editor-grupo"><div className="editor-grupo-controles">
        {botao('Inserir tabela', '▦', () => editor?.chain().focus().insertTable({ rows: 3, cols: 3, withHeaderRow: true }).run())}
        <button type="button" className="editor-controle" title="Inserir imagem" aria-label="Inserir imagem" disabled={somenteLeitura || !editor} onClick={selecionarImagem}>▧</button>
        <input ref={arquivoImagem} className="somente-leitor" type="file" accept="image/png,image/jpeg" onChange={(evento) => { void inserirImagem(evento.target.files?.[0]); evento.target.value = '' }} />
      </div>{estado?.tabela && <div className="editor-grupo-controles">{botao('Adicionar linha à tabela', '+ linha', () => editor?.chain().focus().addRowAfter().run())}{botao('Adicionar coluna à tabela', '+ coluna', () => editor?.chain().focus().addColumnAfter().run())}{botao('Excluir tabela', 'Remover', () => editor?.chain().focus().deleteTable().run())}</div>}<small>Inserir</small></div>
    </div>
    {campos.length > 0 && <div className="editor-campos-modelo"><label>Inserir campo do sistema <select aria-label="Campo de objeto do modelo" value="" disabled={somenteLeitura || !editor} onChange={(evento) => { if (evento.target.value) editor?.chain().focus().insertContent({ type: 'text', text: `{{${evento.target.value}}}` }).run() }}><option value="">Selecione um campo…</option>{Array.from(new Set(campos.map((campo) => campo.grupo))).map((grupo) => <optgroup key={grupo} label={grupo}>{campos.filter((campo) => campo.grupo === grupo).map((campo) => <option key={campo.nome} value={campo.nome}>{campo.rotulo}</option>)}</optgroup>)}</select></label><small>Usuario: quem emite o relatório. Execucao.Usuario: quem executou a atividade.</small></div>}
    {erro && <p className="editor-erro" role="alert">{erro}</p>}
    <div className="editor-superficie"><div className="editor-regua" aria-hidden="true">{Array.from({ length: 17 }, (_, indice) => <span key={indice}>{indice}</span>)}</div><div className="editor-papel"><EditorContent editor={editor} /></div></div>
    <footer className="editor-barra-status"><span>{estado?.palavras ?? 0} palavras · Português (Brasil)</span><span>{somenteLeitura ? 'Somente leitura' : 'Alterações ainda não gravadas'}<span>100%</span></span></footer>
  </dialog>, document.body)
}
