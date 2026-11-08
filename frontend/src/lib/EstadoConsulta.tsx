export function EstadoConsulta({ carregando, erro, tentarNovamente }: { carregando: boolean; erro: string; tentarNovamente: () => void }) {
  if (carregando) return <p className="estado-consulta" role="status">Carregando dados…</p>
  if (erro) return <div className="estado-consulta estado-consulta--erro" role="alert"><p>{erro}</p><button type="button" onClick={tentarNovamente}>Tentar novamente</button></div>
  return null
}

export function Paginacao({ pagina, total, tamanhoPagina, aoMudar }: { pagina: number; total: number; tamanhoPagina: number; aoMudar: (pagina: number) => void }) {
  if (total <= tamanhoPagina) return null
  return <nav className="paginacao-consulta" aria-label="Páginas da consulta"><button type="button" disabled={pagina <= 1} onClick={() => aoMudar(pagina - 1)}>Anterior</button><span>Página {pagina} de {Math.ceil(total / tamanhoPagina)}</span><button type="button" disabled={pagina * tamanhoPagina >= total} onClick={() => aoMudar(pagina + 1)}>Próxima</button></nav>
}
