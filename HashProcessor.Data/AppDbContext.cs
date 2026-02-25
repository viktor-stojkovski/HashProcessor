using HashProcessor.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HashProcessor.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<HashEntry> Hashes => Set<HashEntry>();
    public DbSet<HashCount> HashCounts => Set<HashCount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
