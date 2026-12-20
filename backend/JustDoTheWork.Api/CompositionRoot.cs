using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.Services;
using JustDoTheWork.Infrastructure;

namespace JustDoTheWork.Api;

public static class CompositionRoot
{
    public static IServiceCollection AdicionarCamadas(this IServiceCollection services, IConfiguration configuration)
    {
        services.AdicionarInfraestrutura(configuration.GetConnectionString("JustDoTheWork"),
            configuration.GetValue("SqlServer:CommandTimeoutSeconds", 30),
            configuration.GetValue("SqlServer:CompatibilityLevel", 150));
        services.AddHttpContextAccessor();
        services.AddScoped<IIdentidadeRequisicao, IdentidadeRequisicao>();
        services.AddScoped<AutenticacaoService>();
        services.AddScoped<PainelService>();
        services.AddScoped<UsuarioService>();
        services.AddScoped<ProjetoService>();
        services.AddScoped<AtividadeService>();
        services.AddScoped<MovimentacaoAtividadeService>();
        services.AddScoped<ExecucaoService>();
        services.AddScoped<ModeloRelatorioService>();
        services.AddScoped<RelatorioExecucaoService>();
        return services;
    }
}
