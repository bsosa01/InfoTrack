using InfoTrack.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InfoTrack.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Solicitor> Solicitors => Set<Solicitor>();
    public DbSet<SearchRun> SearchRuns => Set<SearchRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Store the locations list as a JSON column named "Locations"
        modelBuilder.Entity<SearchRun>()
            .Property(r => r.LocationsJson)
            .HasColumnName("Locations");

        modelBuilder.Entity<Solicitor>()
            .HasOne(s => s.SearchRun)
            .WithMany(r => r.Solicitors)
            .HasForeignKey(s => s.SearchRunId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
