using HashProcessor.Data.Entities;
using HashProcessor.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HashProcessor.Data.Repositories.Implementations;

public class HashEntryRepository : IHashEntryRepository
{
    private readonly AppDbContext _db;

    public HashEntryRepository(AppDbContext db)
    {
        _db = db;
    }

    public IQueryable<HashEntry> Query()
        => _db.Hashes.AsNoTracking();

    public async Task<HashEntry> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var hashEntry = await _db.Hashes.FirstOrDefaultAsync(x => x.Id == id, ct);

        if (hashEntry is null)
        {
            throw new InvalidOperationException($"HashEntry with id {id} was not found.");
        }

        return hashEntry;
    }

    public async Task AddAsync(HashEntry entity, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        await _db.Hashes.AddAsync(entity, ct);
    }

    public Task AddRangeAsync(IEnumerable<HashEntry> entities, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(entities);

        _db.Hashes.AddRange(entities);
        return Task.CompletedTask;
    }

    public void Update(HashEntry entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        _db.Hashes.Update(entity);
    }

    public void Delete(HashEntry entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        _db.Hashes.Remove(entity);
    }

    public async Task DeleteByIdAsync(long id, CancellationToken ct = default)
    {
        var entity = await _db.Hashes.FirstOrDefaultAsync(x => x.Id == id, ct);

        if (entity is null)
        {
            throw new InvalidOperationException($"HashEntry with id {id} was not found.");
        }

        _db.Hashes.Remove(entity);
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);

    // MariaDB will ignore inserting if the MessageId is not unique (we have unique constraint),
    // this will help us to protect from duplicates if some message is nacked and then resent because we process the messages with paralellism
    public async Task<bool> InsertIgnoreAsync(HashEntry hashEntry, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(hashEntry);

        var affected = await _db.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT IGNORE INTO hashes (MessageId, Sha1, Date)
            VALUES ({hashEntry.MessageId}, {hashEntry.Sha1}, {hashEntry.Date});
        ", ct);

        return affected == 1;
    }
}
