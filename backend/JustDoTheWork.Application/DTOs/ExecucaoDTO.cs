using System.ComponentModel.DataAnnotations;
using JustDoTheWork.Domain;

namespace JustDoTheWork.Application.DTOs;

public sealed record ExecucaoDTO
{
    public int Id { get; init; }
    public int AtividadeId { get; init; }
    public string Atividade { get; init; } = string.Empty;
    public DateTime DataInicio { get; init; }
    public DateTime? DataFim { get; init; }
    public int? UsuarioId { get; init; }
    public string Usuario { get; init; } = "Autoria não registrada";
    public EtapaAtividade? Etapa { get; init; }
}
public sealed class FiltroPesquisaExecucaoDTO : FiltroPaginadoDTO, IValidatableObject
{
    [Range(1, int.MaxValue)] public int? AtividadeId { get; set; }
    [Range(1, int.MaxValue)] public int? ProjetoId { get; set; }
    public DateOnly? DataInicio { get; set; }
    public DateOnly? DataFim { get; set; }
    [EnumDataType(typeof(EtapaAtividade))] public EtapaAtividade? Etapa { get; set; }
    [Range(1, int.MaxValue)] public int? UsuarioId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DataInicio > DataFim)
            yield return new ValidationResult("A data de início deve ser anterior ou igual à data de fim.", [nameof(DataInicio)]);
        var minimoSqlServer = new DateOnly(1753, 1, 1);
        if (DataInicio < minimoSqlServer || DataFim < minimoSqlServer)
            yield return new ValidationResult("Informe datas a partir de 01/01/1753.", [nameof(DataInicio), nameof(DataFim)]);
    }
}
