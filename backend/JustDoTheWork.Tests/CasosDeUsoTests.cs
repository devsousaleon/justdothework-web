using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.Abstractions.Time;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Services;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;
using JustDoTheWork.Infrastructure.Documents;
using Xunit;

namespace JustDoTheWork.Tests;

// Estes casos exercitam somente o núcleo: não abrem banco, HTTP ou documentos.
public sealed class CasosDeUsoTests
{
    [Fact]
    public async Task IniciarAtividadeAssumeResponsavelERegistraAutoriaNaMesmaTransacao()
    {
        var dados = new PersistenciaAtividadeMemoria();
        var usuario = new UsuarioFixo(606, FluxoAtividade.Desenvolvedor);
        var relogio = new RelogioFixo();
        var servico = new MovimentacaoAtividadeService(dados, usuario, relogio, new DocumentoDescricaoService());

        await servico.AlterarStatusAsync(8, new()
        {
            StatusAtual = StatusAtividade.Pendente, EtapaAtual = EtapaAtividade.Desenvolvedor,
            UsuarioResponsavelAtualId = 202, NovoStatus = StatusAtividade.Executando,
        });

        Assert.Equal(1, dados.Transacoes);
        Assert.Equal(606, dados.Atividade.UsuarioResponsavelId);
        Assert.Equal(StatusAtividade.Executando, dados.Atividade.Status);
        var periodo = Assert.Single(dados.Execucoes);
        Assert.Equal(606, periodo.UsuarioId);
        Assert.Equal(EtapaAtividade.Desenvolvedor, periodo.Etapa);
        Assert.Equal(relogio.Agora, periodo.DataInicio);
        Assert.Null(periodo.DataFim);
    }

    [Fact]
    public async Task VersaoAntigaERecusadaAntesDeAssumirOuAbrirPeriodo()
    {
        var dados = new PersistenciaAtividadeMemoria();
        var servico = new MovimentacaoAtividadeService(dados, new UsuarioFixo(606, FluxoAtividade.Desenvolvedor), new RelogioFixo(), new DocumentoDescricaoService());

        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(() => servico.AlterarStatusAsync(8, new()
        {
            StatusAtual = StatusAtividade.Pausado, EtapaAtual = EtapaAtividade.Desenvolvedor,
            UsuarioResponsavelAtualId = 202, NovoStatus = StatusAtividade.Executando,
        }));

        Assert.Equal(ErroNegocio.Conflito, erro.Erro);
        Assert.Equal(202, dados.Atividade.UsuarioResponsavelId);
        Assert.Equal(StatusAtividade.Pendente, dados.Atividade.Status);
        Assert.Empty(dados.Execucoes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AutenticacaoUsaContratoDeHashTambemParaLogonAusente(bool existe)
    {
        var usuario = new UsuarioSessaoDTO { Id = 202, TipoUsuario = FluxoAtividade.Desenvolvedor };
        var credenciais = new CredenciaisMemoria(existe ? new(usuario, "hash-opaco") : null);
        var senhas = new SenhasTeste();
        var servico = new AutenticacaoService(credenciais, senhas);
        using var cancelamento = new CancellationTokenSource();

        if (existe)
            Assert.Same(usuario, await servico.EntrarAsync(new() { Logon = " dev ", Senha = " senha " }, cancelamento.Token));
        else
            Assert.Equal(ErroNegocio.NaoAutenticado, (await Assert.ThrowsAsync<ExcecaoNegocio>(() =>
                servico.EntrarAsync(new() { Logon = " dev ", Senha = " senha " }, cancelamento.Token))).Erro);

        Assert.Equal("dev", credenciais.LogonConsultado);
        Assert.Equal(cancelamento.Token, credenciais.TokenRecebido);
        Assert.Equal(" senha ", senhas.SenhaRecebida);
        Assert.Equal(existe ? "hash-opaco" : null, senhas.HashRecebido);
        Assert.Equal(1, senhas.Verificacoes);
    }

    private sealed class UsuarioFixo(int id, string perfil) : IUsuarioAtual
    {
        public Task<UsuarioSessaoDTO> ObterAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new UsuarioSessaoDTO { Id = id, TipoUsuario = perfil });
    }

    private sealed class RelogioFixo : IRelogioAplicacao
    {
        public DateTime Agora => new(2026, 11, 20, 12, 0, 0);
    }

    private sealed class CredenciaisMemoria(CredencialUsuarioDTO? credencial) : IAutenticacaoRepository
    {
        public string? LogonConsultado { get; private set; }
        public CancellationToken TokenRecebido { get; private set; }
        public Task<CredencialUsuarioDTO?> BuscarCredencialAsync(string logon, CancellationToken ct = default)
        {
            LogonConsultado = logon;
            TokenRecebido = ct;
            return Task.FromResult(credencial);
        }
    }

    private sealed class SenhasTeste : ISenhaService
    {
        public string? SenhaRecebida { get; private set; }
        public string? HashRecebido { get; private set; }
        public int Verificacoes { get; private set; }
        public string GerarHash(string senha) => throw new NotSupportedException();
        public bool Verificar(string senha, string? hash)
        {
            SenhaRecebida = senha;
            HashRecebido = hash;
            Verificacoes++;
            return hash is not null;
        }
    }

    private sealed class PersistenciaAtividadeMemoria : IAtividadeRepository, ITransacaoAtividade
    {
        public Atividade Atividade { get; } = new()
        {
            Id = 8, Nome = "Atividade", ProjetoId = 7, Status = StatusAtividade.Pendente,
            Etapa = EtapaAtividade.Desenvolvedor, UsuarioResponsavelId = 202,
        };
        public List<Execucao> Execucoes { get; } = [];
        public int Transacoes { get; private set; }
        public Task<T> EmTransacaoAsync<T>(Func<ITransacaoAtividade, Task<T>> operacao, CancellationToken ct = default)
        { Transacoes++; return operacao(this); }
        public Task<ResultadoPaginadoDTO<ResultadoPesquisaAtividadeDTO>> PesquisarAsync(FiltroPesquisaAtividadeDTO filtro, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<AtividadeDTO?> BuscarPorIdAsync(int id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Atividade?> BuscarParaAlterarAsync(int id, UsuarioSessaoDTO usuario, CancellationToken ct) => Task.FromResult<Atividade?>(Atividade);
        public Task<bool> ProjetoExisteAsync(int id, CancellationToken ct) => Task.FromResult(id == 7);
        public Task<bool> ResponsavelValidoAsync(int id, string tipoEsperado, CancellationToken ct) => Task.FromResult(true);
        public Task<bool> TemExecucoesAsync(int atividadeId, CancellationToken ct) => Task.FromResult(Execucoes.Count > 0);
        public Task<bool> TemExecucaoAbertaAsync(int atividadeId, CancellationToken ct) => Task.FromResult(Execucoes.Any(execucao => execucao.DataFim is null));
        public Task<int?> UltimoDesenvolvedorAsync(int atividadeId, CancellationToken ct) => Task.FromResult<int?>(null);
        public Task<IReadOnlyList<Execucao>> ExecucoesAbertasAsync(int atividadeId, CancellationToken ct) => Task.FromResult<IReadOnlyList<Execucao>>(Execucoes.Where(execucao => execucao.DataFim is null).ToArray());
        public void AdicionarAtividade(Atividade atividade) => throw new NotSupportedException();
        public void RemoverAtividade(Atividade atividade) => throw new NotSupportedException();
        public void AdicionarExecucao(Execucao execucao) => Execucoes.Add(execucao);
    }
}
