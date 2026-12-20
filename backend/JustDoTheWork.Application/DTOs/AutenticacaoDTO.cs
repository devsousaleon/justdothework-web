using System.ComponentModel.DataAnnotations;

namespace JustDoTheWork.Application.DTOs;

public sealed class EntrarDTO
{
    [Required, MaxLength(30)] public string Logon { get; init; } = string.Empty;
    [Required, MaxLength(72)] public string Senha { get; init; } = string.Empty;
}

// Uso interno das camadas de aplicação e persistência. Nunca é resposta HTTP.
public sealed record CredencialUsuarioDTO(UsuarioSessaoDTO Usuario, string HashSenha);
