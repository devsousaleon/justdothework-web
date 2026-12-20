using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Persistence;

public sealed class JustDoTheWorkDbContextFactory : IDbContextFactory<JustDoTheWorkDbContext>
{
    private readonly Lazy<DbContextOptions<JustDoTheWorkDbContext>> _options;

    public JustDoTheWorkDbContextFactory(string? connectionString, int commandTimeoutSeconds = 30, int compatibilityLevel = 150)
    {
        _options = new(() =>
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ConfiguracaoBancoException("Configure ConnectionStrings:JustDoTheWork antes de acessar o banco.");
            if (commandTimeoutSeconds is < 1 or > 300 || compatibilityLevel is < 130 or > 170)
                throw new ConfiguracaoBancoException("Revise as opções de timeout e compatibilidade do SQL Server.");
            return new DbContextOptionsBuilder<JustDoTheWorkDbContext>()
                .UseSqlServer(connectionString, sql => sql.CommandTimeout(commandTimeoutSeconds).UseCompatibilityLevel(compatibilityLevel))
                .Options;
        });
    }

    public JustDoTheWorkDbContext CreateDbContext() => new(_options.Value);
    public Task<JustDoTheWorkDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => cancellationToken.IsCancellationRequested
            ? Task.FromCanceled<JustDoTheWorkDbContext>(cancellationToken)
            : Task.FromResult(CreateDbContext());
}

public sealed class ConfiguracaoBancoException(string mensagem) : Exception(mensagem);
