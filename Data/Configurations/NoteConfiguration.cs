using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectBrain.Api.Entities;

namespace ProjectBrain.Api.Data.Configurations;

public class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> builder)
    {
        // Table name
        builder.ToTable("Notes", "dbo");

        // Primary key
        builder.HasKey(n => n.Id)
            .HasName("PK_Notes");

        // Title
        builder.Property(n => n.Title)
            .HasMaxLength(100)
            .IsRequired();

        // Body
        builder.Property(n => n.Body)
            .HasMaxLength(4000)
            .IsRequired()
            .HasDefaultValue("");

        // CreatedAt
        builder.Property(n => n.CreatedAt)
            .HasPrecision(3)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        // UpdatedAt
        builder.Property(n => n.UpdatedAt)
            .HasPrecision(3)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        // Relationship: Note belongs to one Project
        builder.HasOne(n => n.Project)
            .WithMany(p => p.Notes)
            .HasForeignKey(n => n.ProjectId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_Notes_Projects");

        // Index on ProjectId
        builder.HasIndex(n => n.ProjectId)
            .HasDatabaseName("IX_Notes_ProjectId");
    }
}