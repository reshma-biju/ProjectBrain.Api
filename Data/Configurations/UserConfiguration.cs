using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectBrain.Api.Entities;

namespace ProjectBrain.Api.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
     
        // Table name
        builder.ToTable("Users", "dbo");

        // Primary key
        builder.HasKey(u => u.Id)
            .HasName("PK_Users");

        // Name
        builder.Property(u => u.Name)
            .HasMaxLength(60)
            .IsRequired();

        // Email
        builder.Property(u => u.Email)
            .HasMaxLength(256)
            .IsRequired();

        // PasswordHash
        builder.Property(u => u.PasswordHash)
            .HasMaxLength(256)
            .IsRequired();

        // CreatedAt
        builder.Property(u => u.CreatedAt)
            .HasPrecision(3)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        // Unique index on Email
        builder.HasIndex(u => u.Email)
            .IsUnique()
            .HasDatabaseName("UX_Users_Email");
    }
}