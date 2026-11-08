export type NomeIconePrincipal = 'visao-geral' | 'atividades' | 'usuarios' | 'modelos' | 'tarefas' | 'relatorio' | 'recolher' | 'expandir' | 'menu' | 'fechar' | 'sair' | 'seta' | 'projeto' | 'calendario' | 'concluido' | 'execucao' | 'pausa' | 'pendente' | 'marca' | 'arrastar' | 'buscar' | 'filtro' | 'voltar' | 'adicionar' | 'limpar' | 'sol' | 'lua'

export function IconePrincipal({ nome, className = '' }: { nome: NomeIconePrincipal; className?: string }) {
  return (
    <svg className={className} width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      {nome === 'visao-geral' && <><rect x="3" y="3" width="7" height="7" rx="2" /><rect x="14" y="3" width="7" height="7" rx="2" /><rect x="3" y="14" width="7" height="7" rx="2" /><rect x="14" y="14" width="7" height="7" rx="2" /></>}
      {nome === 'atividades' && <><rect x="5" y="5" width="14" height="16" rx="2" /><rect x="9" y="3" width="6" height="4" rx="1" /><path d="m8 12 1.5 1.5L12 11m-4 6h7m0-5h1" /></>}
      {nome === 'usuarios' && <><circle cx="9" cy="8" r="3" /><path d="M3 21v-2a6 6 0 0 1 12 0v2m1-17a3 3 0 0 1 0 6m2 5a5 5 0 0 1 3 4v2" /></>}
      {nome === 'modelos' && <><path d="M14 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V9Zm0 0v6h6M8 13h8m-8 4h5" /></>}
      {nome === 'tarefas' && <><rect x="3" y="4" width="18" height="16" rx="3" /><path d="M9 4v16m6-16v16M6 8v4m6-4v7m6-7v2" /></>}
      {nome === 'relatorio' && <><path d="M4 3v16a2 2 0 0 0 2 2h15M8 16v-4m5 4V7m5 9V4" /></>}
      {nome === 'recolher' && <><rect x="3" y="4" width="18" height="16" rx="3" /><path d="M9 4v16m7-11-3 3 3 3" /></>}
      {nome === 'expandir' && <><rect x="3" y="4" width="18" height="16" rx="3" /><path d="M9 4v16m4-11 3 3-3 3" /></>}
      {nome === 'menu' && <path d="M4 6h16M4 12h16M4 18h16" />}
      {nome === 'fechar' && <path d="m6 6 12 12M18 6 6 18" />}
      {nome === 'sair' && <><path d="M9 4H5a2 2 0 0 0-2 2v12a2 2 0 0 0 2 2h4m5-13 5 5-5 5m-6-5h13" /></>}
      {nome === 'seta' && <path d="M4 12h16m-5-5 5 5-5 5" />}
      {nome === 'voltar' && <path d="M20 12H4m5-5-5 5 5 5" />}
      {nome === 'adicionar' && <path d="M12 5v14M5 12h14" />}
      {nome === 'limpar' && <path d="m7 21-4-4a2 2 0 0 1 0-3L14 3a2 2 0 0 1 3 0l4 4a2 2 0 0 1 0 3L10 21ZM8 9l7 7M7 21h14" />}
      {nome === 'buscar' && <><circle cx="10.5" cy="10.5" r="6.5" /><path d="m16 16 5 5" /></>}
      {nome === 'filtro' && <><path d="M4 6h16M7 12h10m-7 6h4" /><circle cx="8" cy="6" r="2" fill="currentColor" stroke="none" /><circle cx="15" cy="12" r="2" fill="currentColor" stroke="none" /></>}
      {nome === 'projeto' && <path d="M3 8V6a2 2 0 0 1 2-2h5l2 3h7a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2Zm0 2h18" />}
      {nome === 'calendario' && <><rect x="3" y="5" width="18" height="16" rx="3" /><path d="M7 3v4m10-4v4M3 11h18m-13 5h2m4 0h2" /></>}
      {nome === 'concluido' && <><circle cx="12" cy="12" r="9" /><path d="m8 12 3 3 5-6" /></>}
      {nome === 'execucao' && <><circle cx="12" cy="12" r="9" /><path d="m10 8 6 4-6 4Z" /></>}
      {nome === 'pausa' && <><circle cx="12" cy="12" r="9" /><path d="M10 8v8m4-8v8" /></>}
      {nome === 'pendente' && <><circle cx="12" cy="12" r="9" /><path d="M12 7v5l3 2" /></>}
      {nome === 'marca' && <><path d="m5 12 4.5 4.5L19 7" /><path d="M4 5h7M4 19h12" opacity=".45" /></>}
      {nome === 'sol' && <><circle cx="12" cy="12" r="4" /><path d="M12 2v2m0 16v2M2 12h2m16 0h2M5 5l1.5 1.5m11 11L19 19M5 19l1.5-1.5m11-11L19 5" /></>}
      {nome === 'lua' && <path d="M20.8 13.1A9 9 0 0 1 10.9 3.2 9 9 0 1 0 20.8 13.1Z" />}
      {nome === 'arrastar' && <>{[7, 12, 17].map((y) => <g key={y}><circle cx="9" cy={y} r=".8" /><circle cx="15" cy={y} r=".8" /></g>)}</>}
    </svg>
  )
}
