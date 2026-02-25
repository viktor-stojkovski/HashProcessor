using HashProcessor.Data.Entities;
using HashProcessor.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HashProcessor.Data.Repositories.Implementations;

public class HashCountRepository : IHashCountRepository
{
    private readonly AppDbContext _db;

    public HashCountRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task IncrementAsync(DateOnly date, long delta, CancellationToken ct)
    {
        // MariaDB upsert pattern, it inserts new row or increment existing one in the aggregate table
        return _db.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT INTO hashCounts (Date, Count)
            VALUES ({date}, {delta})
            ON DUPLICATE KEY UPDATE Count = Count + {delta};
        ", ct);
    }

    public Task<HashCount?> GetAsync(DateOnly date)
    {
        return _db.Set<HashCount>()
                  .AsNoTracking()
                  .SingleOrDefaultAsync(x => x.Date == date);
    }

    public async Task<IReadOnlyList<HashCount>> GetAllAsync()
    {
        return await _db.Set<HashCount>()
                        .AsNoTracking()
                        .OrderBy(x => x.Date)
                        .ToListAsync();
    }
}
