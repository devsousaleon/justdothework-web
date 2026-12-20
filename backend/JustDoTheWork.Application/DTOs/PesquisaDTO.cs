using System.ComponentModel.DataAnnotations;

namespace JustDoTheWork.Application.DTOs;

public class FiltroPaginadoDTO
{
    [Range(1, 1_000_000)] public int Pagina { get; set; } = 1;
    [Range(1, 100)] public int TamanhoPagina { get; set; } = 25;
}

public sealed record ResultadoPaginadoDTO<T>(IReadOnlyList<T> Itens, int Total, int Pagina, int TamanhoPagina);
