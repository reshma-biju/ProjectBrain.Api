using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

using ProjectBrain.Api.Entities;
using ProjectBrain.Api.ReadModels;

namespace ProjectBrain.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }


    // Provides access to entity records in the corresponding database tables.
    // Uses the standard { get; set; } auto-property approach,
    // allowing EF Core's DbContext infrastructure to initialise the DbSet properties.
    public DbSet<User> Users { get; set; }


    public DbSet<Project> Projects { get; set; }

    public DbSet<Item> Items { get; set; }

    public DbSet<Note> Notes { get; set; }


    // Provides access to ProjectSummary query results from the mapped SQL View.
    // Uses DbContext.Set<T>() as an alternative way to obtain the DbSet without declaring an auto-property with a setter.
    // We could also use the usual { get; set; } auto-property approach,
    // but this getter-only approach is used here to understand the alternative.
    public DbSet<ProjectSummary> ProjectSummaries =>
    Set<ProjectSummary>();

    /*
     alternate way to manually apply configurations for each entity type

     protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectConfiguration());
        modelBuilder.ApplyConfiguration(new ItemConfiguration());
        modelBuilder.ApplyConfiguration(new NoteConfiguration());
    }*/

    //automatically discover configurations
    protected override void OnModelCreating(ModelBuilder modelBuilder)
     {
         base.OnModelCreating(modelBuilder);

        // Automatically discovers and applies all IEntityTypeConfiguration classes
        // in the assembly containing AppDbContext.

        modelBuilder.ApplyConfigurationsFromAssembly( //EF Core scans the assembly and automatically discovers the configuration classes.
             typeof(AppDbContext).Assembly
         );

        // Configure ProjectSummary as a keyless read model mapped to an existing SQL View.
        modelBuilder.Entity<ProjectSummary>(entity =>
        {
            entity.HasNoKey(); // No primary key because this model is used only for read queries.
            entity.ToView("vw_ProjectSummary", "dbo"); // Maps the model to dbo.vw_ProjectSummary.
            entity.Property(p => p.Progress)
       .HasPrecision(5, 2);
        });

        // Apply UTC DateTime conversion to all DateTime properties.
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        );

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                {
                    property.SetValueConverter(utcConverter);
                }
            }
        }


    }
}