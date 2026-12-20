using JustDoTheWork.Application.DTOs;

namespace JustDoTheWork.Application.Printing;

public static class CamposModelo
{
    public static IReadOnlyList<CampoModeloDTO> Todos { get; } = new Dictionary<string, string[]>
    {
        ["Atividade"] = ["Id", "Nome", "Descricao", "Status", "DataCriacao", "DataFinalizacao", "ProjetoId", "Responsavel", "Etapa"],
        ["Execucao"] = ["Id", "DataInicio", "DataFim", "AtividadeId", "UsuarioId", "Usuario", "Etapa"],
        ["Projeto"] = ["Id", "Nome"],
        ["ModeloRelatorio"] = ["Id", "Descricao", "TipoModeloId", "Texto", "Ativo"],
        ["TipoModelo"] = ["Id", "Descricao"],
        ["Usuario"] = ["Id", "Nome", "Logon", "TipoUsuarioId"],
        ["TipoUsuario"] = ["Id", "Tipo"],
        ["Comum"] = ["Data", "Hora", "DataHora", "DataPorExtenso", "DiaDaSemana"],
    }.SelectMany(grupo => grupo.Value.Select(campo => new CampoModeloDTO($"{grupo.Key}.{campo}", grupo.Key == "Comum" ? "Informações comuns" : grupo.Key,
        campo switch { "Id" => "ID", "Descricao" => "Descrição", "DataCriacao" => "Data de criação", "DataFinalizacao" => "Data de finalização", "DataInicio" => "Data de início", "DataFim" => "Data de fim", "ProjetoId" => "ID do projeto", "AtividadeId" => "ID da atividade", "TipoModeloId" => "ID do tipo de modelo", "TipoUsuarioId" => "ID do tipo de usuário", "UsuarioId" => "ID do executor", "Usuario" => "Executor", "DataHora" => "Data e hora", "DataPorExtenso" => "Data por extenso", "DiaDaSemana" => "Dia da semana", "Responsavel" => "Responsável atual", _ => campo }))).ToArray();

    public static bool Permitido(string nome) => Todos.Any(c => c.Nome == nome);
}
