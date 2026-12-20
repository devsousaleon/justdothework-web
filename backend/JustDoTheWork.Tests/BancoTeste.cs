using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Services;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;
using JustDoTheWork.Infrastructure.Documents;
using JustDoTheWork.Infrastructure.Persistence;
using JustDoTheWork.Infrastructure.Persistence.Repositories;
using JustDoTheWork.Infrastructure.Time;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace JustDoTheWork.Tests;

internal sealed class BancoTeste : IAsyncDisposable, IDbContextFactory<JustDoTheWorkDbContext>
{
    private readonly SqliteConnection _conexao = new("Data Source=:memory:");
    private DbContextOptions<JustDoTheWorkDbContext> _options = null!;
    public UsuarioAtualTeste Atual { get; } = new();
    public UsuarioRepository Usuarios => new(this, Atual);
    public ProjetoRepository Projetos => new(this, Atual);
    public ExecucaoRepository Execucoes => new(this, Atual);
    public AtividadeRepository Atividades => new(this, Atual);
    public AtividadeService ServicoAtividades
    {
        get
        {
            var documentos = new DocumentoDescricaoService();
            return new(Atividades, documentos, new MovimentacaoAtividadeService(Atividades, Atual, new RelogioAplicacao(new RelogioFixo()), documentos));
        }
    }
    public ExecucaoService ServicoExecucoes => new(Execucoes, ServicoAtividades);
    public ModeloRelatorioRepository Modelos => new(this, Atual);
    public RelatorioExecucaoRepository Relatorios => new(this, Atual);
    public DocumentoModeloService DocumentosModelo => new(new DocumentoDescricaoService());
    public ModeloRelatorioService ServicoModelos => new(Modelos, DocumentosModelo);
    public RelatorioExecucaoService ServicoRelatorios => new(Relatorios, DocumentosModelo, new RelogioAplicacao(new RelogioFixo()));

    public static async Task<BancoTeste> CriarAsync()
    {
        var banco = new BancoTeste();
        await banco._conexao.OpenAsync();
        banco._options = new DbContextOptionsBuilder<JustDoTheWorkDbContext>().UseSqlite(banco._conexao)
            .ReplaceService<IModelCustomizer, ModeloSqliteTeste>().Options;
        await using var context = banco.CreateDbContext();
        await context.Database.EnsureCreatedAsync();
        context.TiposUsuario.AddRange(new TipoUsuario { Id = 11, Tipo = FluxoAtividade.Historiador },
            new TipoUsuario { Id = 22, Tipo = FluxoAtividade.Desenvolvedor }, new TipoUsuario { Id = 33, Tipo = FluxoAtividade.QATester },
            new TipoUsuario { Id = 44, Tipo = FluxoAtividade.TechLead });
        context.Usuarios.AddRange(new Usuario { Id = 101, Nome = "Historiador", Logon = "hist", Senha = "hash-teste", TipoUsuarioId = 11 },
            new Usuario { Id = 202, Nome = "Desenvolvedor", Logon = "dev", Senha = "hash-teste", TipoUsuarioId = 22 },
            new Usuario { Id = 303, Nome = "QA", Logon = "qa", Senha = "hash-teste", TipoUsuarioId = 33 },
            new Usuario { Id = 404, Nome = "Tech Lead", Logon = "lead", Senha = "hash-teste", TipoUsuarioId = 44 },
            new Usuario { Id = 505, Nome = "Outro historiador", Logon = "hist2", Senha = "hash-teste", TipoUsuarioId = 11 });
        context.Projetos.Add(new Projeto { Id = 7, Nome = "Projeto de teste" });
        context.TiposModelo.AddRange(new TipoModelo { Id = 77, Descricao = "Histórico Execução" }, new TipoModelo { Id = 88, Descricao = "Outro relatório" });
        context.Atividades.Add(new Atividade { Id = 8, Nome = "Atividade de teste", ProjetoId = 7, UsuarioResponsavelId = 101, Status = StatusAtividade.Pendente, Etapa = EtapaAtividade.Historiador });
        await context.SaveChangesAsync();
        return banco;
    }

    public JustDoTheWorkDbContext CreateDbContext() => new(_options);
    public Task<JustDoTheWorkDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) => Task.FromResult(CreateDbContext());
    public async Task<Atividade> LerAsync(int id = 8)
    {
        await using var context = CreateDbContext();
        return await context.Atividades.AsNoTracking().SingleAsync(a => a.Id == id);
    }
    public static VersaoAtividadeDTO Versao(Atividade atividade) => new()
    {
        StatusAtual = atividade.Status, EtapaAtual = atividade.Etapa, UsuarioResponsavelAtualId = atividade.UsuarioResponsavelId,
    };
    public static UsuarioSessaoDTO Sessao(int id, string tipo) => new() { Id = id, TipoUsuario = tipo };
    public ValueTask DisposeAsync() => _conexao.DisposeAsync();

    private sealed class RelogioFixo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 10, 19, 15, 0, 0, TimeSpan.Zero);
    }
}

internal sealed class UsuarioAtualTeste : IUsuarioAtual
{
    public UsuarioSessaoDTO Sessao { get; set; } = BancoTeste.Sessao(101, FluxoAtividade.Historiador);
    public Task<UsuarioSessaoDTO> ObterAsync(CancellationToken cancellationToken = default) => Task.FromResult(Sessao);
}

public sealed class ModeloSqliteTeste(ModelCustomizerDependencies dependencies) : ModelCustomizer(dependencies)
{
    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);
        // Somente o armazenamento binário muda para o teste relacional isolado em memória.
        modelBuilder.Entity<Atividade>().Property(a => a.Descricao).HasColumnType("BLOB");
        modelBuilder.Entity<ModeloRelatorio>().Property(m => m.Texto).HasColumnType("BLOB");
    }
}
