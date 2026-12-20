using System.ComponentModel.DataAnnotations;

namespace JustDoTheWork.Application.DTOs;

public sealed record UsuarioDTO
{
    public int Id { get; init; }
    public required string Nome { get; init; }
    public required string Logon { get; init; }
    public int TipoUsuarioId { get; init; }
    public required string TipoUsuario { get; init; }
}
public sealed record TipoUsuarioDTO(int Id, string Tipo);
public sealed record UsuarioSelecaoDTO(int Id, string Nome);

public class DadosUsuarioDTO
{
    [Required(ErrorMessage = "É necessário informar o nome do usuário."), StringLength(30, ErrorMessage = "O nome do usuário deve ter até 30 caracteres.")] public string Nome { get; set; } = string.Empty;
    [Required(ErrorMessage = "É necessário informar o logon do usuário."), StringLength(30, ErrorMessage = "O logon deve ter até 30 caracteres.")] public string Logon { get; set; } = string.Empty;
    [Range(1, int.MaxValue, ErrorMessage = "É necessário informar o tipo de usuário.")] public int TipoUsuarioId { get; set; }
}

public sealed class CriarUsuarioDTO : DadosUsuarioDTO
{
    [Required(ErrorMessage = "É necessário informar a senha."), StringLength(72, ErrorMessage = "A senha excede o tamanho permitido.")] public string Senha { get; set; } = string.Empty;
}

public sealed class EditarUsuarioDTO : DadosUsuarioDTO
{
    [StringLength(72, ErrorMessage = "A senha excede o tamanho permitido.")] public string? Senha { get; set; }
}

public sealed class FiltroPesquisaUsuarioDTO : FiltroPaginadoDTO
{
    [StringLength(30)] public string? Nome { get; set; }
    [StringLength(30)] public string? Logon { get; set; }
}
