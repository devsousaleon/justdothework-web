using JustDoTheWork.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JustDoTheWork.Infrastructure.Persistence.Mappings.SqlServer;

public sealed class TipoModeloMapping : IEntityTypeConfiguration<TipoModelo>
{
    public void Configure(EntityTypeBuilder<TipoModelo> builder)
    {
        builder.ToTable("TipoModelo");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedOnAdd();
        builder.Property(t => t.Descricao).HasMaxLength(50).IsUnicode(false).IsRequired();
    }
}
