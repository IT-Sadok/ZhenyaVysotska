using BookingWeb.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingWeb.Infrastructure.Persistence.Configurations;

public sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public const string ExternalReferenceIndex = "IX_UserProfiles_ExternalSource_ExternalId";

    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable("UserProfiles", t =>
        {
            t.HasCheckConstraint(
                "CK_UserProfiles_ExternalReference_BothOrNone",
                "(\"ExternalSource\" IS NULL) = (\"ExternalId\" IS NULL)");
        });

        builder.HasKey(p => p.UserId);
        builder.Property(p => p.UserId).ValueGeneratedNever();

        builder.Property(p => p.FirstName).HasMaxLength(128).IsRequired();
        builder.Property(p => p.LastName).HasMaxLength(128).IsRequired();
        builder.Property(p => p.Bio).HasMaxLength(1000);
        builder.Property(p => p.AvatarUrl).HasMaxLength(500);
        builder.Property(p => p.ExternalSource).HasMaxLength(50);
        builder.Property(p => p.ExternalId).HasMaxLength(100);

        builder.HasIndex(p => new { p.ExternalSource, p.ExternalId })
            .IsUnique()
            .HasFilter("\"ExternalSource\" IS NOT NULL")
            .HasDatabaseName(ExternalReferenceIndex);
    }
}
