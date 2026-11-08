using System.ComponentModel.DataAnnotations;
using JustDoTheWork.Entity;

namespace JustDoTheWork.DTO;

public sealed record AtividadeDTO(int Id, string Nome, byte[]? Descricao, StatusAtividade Status,
    DateTime DataCriacao, DateTime? DataFinalizacao, int? ProjetoId, string Projeto,
    EtapaAtividade Etapa, int? UsuarioResponsavelId, string Responsavel)
{
    public bool TemExecucoes { get; init; }
    public string Revisao { get; init; } = string.Empty;
    public string? DescricaoHtml { get; init; }
    public bool DescricaoValida { get; init; }
    public int? UltimoDesenvolvedorId { get; init; }
    public bool RetornoExclusivo { get; init; }
}
public sealed record ResultadoPesquisaAtividadeDTO(int Id, string Nome, StatusAtividade Status,
    int? ProjetoId, string Projeto, DateTime DataCriacao, EtapaAtividade Etapa,
    int? UsuarioResponsavelId, string Responsavel)
{
    public bool RetornoExclusivo { get; init; }
}

public class DadosAtividadeDTO
{
    [Required(ErrorMessage = "É necessário informar o nome da atividade."), StringLength(50, ErrorMessage = "O nome da atividade deve ter até 50 caracteres.")] public string Nome { get; set; } = string.Empty;
    [MaxLength(10 * 1024 * 1024)] public byte[]? Descricao { get; set; }
    // Quando omitido, os bytes originais são preservados pelo cliente; string vazia limpa o documento.
    [StringLength(4 * 1024 * 1024)] public string? DescricaoHtml { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "É necessário vincular a atividade a um projeto.")] public int ProjetoId { get; set; }
}
public sealed class CriarAtividadeDTO : DadosAtividadeDTO
{
    [Range(1, int.MaxValue)] public int? UsuarioResponsavelId { get; set; }
}

// A versão usa os mesmos campos de concorrência do desktop, sem exigir novas colunas.
public class VersaoAtividadeDTO
{
    [EnumDataType(typeof(StatusAtividade))] public required StatusAtividade StatusAtual { get; set; }
    [EnumDataType(typeof(EtapaAtividade))] public required EtapaAtividade EtapaAtual { get; set; }
    [Range(1, int.MaxValue)] public int? UsuarioResponsavelAtualId { get; set; }
    [StringLength(64)] public string? Revisao { get; set; }
}
public sealed class EditarAtividadeDTO : DadosAtividadeDTO
{
    [Required] public VersaoAtividadeDTO Versao { get; set; } = null!;
}
public sealed class AlterarStatusAtividadeDTO : VersaoAtividadeDTO
{
    [EnumDataType(typeof(StatusAtividade))] public required StatusAtividade NovoStatus { get; set; }
}
public sealed class AvancarAtividadeDTO : DadosAtividadeDTO
{
    [Required] public VersaoAtividadeDTO Versao { get; set; } = null!;
    [Range(1, int.MaxValue)] public int? UsuarioDestinoId { get; set; }
}
public sealed class VincularResponsavelDTO : VersaoAtividadeDTO
{
    [Range(1, int.MaxValue)] public int UsuarioResponsavelId { get; set; }
}
public sealed class DevolverDesenvolvedorDTO : DadosAtividadeDTO
{
    [Required] public VersaoAtividadeDTO Versao { get; set; } = null!;
}
public sealed class FiltroPesquisaAtividadeDTO : FiltroPaginadoDTO, IValidatableObject
{
    [StringLength(50)] public string? Nome { get; set; }
    [EnumDataType(typeof(StatusAtividade))] public StatusAtividade? Status { get; set; }
    [Range(1, int.MaxValue)] public int? ProjetoId { get; set; }
    public DateOnly? DataInicioCriacao { get; set; }
    public DateOnly? DataFimCriacao { get; set; }
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DataInicioCriacao > DataFimCriacao)
            yield return new ValidationResult("A data inicial deve ser anterior ou igual à final.", [nameof(DataInicioCriacao)]);
    }
}
