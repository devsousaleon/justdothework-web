using System.ComponentModel.DataAnnotations;
using JustDoTheWork.Domain.Entities;

namespace JustDoTheWork.Application.DTOs;

public sealed class SolicitarImpressaoDTO
{
    [Required(ErrorMessage = "Selecione as execuções para imprimir."), MinLength(1, ErrorMessage = "Selecione pelo menos uma execução para imprimir."), MaxLength(100, ErrorMessage = "Selecione até 100 execuções por impressão.")] public int[] ExecucaoIds { get; set; } = [];
    [Range(1, int.MaxValue, ErrorMessage = "Selecione um modelo válido.")] public int? ModeloId { get; set; }
}
public sealed record RegistroImpressaoDTO(Execucao Execucao, Atividade Atividade, Projeto? Projeto, string Executor, string Responsavel);
public sealed record DadosImpressaoDTO(ModeloResumoDTO Modelo, DocumentoModeloDTO Documento, UsuarioDTO Emissor, IReadOnlyList<RegistroImpressaoDTO> Registros);
public sealed record ImpressaoExecucoesDTO(string NomeModelo, PaginaModeloDTO Pagina, IReadOnlyList<DocumentoModeloDTO> Registros);
