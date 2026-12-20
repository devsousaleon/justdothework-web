using JustDoTheWork.Application.Abstractions.Documents;
using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.Abstractions.Time;
using JustDoTheWork.Infrastructure.Documents;
using JustDoTheWork.Infrastructure.Persistence;
using JustDoTheWork.Infrastructure.Persistence.Repositories;
using JustDoTheWork.Infrastructure.Security;
using JustDoTheWork.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace JustDoTheWork.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AdicionarInfraestrutura(this IServiceCollection services, string? connectionString,
        int commandTimeoutSeconds = 30, int compatibilityLevel = 150)
    {
        services.AddSingleton<IDbContextFactory<JustDoTheWorkDbContext>>(_ =>
            new JustDoTheWorkDbContextFactory(connectionString, commandTimeoutSeconds, compatibilityLevel));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IRelogioAplicacao, RelogioAplicacao>();
        services.AddScoped<IUsuarioAtual, UsuarioAtual>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IProjetoRepository, ProjetoRepository>();
        services.AddScoped<IExecucaoRepository, ExecucaoRepository>();
        services.AddScoped<IAtividadeRepository, AtividadeRepository>();
        services.AddScoped<IAutenticacaoRepository, AutenticacaoRepository>();
        services.AddScoped<IPainelRepository, PainelRepository>();
        services.AddScoped<IModeloRelatorioRepository, ModeloRelatorioRepository>();
        services.AddScoped<IRelatorioExecucaoRepository, RelatorioExecucaoRepository>();
        services.AddScoped<ISenhaService, SenhaService>();
        services.AddScoped<DocumentoDescricaoService>();
        services.AddScoped<IDocumentoDescricaoService>(provider => provider.GetRequiredService<DocumentoDescricaoService>());
        services.AddScoped<IDocumentoModeloService, DocumentoModeloService>();
        return services;
    }
}
