using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectBrain.Api.Entities;
using ProjectBrain.Api.Constants;

namespace ProjectBrain.Api.Data.Configurations;

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        // Table name and category check constraint
        var allowedCategories = string.Join(
            ", ",
            ProjectCategory.All.Select(category => $"'{category.Replace("'", "''")}'")
        );

        builder.ToTable("Projects", "dbo", table =>
        {
            table.HasCheckConstraint(
                "CK_Projects_Category",
                $"[Category] IN ({allowedCategories})"
            );
        });

        // Primary key
        builder.HasKey(p => p.Id)
            .HasName("PK_Projects");

        // Name
        builder.Property(p => p.Name)
            .HasMaxLength(60)
            .IsRequired();

        // Description
        builder.Property(p => p.Description)
            .HasMaxLength(200)
            .IsRequired()
            .HasDefaultValue("");

        // Category
        builder.Property(p => p.Category)
            .HasMaxLength(30)
            .IsRequired()
            .HasDefaultValue(ProjectCategory.Other);

        // IsPinned
        builder.Property(p => p.IsPinned)
            .HasDefaultValue(false);

        // CreatedAt
        builder.Property(p => p.CreatedAt)
            .HasPrecision(3)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        // UpdatedAt
        builder.Property(p => p.UpdatedAt)
            .HasPrecision(3)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        // Relationship: Project belongs to one User
        builder.HasOne(p => p.User)
          .WithMany(u => u.Projects)
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_Projects_Users");

        // Index: UserId, IsPinned DESC, UpdatedAt DESC
        builder.HasIndex(p => new { p.UserId, p.IsPinned, p.UpdatedAt })
            .IsDescending(false, true, true)
            .HasDatabaseName("IX_Projects_User_Pinned_Updated");

        // Index: UserId, CreatedAt DESC
        builder.HasIndex(p => new { p.UserId, p.CreatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("IX_Projects_User_Created");
    }
}