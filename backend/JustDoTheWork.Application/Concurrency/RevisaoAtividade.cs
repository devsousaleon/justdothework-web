using System.Security.Cryptography;
using System.Text;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain.Entities;

namespace JustDoTheWork.Application.Concurrency;

public static class RevisaoAtividade
{
    public static string Calcular(AtividadeDTO atividade) => Calcular(atividade.Nome, atividade.ProjetoId, atividade.Descricao,
        (int)atividade.Status, (int)atividade.Etapa, atividade.UsuarioResponsavelId, atividade.UltimoDesenvolvedorId, atividade.RetornoExclusivo);
    public static string Calcular(Atividade atividade) => Calcular(atividade.Nome, atividade.ProjetoId, atividade.Descricao,
        (int)atividade.Status, (int)atividade.Etapa, atividade.UsuarioResponsavelId, atividade.UltimoDesenvolvedorId, atividade.RetornoExclusivo);

    private static string Calcular(string nome, int? projeto, byte[]? descricao, int status, int etapa, int? responsavel, int? ultimoDesenvolvedor, bool retornoExclusivo)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(Encoding.UTF8.GetBytes($"{nome.Length}:{nome}|{projeto}|{status}|{etapa}|{responsavel}|{ultimoDesenvolvedor}|{retornoExclusivo}|"));
        hash.AppendData(descricao ?? []);
        return Convert.ToHexString(hash.GetHashAndReset());
    }
}
