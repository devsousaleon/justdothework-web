import { useCallback, useState } from 'react'
import { api } from '../../lib/api'
import { useConsulta } from '../../lib/useConsulta'
import { EstadoConsulta, Paginacao } from '../../lib/EstadoConsulta'
import { etapasAtividade } from '../../lib/contratos'

function dataHora(valor: string) { return new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'medium' }).format(new Date(valor)) }

export function HistoricoExecucoes({ atividadeId, somenteProprias = false }: { atividadeId: number; somenteProprias?: boolean }) {
  const [pagina, definirPagina] = useState(1)
  const consulta = useConsulta(useCallback((signal: AbortSignal) => api.execucoes(atividadeId, pagina, signal), [atividadeId, pagina]))
  return <section className="atividade-historico" aria-labelledby="atividade-historico-titulo"><h3 id="atividade-historico-titulo">Histórico de execuções</h3><p>{somenteProprias ? 'Seus períodos nesta tarefa, com início e fim de cada execução.' : 'Quem executou cada etapa, com início e fim de cada período.'}</p>
    <EstadoConsulta carregando={consulta.carregando} erro={consulta.erro} tentarNovamente={consulta.recarregar} />
    {consulta.dados && (consulta.dados.itens.length ? <><div className="atividade-historico-rolagem" role="region" aria-label="Períodos de execução" tabIndex={0}><table><thead><tr><th>Usuário</th><th>Etapa</th><th>Início</th><th>Fim</th></tr></thead><tbody>{consulta.dados.itens.map((execucao) => <tr key={execucao.id}><td>{execucao.usuario}</td><td>{execucao.etapa === null ? 'Não registrada' : etapasAtividade[execucao.etapa]}</td><td><time dateTime={execucao.dataInicio}>{dataHora(execucao.dataInicio)}</time></td><td>{execucao.dataFim ? <time dateTime={execucao.dataFim}>{dataHora(execucao.dataFim)}</time> : <span className="atividade-execucao-aberta">Em execução</span>}</td></tr>)}</tbody></table></div><Paginacao pagina={pagina} total={consulta.dados.total} tamanhoPagina={consulta.dados.tamanhoPagina} aoMudar={definirPagina} /></> : <p className="atividade-historico-vazio">Esta atividade ainda não possui execuções.</p>)}
  </section>
}
