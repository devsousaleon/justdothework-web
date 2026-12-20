using System.ComponentModel.DataAnnotations;

namespace JustDoTheWork.Application.DTOs;

public sealed record ProjetoDTO(int Id, string Nome);
public sealed class SalvarProjetoDTO
{
    [Required, StringLength(50)] public string Nome { get; set; } = string.Empty;
}
public sealed class FiltroPesquisaProjetoDTO : FiltroPaginadoDTO
{
    [StringLength(50)] public string? Nome { get; set; }
}
