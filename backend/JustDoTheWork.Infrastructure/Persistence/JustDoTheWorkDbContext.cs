using JustDoTheWork.Domain.Entities;
using JustDoTheWork.Infrastructure.Persistence.Mappings.SqlServer;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Persistence;

public sealed class JustDoTheWorkDbContext(DbContextOptions<JustDoTheWorkDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<TipoUsuario> TiposUsuario => Set<TipoUsuario>();
    public DbSet<Projeto> Projetos => Set<Projeto>();
    public DbSet<Atividade> Atividades => Set<Atividade>();
    public DbSet<Execucao> Execucoes => Set<Execucao>();
    public DbSet<ModeloRelatorio> ModelosRelatorio => Set<ModeloRelatorio>();
    public DbSet<TipoModelo> TiposModelo => Set<TipoModelo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new UsuarioMapping());
        modelBuilder.ApplyConfiguration(new TipoUsuarioMapping());
        modelBuilder.ApplyConfiguration(new ProjetoMapping());
        modelBuilder.ApplyConfiguration(new AtividadeMapping());
        modelBuilder.ApplyConfiguration(new ExecucaoMapping());
        modelBuilder.ApplyConfiguration(new ModeloRelatorioMapping());
        modelBuilder.ApplyConfiguration(new TipoModeloMapping());
    }
}
