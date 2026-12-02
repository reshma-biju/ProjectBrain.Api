using Microsoft.EntityFrameworkCore;

using ProjectBrain.Api.Entities;

namespace ProjectBrain.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; }

    public DbSet<Project> Projects { get; set; }

    public DbSet<Item> Items { get; set; }

    public DbSet<Note> Notes { get; set; }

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
     }
}