using JustDoTheWork.Domain;

namespace JustDoTheWork.Application.DTOs;

public sealed record ContagemStatusDTO(StatusAtividade Status, int Quantidade);
public sealed record ProjetoPainelDTO(int? Id, string Nome, IReadOnlyList<ContagemStatusDTO> Situacoes);
public sealed record PainelDTO(IReadOnlyList<ResultadoPesquisaAtividadeDTO> Tarefas, ProjetoPainelDTO? Projeto);
