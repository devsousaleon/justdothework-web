import type { ImpressaoExecucoes } from '../../lib/contratos.ts'

const escapar = (texto: string) => texto.replace(/[&<>"']/g, (letra) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[letra]!)

// Os fragmentos são produzidos e escapados pelo servidor; a moldura não carrega recursos externos.
export function documentoImpressao(dados: ImpressaoExecucoes) {
  const p = dados.pagina
  const medidas = [p.larguraMm, p.alturaMm, p.margemSuperiorMm, p.margemDireitaMm, p.margemInferiorMm, p.margemEsquerdaMm]
  if (medidas.some((medida) => !Number.isFinite(medida) || medida < 0 || medida > 900)) throw new Error('As medidas do modelo são inválidas.')
  if (p.larguraMm < 50 || p.alturaMm < 50 || p.margemEsquerdaMm + p.margemDireitaMm >= p.larguraMm || p.margemSuperiorMm + p.margemInferiorMm >= p.alturaMm) throw new Error('As margens do modelo são inválidas.')
  return `<!doctype html><html lang="pt-BR"><head><meta charset="utf-8"><meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src data:; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'"><title>${escapar(dados.nomeModelo)}</title><style>
*{box-sizing:border-box}body{margin:0;color:#202b40;font:12pt/1.35 Calibri,Arial,sans-serif}p{margin:0 0 8pt;white-space:pre-wrap;overflow-wrap:anywhere}img{max-width:100%;height:auto}table{border-collapse:collapse}td{overflow-wrap:anywhere}.folha{width:100%;table-layout:fixed}.folha>thead{display:table-header-group}.folha>tfoot{display:table-footer-group}.folha>tbody>tr>td,.folha>thead>tr>td,.folha>tfoot>tr>td{padding:0;border:0}.cabecalho:not(:empty){padding-bottom:10mm}.rodape:not(:empty){padding-top:8mm}.quebra-pagina{break-after:page;border:0}a{color:inherit;text-decoration:none}section.registro{break-after:page}section.registro:last-child{break-after:auto}
@page{size:${p.larguraMm}mm ${p.alturaMm}mm;margin:${p.margemSuperiorMm}mm ${p.margemDireitaMm}mm ${p.margemInferiorMm}mm ${p.margemEsquerdaMm}mm}
@media screen{body{background:#dce2ec;padding:20px}.registro{width:${p.larguraMm}mm;min-height:${p.alturaMm}mm;padding:${p.margemSuperiorMm}mm ${p.margemDireitaMm}mm ${p.margemInferiorMm}mm ${p.margemEsquerdaMm}mm;background:#fff;box-shadow:0 3px 15px #243c5a26;margin:0 auto 20px}}
@media print{html,body{background:#fff}body{-webkit-print-color-adjust:exact;print-color-adjust:exact}tr{break-inside:avoid}.folha>tbody>tr{break-inside:auto}section.registro{margin:0;padding:0}}
</style></head><body>${dados.registros.map((registro) => `<section class="registro"><table class="folha"><thead><tr><td><div class="cabecalho">${registro.cabecalho}</div></td></tr></thead><tfoot><tr><td><div class="rodape">${registro.rodape}</div></td></tr></tfoot><tbody><tr><td>${registro.html}</td></tr></tbody></table></section>`).join('')}</body></html>`
}

export function alternarSelecao(selecionados: readonly number[], ids: readonly number[], marcar: boolean) {
  const resultado = marcar ? Array.from(new Set([...selecionados, ...ids])) : selecionados.filter((id) => !ids.includes(id))
  if (resultado.length > 100) throw new Error('Selecione até 100 execuções por impressão.')
  return resultado
}
