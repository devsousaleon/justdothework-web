using System.ComponentModel.DataAnnotations;
using JustDoTheWork.Domain;

namespace JustDoTheWork.Application.Validation;

internal static class ValidacaoDTO
{
    public static void Validar(object? dados)
    {
        if (dados is null) throw new ExcecaoNegocio(ErroNegocio.Validacao, "Informe os dados da operação.");
        var erros = new List<ValidationResult>();
        if (!Validator.TryValidateObject(dados, new ValidationContext(dados), erros, true))
            throw new ExcecaoNegocio(ErroNegocio.Validacao, string.Join(" ", erros.Select(erro => erro.ErrorMessage)));
    }

    public static void ValidarId(int id)
    {
        if (id <= 0) throw new ExcecaoNegocio(ErroNegocio.Validacao, "Informe um identificador válido.");
    }
}
