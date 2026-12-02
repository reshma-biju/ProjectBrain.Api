using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectBrain.Api.Entities;

namespace ProjectBrain.Api.Data.Configurations;

public class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        // Table name and check constraints
        builder.ToTable("Items", "dbo", table =>
        {
            table.HasCheckConstraint(
                "CK_Items_Type",
                "Type IN ('idea', 'bug', 'research', 'refactor', 'feature')"
            );

            table.HasCheckConstraint(
                "CK_Items_Status",
                "Status IN ('captured', 'backlog', 'in-progress', 'done')"
            );
        });

        // Primary key
        builder.HasKey(i => i.Id)
            .HasName("PK_Items");

        // Title
        builder.Property(i => i.Title)
            .HasMaxLength(100)
            .IsRequired();

        // Type
        builder.Property(i => i.Type)
            .HasMaxLength(20)
            .IsRequired();

        // Status
        builder.Property(i => i.Status)
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue("captured");

        // Details
        builder.Property(i => i.Details)
            .HasMaxLength(1000)
            .IsRequired()
            .HasDefaultValue("");

        // CreatedAt
        builder.Property(i => i.CreatedAt)
            .HasPrecision(3)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        // UpdatedAt
        builder.Property(i => i.UpdatedAt)
            .HasPrecision(3)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        // Relationship: Item belongs to one Project
        builder.HasOne(i => i.Project)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.ProjectId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_Items_Projects");

        // Index on ProjectId
        builder.HasIndex(i => i.ProjectId)
            .HasDatabaseName("IX_Items_ProjectId");
    }
}