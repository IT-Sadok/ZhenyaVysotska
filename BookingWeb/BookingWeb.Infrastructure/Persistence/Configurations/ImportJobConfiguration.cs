using BookingWeb.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingWeb.Infrastructure.Persistence.Configurations;

public sealed class ImportJobConfiguration : IEntityTypeConfiguration<ImportJob>
{
    public void Configure(EntityTypeBuilder<ImportJob> builder)
    {
        builder.ToTable("ImportJobs", t =>
        {
            t.HasCheckConstraint("CK_ImportJobs_Cursor_NonNegative", "\"Cursor\" >= 0");
            t.HasCheckConstraint("CK_ImportJobs_FileSize_NonNegative", "\"FileSize\" >= 0");
            t.HasCheckConstraint(
                "CK_ImportJobs_Counters_NonNegative",
                "\"ImportedHosts\" >= 0 AND \"SkippedHosts\" >= 0 AND \"FailedLines\" >= 0 " +
                "AND \"ImportedListings\" >= 0 AND \"ErrorCount\" >= 0");
        });

        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).ValueGeneratedNever();

        builder.Property(j => j.ExternalSource).HasMaxLength(50).IsRequired();
        builder.Property(j => j.FileName).HasMaxLength(255).IsRequired();
        builder.Property(j => j.FileHash).HasMaxLength(64).IsRequired();

        builder.Property(j => j.Status)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.HasMany<ImportError>()
            .WithOne()
            .HasForeignKey(e => e.ImportJobId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
