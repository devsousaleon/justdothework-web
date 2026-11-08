import { useCallback, useEffect, useRef, useState } from 'react'
import { DragDropProvider, DragOverlay, useDraggable, useDroppable } from '@dnd-kit/react'
import type { DragEndEvent, DragOverEvent, DragStartEvent } from '@dnd-kit/react'
import { Accessibility, defaultPreset } from '@dnd-kit/dom'
import { IconePrincipal as Icone } from '../principal/IconePrincipal'
import { contarTarefas, transicaoPermitida } from './movimentacao'
import { ehStatusTarefa, nomesStatus } from './tipos'
import type { CategoriaTarefa, StatusTarefa, Tarefa } from './tipos'
import './QuadroTarefas.css'

const colunas: StatusTarefa[] = ['pendente', 'executando', 'pausado']
const classesCategoria: Record<CategoriaTarefa, string> = {
  Interface: 'interface', Cadastros: 'cadastros', Relatórios: 'relatorios', Navegação: 'navegacao',
  Historiador: 'interface', Desenvolvedor: 'cadastros', 'QA Tester': 'relatorios',
}
const iconesColuna = { pendente: 'pendente', executando: 'execucao', pausado: 'pausa' } as const
const descricoesColuna = { pendente: 'Prontas para começar', executando: 'O trabalho está acontecendo', pausado: 'Aguardando o próximo passo' }

const pluginsQuadro = [
  ...defaultPreset.plugins.filter((plugin) => plugin !== Accessibility),
  Accessibility.configure({
    screenReaderInstructions: { draggable: 'Pressione Espaço ou Enter para pegar uma atividade. Use as setas para escolher o destino. Pressione Espaço ou Enter para soltar, ou Escape para cancelar.' },
    announcements: {
      dragstart: ({ operation }: DragStartEvent) => `Atividade ${operation.source?.id} selecionada. Use as setas para escolher o destino.`,
      dragover: ({ operation }: DragOverEvent) => {
        const destino: unknown = operation.target?.data.status
        return ehStatusTarefa(destino) ? `Destino: ${nomesStatus[destino]}.` : 'Fora das colunas do quadro.'
      },
      dragend: ({ canceled }: DragEndEvent) => canceled ? 'Movimentação cancelada.' : 'Arraste encerrado.',
    },
  }),
]

interface AlvoArrasto { status: StatusTarefa; id: string }
interface AvisoQuadro { tipo: 'sucesso' | 'erro' | 'informacao'; texto: string }

function ConteudoCartao({ tarefa }: { tarefa: Tarefa }) {
  return <>
    <span className={`tarefa-categoria tarefa-categoria--${classesCategoria[tarefa.categoria] ?? 'interface'}`}>{tarefa.categoria}</span>
    <h3>{tarefa.nome}</h3>
    <p className="tarefa-descricao">{tarefa.descricao}</p>
    <div className="tarefa-rodape"><span className="tarefa-codigo">{tarefa.id}</span><span className="tarefa-etapa">{tarefa.etapa}</span><span className="tarefa-avatar" title={tarefa.responsavel} aria-label={`Responsável: ${tarefa.responsavel}`}>{tarefa.responsavel.charAt(0)}</span></div>
  </>
}

function CartaoTarefa({ tarefa, indice, indiceOrigem, alvo, origem, aoAbrir }: { tarefa: Tarefa; indice: number; indiceOrigem: number; alvo: AlvoArrasto | null; origem: Tarefa | undefined; aoAbrir: (id: number) => void }) {
  const { ref: refArrasto, handleRef, isDragSource } = useDraggable({
    id: tarefa.id, type: 'tarefa', data: { status: tarefa.status, indice }, disabled: tarefa.podeMover === false,
  })
  const { ref: refDestino } = useDroppable({
    id: tarefa.id, type: 'cartao', accept: 'tarefa', collisionPriority: 3,
    data: { status: tarefa.status, indice, tipo: 'cartao' },
  })
  const conectar = useCallback((elemento: HTMLElement | null) => {
    refArrasto(elemento)
    refDestino(elemento)
  }, [refArrasto, refDestino])
  const recebeArrasto = alvo?.id === tarefa.id && origem?.id !== tarefa.id && origem && transicaoPermitida(origem.status, tarefa.status)
  const inserirDepois = recebeArrasto && origem.status === tarefa.status && indiceOrigem < indice

  return (
    <article ref={conectar} className={`cartao-tarefa ${isDragSource ? 'cartao-tarefa--origem' : ''} ${recebeArrasto ? 'cartao-tarefa--destino' : ''} ${inserirDepois ? 'cartao-tarefa--inserir-depois' : ''}`} aria-label={`${tarefa.id}: ${tarefa.nome}`}>
      <button ref={handleRef} id={`arrastar-${tarefa.id}`} type="button" className="tarefa-arrastador" disabled={tarefa.podeMover === false} title={tarefa.podeMover === false ? 'Movimentação disponível ao responsável da etapa.' : undefined} aria-label={`Arrastar ${tarefa.id}: ${tarefa.nome}`} aria-describedby="ajuda-quadro"><Icone nome="arrastar" /></button>
      <ConteudoCartao tarefa={tarefa} />
      <button type="button" className="tarefa-abrir" onClick={() => aoAbrir(Number(tarefa.id))} aria-label={`Abrir tarefa ${tarefa.id}: ${tarefa.nome}`}>Abrir tarefa<Icone nome="seta" /></button>
    </article>
  )
}

function ColunaTarefas({ status, tarefas, alvo, origem, aoAbrir }: { status: StatusTarefa; tarefas: Tarefa[]; alvo: AlvoArrasto | null; origem: Tarefa | undefined; aoAbrir: (id: number) => void }) {
  const { ref, isDropTarget } = useDroppable({
    id: `coluna-${status}`, type: 'coluna', accept: 'tarefa', collisionPriority: 1,
    data: { status, tipo: 'coluna' },
  })
  const selecionada = isDropTarget || alvo?.status === status
  const bloqueada = !!origem && !transicaoPermitida(origem.status, status)
  const indiceOrigem = tarefas.findIndex((tarefa) => tarefa.id === origem?.id)

  return (
    <section ref={ref} className={`coluna-tarefas coluna-tarefas--${status} ${selecionada ? 'coluna-tarefas--selecionada' : ''} ${selecionada && bloqueada ? 'coluna-tarefas--bloqueada' : ''}`} aria-labelledby={`titulo-coluna-${status}`}>
      <div className="coluna-cabecalho"><div><span className="coluna-situacao"><Icone nome={iconesColuna[status]} /></span><h2 id={`titulo-coluna-${status}`}>{nomesStatus[status]}</h2><span className="coluna-contador" aria-label={`${tarefas.length} atividades`}>{tarefas.length}</span></div><p>{descricoesColuna[status]}</p></div>
      <div className="coluna-lista" role="list" aria-label={`Atividades em ${nomesStatus[status]}`}>
        {tarefas.map((tarefa, indice) => <div key={tarefa.id} role="listitem"><CartaoTarefa tarefa={tarefa} indice={indice} indiceOrigem={indiceOrigem} alvo={alvo} origem={origem} aoAbrir={aoAbrir} /></div>)}
        {tarefas.length === 0 && <div className="coluna-vazia"><Icone nome={iconesColuna[status]} /><strong>Nenhuma atividade por aqui</strong><span>Arraste um cartão para esta coluna.</span></div>}
      </div>
      <div className="coluna-base" aria-hidden="true">{selecionada ? bloqueada ? 'Inicie a execução antes de pausar' : 'Solte aqui para movimentar' : `${tarefas.length} ${tarefas.length === 1 ? 'atividade' : 'atividades'}`}</div>
    </section>
  )
}

export function QuadroTarefas({ tarefas, nomeUsuario, nomeProjeto, aoMover, aoAbrir }: {
  tarefas: Tarefa[]
  nomeUsuario: string
  nomeProjeto: string
  aoMover: (id: string, destino: StatusTarefa, indice: number) => Promise<void>
  aoAbrir: (id: number) => void
}) {
  const [idArrastado, definirIdArrastado] = useState<string | null>(null)
  const [alvo, definirAlvo] = useState<AlvoArrasto | null>(null)
  const [aviso, definirAviso] = useState<AvisoQuadro | null>(null)
  const idParaFoco = useRef<string | null>(null)
  const origem = tarefas.find((tarefa) => tarefa.id === idArrastado)
  const contagens = contarTarefas(tarefas)

  useEffect(() => {
    if (idParaFoco.current) {
      document.getElementById(`arrastar-${idParaFoco.current}`)?.focus({ preventScroll: true })
      idParaFoco.current = null
    }
  }, [tarefas])

  function iniciarArrasto(evento: DragStartEvent) {
    definirIdArrastado(String(evento.operation.source?.id))
    definirAlvo(null)
    definirAviso(null)
  }

  function acompanharArrasto(evento: DragOverEvent) {
    const destino = evento.operation.target
    const status: unknown = destino?.data.status
    definirAlvo(destino && ehStatusTarefa(status) ? { status, id: String(destino.id) } : null)
  }

  async function finalizarArrasto(evento: DragEndEvent) {
    const { source, target } = evento.operation
    definirIdArrastado(null)
    definirAlvo(null)

    if (evento.canceled || !target || !source) {
      definirAviso({ tipo: 'informacao', texto: 'Movimentação cancelada. A atividade permanece na posição anterior.' })
      return
    }

    const tarefa = tarefas.find((item) => item.id === String(source.id))
    const destino: unknown = target.data.status
    if (!tarefa || !ehStatusTarefa(destino) || target.id === source.id) return

    if (!transicaoPermitida(tarefa.status, destino)) {
      definirAviso({ tipo: 'erro', texto: 'Para pausar esta atividade, mova-a primeiro de Pendente para Executando.' })
      return
    }

    const indice = target.data.tipo === 'cartao' && typeof target.data.indice === 'number'
      ? target.data.indice : contagens[destino]
    idParaFoco.current = tarefa.id
    try {
      await aoMover(tarefa.id, destino, indice)
      definirAviso({ tipo: 'sucesso', texto: tarefa.status === destino ? `${tarefa.id} reorganizada nesta sessão.` : `${tarefa.id} movida para ${nomesStatus[destino]}.` })
    } catch (erro) {
      definirAviso({ tipo: 'erro', texto: erro instanceof Error ? erro.message : 'Não foi possível movimentar. Atualize o quadro.' })
    }
  }

  return (
    <section className={`quadro-tarefas ${origem ? 'quadro-tarefas--arrastando' : ''}`} aria-label="Quadro de atividades">
      <div className="quadro-cabecalho"><div className="quadro-projeto"><span><Icone nome="projeto" /></span><div><span className="sobre-titulo">PROJETO EM FOCO</span><h2>{nomeProjeto}</h2></div></div><div className="quadro-contexto"><span>{tarefas.length} atividades abertas</span><span className="quadro-usuario"><i>{nomeUsuario.charAt(0)}</i>{nomeUsuario}</span></div></div>
      <div className="quadro-orientacao"><p id="ajuda-quadro"><Icone nome="arrastar" />Inicie uma pendente disponível para assumi-la. Executando e Pausado permanecem com o responsável.</p><span>Atualização automática do quadro.</span></div>

      <DragDropProvider plugins={pluginsQuadro} onDragStart={iniciarArrasto} onDragOver={acompanharArrasto} onDragEnd={finalizarArrasto}>
        <div className="quadro-rolagem"><div className="quadro-colunas">{colunas.map((status) => <ColunaTarefas key={status} status={status} tarefas={tarefas.filter((tarefa) => tarefa.status === status)} origem={origem} alvo={alvo} aoAbrir={aoAbrir} />)}</div></div>
        <DragOverlay dropAnimation={{ duration: 180, easing: 'ease-out' }}>{(source) => { const tarefa = tarefas.find((item) => item.id === String(source.id)); return tarefa ? <div className="cartao-tarefa cartao-tarefa--fantasma" aria-hidden="true"><ConteudoCartao tarefa={tarefa} /></div> : null }}</DragOverlay>
      </DragDropProvider>

      <div className="quadro-retorno" role={aviso?.tipo === 'erro' ? 'alert' : 'status'} aria-live={aviso?.tipo === 'erro' ? 'assertive' : 'polite'}>
        {aviso ? <p className={`quadro-aviso quadro-aviso--${aviso.tipo}`}><Icone nome={aviso.tipo === 'sucesso' ? 'concluido' : 'pendente'} />{aviso.texto}</p> : <p className="quadro-ajuda-teclado">No teclado: Espaço para pegar, setas para mover e Espaço para soltar. Escape cancela.</p>}
        <span className="quadro-ajuda-movel">Deslize para ver as outras colunas.</span>
      </div>
    </section>
  )
}
