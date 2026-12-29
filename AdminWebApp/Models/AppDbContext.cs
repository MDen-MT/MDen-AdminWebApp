using Microsoft.EntityFrameworkCore;

namespace AdminWebApp.Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) :  base(options) {}
    public DbSet<User> Users { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        modelBuilder.Entity<User>(entity => {
            entity.HasGeneratedTsVectorColumn(u => u.SearchVector, "simple", u => new { u.FirstName, u.LastName, u.Email })
                .HasIndex(u => u.SearchVector).HasMethod("GIN");
            entity.HasIndex(u => u.Email)
                .IsUnique()
                .HasDatabaseName("ix_users_email");
        });
    }
}