using System.Globalization;
using JustDoTheWork.Application.Abstractions.Documents;
using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.Abstractions.Time;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Validation;
using JustDoTheWork.Domain;

namespace JustDoTheWork.Application.Services;

public sealed class RelatorioExecucaoService(IRelatorioExecucaoRepository repository, IDocumentoModeloService documentos, IRelogioAplicacao relogio)
{
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    private const string CampoDescricao = "Atividade.Descricao";
    public Task<IReadOnlyList<ModeloResumoDTO>> ModelosAsync(CancellationToken ct = default) => repository.ModelosDisponiveisAsync(ct);
    public async Task<ImpressaoExecucoesDTO> PrepararAsync(SolicitarImpressaoDTO solicitacao, CancellationToken ct = default)
    {
        ValidacaoDTO.Validar(solicitacao);
        if (solicitacao.ExecucaoIds.Any(id => id <= 0)) throw new ExcecaoNegocio(ErroNegocio.Validacao, "Selecione execuções válidas para imprimir.");
        var dados = await repository.BuscarDadosAsync(solicitacao, PrepararModelo, ct);
        var agora = relogio.Agora;
        var modelo = dados.Documento;
        var registros = new List<DocumentoModeloDTO>(); var tamanho = 0L;
        var descricoes = new Dictionary<int, DocumentoModeloDTO>();
        foreach (var registro in dados.Registros)
        {
            ct.ThrowIfCancellationRequested();
            var valores = Valores(dados, registro, agora);
            var atividade = registro.Atividade;
            if (atividade.Descricao is { Length: > 0 } bytes)
            {
                if (!descricoes.TryGetValue(atividade.Id, out var descricao))
                {
                    try { descricoes[atividade.Id] = descricao = documentos.Ler(bytes); }
                    catch (ExcecaoNegocio erro) when (erro.Erro == ErroNegocio.Validacao)
                    {
                        throw new ExcecaoNegocio(ErroNegocio.Validacao, $"Não foi possível imprimir a descrição da atividade {atividade.Id}. Confira o documento na ficha da atividade.");
                    }
                }
                valores[CampoDescricao] = documentos.TextoPreenchido(descricao, valores);
            }
            valores["ModeloRelatorio.Texto"] = documentos.TextoPreenchido(modelo, valores);
            // Uma única captura de horário vale para todo o lote, como no desktop.
            var pagina = documentos.Preencher(modelo, valores);
            tamanho += pagina.Html.Length + pagina.Cabecalho.Length + pagina.Rodape.Length;
            if (tamanho > 40 * 1024 * 1024) throw new ExcecaoNegocio(ErroNegocio.Validacao, "A impressão ficou muito grande. Selecione menos execuções por vez.");
            registros.Add(pagina);
        }
        return new(dados.Modelo.Descricao, modelo.Pagina, registros);
    }

    private (DocumentoModeloDTO Documento, bool IncluirDescricao) PrepararModelo(byte[]? texto)
    {
        if (texto is null || !documentos.TemConteudo(texto))
            throw new ExcecaoNegocio(ErroNegocio.Validacao, "O modelo selecionado não possui conteúdo válido. Preencha o documento no cadastro antes de imprimir.");
        var modelo = documentos.Ler(texto);
        return (modelo, documentos.UsaCampo(modelo, CampoDescricao));
    }

    private static Dictionary<string, string> Valores(DadosImpressaoDTO dados, RegistroImpressaoDTO r, DateTime agora)
    {
        string Numero(int? valor) => valor?.ToString(Brasil) ?? "";
        string Data(DateTime? valor) => valor?.ToString("dd/MM/yyyy HH:mm:ss", Brasil) ?? "";
        var a = r.Atividade; var e = r.Execucao; var m = dados.Modelo; var u = dados.Emissor;
        return new()
        {
            ["Atividade.Id"] = Numero(a.Id), ["Atividade.Nome"] = a.Nome, [CampoDescricao] = "",
            ["Atividade.Status"] = a.Status == StatusAtividade.Analise ? "Análise" : a.Status.ToString(),
            ["Atividade.DataCriacao"] = Data(a.DataCriacao), ["Atividade.DataFinalizacao"] = Data(a.DataFinalizacao), ["Atividade.ProjetoId"] = Numero(a.ProjetoId),
            ["Atividade.Responsavel"] = r.Responsavel, ["Atividade.Etapa"] = Etapa(a.Etapa),
            ["Execucao.Id"] = Numero(e.Id), ["Execucao.DataInicio"] = Data(e.DataInicio), ["Execucao.DataFim"] = Data(e.DataFim),
            ["Execucao.AtividadeId"] = Numero(e.AtividadeId), ["Execucao.UsuarioId"] = Numero(e.UsuarioId), ["Execucao.Usuario"] = r.Executor, ["Execucao.Etapa"] = Etapa(e.Etapa),
            ["Projeto.Id"] = Numero(r.Projeto?.Id), ["Projeto.Nome"] = r.Projeto?.Nome ?? "Sem projeto",
            ["ModeloRelatorio.Id"] = Numero(m.Id), ["ModeloRelatorio.Descricao"] = m.Descricao, ["ModeloRelatorio.TipoModeloId"] = Numero(m.TipoModeloId),
            ["ModeloRelatorio.Texto"] = "", ["ModeloRelatorio.Ativo"] = m.Ativo ? "Sim" : "Não",
            ["TipoModelo.Id"] = Numero(m.TipoModeloId), ["TipoModelo.Descricao"] = m.TipoModelo,
            // Usuario permanece sendo o emissor. O autor do período é Execucao.Usuario.
            ["Usuario.Id"] = Numero(u.Id), ["Usuario.Nome"] = u.Nome, ["Usuario.Logon"] = u.Logon, ["Usuario.TipoUsuarioId"] = Numero(u.TipoUsuarioId),
            ["TipoUsuario.Id"] = Numero(u.TipoUsuarioId), ["TipoUsuario.Tipo"] = u.TipoUsuario,
            ["Comum.Data"] = agora.ToString("dd/MM/yyyy", Brasil), ["Comum.Hora"] = agora.ToString("HH:mm:ss", Brasil),
            ["Comum.DataHora"] = Data(agora), ["Comum.DataPorExtenso"] = agora.ToString("d 'de' MMMM 'de' yyyy", Brasil), ["Comum.DiaDaSemana"] = agora.ToString("dddd", Brasil),
        };
    }
    private static string Etapa(EtapaAtividade? etapa) => etapa switch { EtapaAtividade.Historiador => "Historiador", EtapaAtividade.Desenvolvedor => "Desenvolvedor", EtapaAtividade.QATester => "QA Tester", EtapaAtividade.Finalizada => "Finalizada", _ => "Não registrada" };
}
