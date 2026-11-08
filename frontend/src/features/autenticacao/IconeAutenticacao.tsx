type NomeIcone = 'marca' | 'usuario' | 'cadeado' | 'olho' | 'olho-fechado' | 'seta' | 'voltar' | 'erro' | 'sucesso' | 'fechar' | 'chave'

export function IconeAutenticacao({ nome, className = '' }: { nome: NomeIcone; className?: string }) {
  return (
    <svg className={className} width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      {nome === 'marca' && <><path d="m5 12 4.5 4.5L19 7" /><path d="M4 5h7M4 19h12" opacity=".45" /></>}
      {nome === 'usuario' && <><circle cx="12" cy="8" r="3.5" /><path d="M5 20v-2a7 7 0 0 1 14 0v2" /></>}
      {nome === 'cadeado' && <><rect x="5" y="10" width="14" height="11" rx="3" /><path d="M8 10V7a4 4 0 0 1 8 0v3M12 14v3" /></>}
      {nome === 'olho' && <><path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12Z" /><circle cx="12" cy="12" r="3" /></>}
      {nome === 'olho-fechado' && <><path d="m3 3 18 18M10.6 5.1A12 12 0 0 1 12 5c6.5 0 10 7 10 7a18 18 0 0 1-3.2 4M6.2 6.2A21 21 0 0 0 2 12s3.5 7 10 7a12 12 0 0 0 5.2-1.2M9.9 9.9a3 3 0 0 0 4.2 4.2" /></>}
      {nome === 'seta' && <><path d="M4 12h15m-6-6 6 6-6 6" /></>}
      {nome === 'voltar' && <><path d="M20 12H5m6-6-6 6 6 6" /></>}
      {nome === 'erro' && <><circle cx="12" cy="12" r="9" /><path d="M12 7v6m0 4h.01" /></>}
      {nome === 'sucesso' && <><circle cx="12" cy="12" r="9" /><path d="m8 12 3 3 5-6" /></>}
      {nome === 'fechar' && <path d="m6 6 12 12M18 6 6 18" />}
      {nome === 'chave' && <><circle cx="8" cy="9" r="5" /><path d="m12 12 8 8m-3-3 3-3m-6 0 3-3" /></>}
    </svg>
  )
}
