using System.ComponentModel.DataAnnotations;

namespace JustDoTheWork.Application.DTOs;

public record ModeloResumoDTO
{
    public int Id { get; init; }
    public string Descricao { get; init; } = string.Empty;
    public int TipoModeloId { get; init; }
    public string TipoModelo { get; init; } = string.Empty;
    public bool Ativo { get; init; }
}
public sealed record ModeloRelatorioDTO : ModeloResumoDTO
{
    public byte[]? Texto { get; init; }
    public string Revisao { get; init; } = string.Empty;
    public DocumentoModeloDTO? Documento { get; init; }
    public bool DocumentoValido { get; init; }
}
public sealed record TipoModeloDTO(int Id, string Descricao);
public sealed record CampoModeloDTO(string Nome, string Grupo, string Rotulo);
public sealed record PaginaModeloDTO(double LarguraMm, double AlturaMm, double MargemSuperiorMm, double MargemDireitaMm, double MargemInferiorMm, double MargemEsquerdaMm);
public sealed record DocumentoModeloDTO(string Html, string Cabecalho, string Rodape, PaginaModeloDTO Pagina);

public class DadosModeloDTO
{
    [Required(ErrorMessage = "Informe o nome do modelo."), StringLength(50, ErrorMessage = "O nome do modelo deve ter até 50 caracteres.")] public string Descricao { get; set; } = string.Empty;
    [Range(1, int.MaxValue, ErrorMessage = "Informe o tipo do modelo.")] public int TipoModeloId { get; set; }
    public bool Ativo { get; set; } = true;
    [MaxLength(10 * 1024 * 1024)] public byte[]? Texto { get; set; }
    [StringLength(4 * 1024 * 1024)] public string? TextoHtml { get; set; }
}
public sealed class CriarModeloDTO : DadosModeloDTO;
public class RevisaoModeloDTO
{
    [Required, StringLength(64, MinimumLength = 64)] public string Revisao { get; set; } = string.Empty;
}
public sealed class EditarModeloDTO : DadosModeloDTO
{
    [Required, StringLength(64, MinimumLength = 64)] public string Revisao { get; set; } = string.Empty;
}
public sealed class FiltroModeloDTO : FiltroPaginadoDTO
{
    [StringLength(50)] public string? Nome { get; set; }
    public bool? Ativo { get; set; }
    [Range(1, int.MaxValue)] public int? TipoModeloId { get; set; }
}
