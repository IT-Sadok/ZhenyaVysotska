using BookingWeb.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingWeb.Infrastructure.Persistence.Configurations;

public sealed class ImportErrorConfiguration : IEntityTypeConfiguration<ImportError>
{
    public void Configure(EntityTypeBuilder<ImportError> builder)
    {
        builder.ToTable("ImportErrors", t =>
        {
            t.HasCheckConstraint("CK_ImportErrors_LineNumber_Positive", "\"LineNumber\" >= 1");
        });

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        
        builder.Property(e => e.Code).HasMaxLength(100).IsRequired();

        builder.HasIndex(e => new { e.ImportJobId, e.LineNumber });
    }
}
