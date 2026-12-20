namespace JustDoTheWork.Domain;

public enum ErroNegocio { Validacao, NaoEncontrado, NaoAutenticado, AcessoNegado, Conflito }

public sealed class ExcecaoNegocio(ErroNegocio erro, string mensagem) : Exception(mensagem)
{
    public ErroNegocio Erro { get; } = erro;
}
