using JustDoTheWork.Controller;
using JustDoTheWork.Infrastructure;
using JustDoTheWork.Infrastructure.InterfaceRepository;
using JustDoTheWork.Infrastructure.Repository;
using JustDoTheWork.Infrastructure.Seguranca;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Api;

public static class CompositionRoot
{
    public static IServiceCollection AdicionarCamadas(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IDbContextFactory<JustDoTheWorkDbContext>>(_ => new JustDoTheWorkDbContextFactory(
            configuration.GetConnectionString("JustDoTheWork"), configuration.GetValue("SqlServer:CommandTimeoutSeconds", 30),
            configuration.GetValue("SqlServer:CompatibilityLevel", 150)));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<RelogioAplicacao>();
        services.AddHttpContextAccessor();
        services.AddScoped<IIdentidadeRequisicao, IdentidadeRequisicao>();
        services.AddScoped<IUsuarioAtual, UsuarioAtual>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IProjetoRepository, ProjetoRepository>();
        services.AddScoped<IExecucaoRepository, ExecucaoRepository>();
        services.AddScoped<IAtividadeRepository, AtividadeRepository>();
        services.AddScoped<ISenhaService, SenhaService>();
        services.AddScoped<IAutenticacaoRepository, AutenticacaoRepository>();
        services.AddScoped<AutenticacaoController>();
        services.AddScoped<IPainelRepository, PainelRepository>();
        services.AddScoped<PainelController>();
        services.AddScoped<UsuarioController>();
        services.AddScoped<ProjetoController>();
        services.AddScoped<AtividadeController>();
        services.AddScoped<DocumentoDescricaoService>();
        services.AddScoped<ExecucaoController>();
        services.AddScoped<IModeloRelatorioRepository, ModeloRelatorioRepository>();
        services.AddScoped<IRelatorioExecucaoRepository, RelatorioExecucaoRepository>();
        services.AddScoped<DocumentoModeloService>();
        services.AddScoped<ModeloRelatorioController>();
        services.AddScoped<RelatorioExecucaoController>();
        return services;
    }
}
