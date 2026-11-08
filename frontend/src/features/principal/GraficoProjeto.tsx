import { IconePrincipal as Icone } from './IconePrincipal'
import type { ProjetoPainel } from '../../lib/contratos'
import { statusAtividade } from '../../lib/contratos'

export function GraficoProjeto({ nomeUsuario, projeto }: { nomeUsuario: string; projeto: ProjetoPainel | null }) {
  const quantidade = (status: number) => projeto?.situacoes.find((item) => item.status === status)?.quantidade ?? 0
  const total = projeto?.situacoes.reduce((soma, item) => soma + item.quantidade, 0) ?? 0
  const concluidos = quantidade(6)
  const progresso = total ? Math.round(concluidos / total * 100) : 0
  const circunferencia = 2 * Math.PI * 34
  const maximo = Math.max(1, ...Object.keys(statusAtividade).map((status) => quantidade(Number(status))))

  return (
    <section className="painel-resumo painel-projeto" aria-labelledby="titulo-projeto">
      <div className="titulo-painel"><div><span className="sobre-titulo">PASSO A PASSO</span><h2 id="titulo-projeto">Seu progresso no projeto</h2></div><span className="icone-painel"><Icone nome="relatorio" /></span></div>
      {!projeto ? <p className="estado-consulta">Nenhuma atividade vinculada a você para apresentar o progresso.</p> : <>
        <div className="projeto-em-foco"><Icone nome="projeto" /><span>{projeto.nome}</span><span className="projeto-situacao"><i />Seu projeto em foco</span></div>
        <div className="projeto-numeros">
          <div><p className="numero-concluidos">{concluidos}<span> / {total}</span></p><p className="rotulo-concluidos">atividades finalizadas sob sua responsabilidade</p><span className="projeto-autor"><span className="mini-avatar">{nomeUsuario.charAt(0)}</span>{nomeUsuario}</span></div>
          <div className="anel-progresso" role="img" aria-label={`${progresso}% das suas atividades neste projeto estão finalizadas`}>
            <svg viewBox="0 0 84 84" aria-hidden="true"><circle cx="42" cy="42" r="34" className="anel-fundo" /><circle cx="42" cy="42" r="34" className="anel-valor" strokeDasharray={`${circunferencia * progresso / 100} ${circunferencia}`} /></svg>
            <span><strong>{progresso}<small>%</small></strong><small>finalizado</small></span>
          </div>
        </div>
        <figure className="grafico-casos">
          <figcaption><span>Suas atividades por status</span><span className="legenda-grafico"><i />Quantidade</span></figcaption>
          <svg viewBox="0 0 480 176" role="img" aria-labelledby="titulo-grafico descricao-grafico">
            <title id="titulo-grafico">Atividades atualmente vinculadas a {nomeUsuario}</title>
            <desc id="descricao-grafico">{Object.entries(statusAtividade).map(([status, nome]) => `${nome}: ${quantidade(Number(status))}`).join('. ')}</desc>
            <defs><linearGradient id="gradiente-casos" x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stopColor="#7298fb" /><stop offset="100%" stopColor="#4666c1" stopOpacity=".65" /></linearGradient></defs>
            {[0, .5, 1].map((fracao) => <g key={fracao} className="linha-grafico"><line x1="8" x2="473" y1={140 - fracao * 110} y2={140 - fracao * 110} /></g>)}
            {Object.entries(statusAtividade).map(([status, nome], indice) => {
              const valor = quantidade(Number(status))
              const altura = valor / maximo * 110
              return <g key={status} className="coluna-grafico"><rect x={26 + indice * 77} y={140 - altura} width="36" height={altura} rx="6" fill="url(#gradiente-casos)" /><text className="valor-coluna" x={44 + indice * 77} y={130 - altura} textAnchor="middle">{valor}</text><text className="dia-coluna" x={44 + indice * 77} y="165" textAnchor="middle">{nome}</text></g>
            })}
          </svg>
        </figure>
        <div className="situacoes-projeto" aria-label="Distribuição das suas atividades no projeto">
          {[{ classe: 'concluido', status: 6, nome: 'Finalizadas' }, { classe: 'execucao', status: 3, nome: 'Em execução' }, { classe: 'pausado', status: 4, nome: 'Pausadas' }, { classe: 'pendente', status: 2, nome: 'Pendentes' }].map((situacao) => <div key={situacao.classe}><span className={`ponto-situacao ponto-situacao--${situacao.classe}`} /><strong>{quantidade(situacao.status)}</strong><span>{situacao.nome}</span></div>)}
        </div>
      </>}
    </section>
  )
}
