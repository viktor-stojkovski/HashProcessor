using HashProcessor.Data.Entities;

namespace HashProcessor.Data.Repositories.Interfaces;

public interface IHashEntryRepository
{
    IQueryable<HashEntry> Query();
    Task<HashEntry> GetByIdAsync(long id, CancellationToken ct = default);
    Task AddAsync(HashEntry entity, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<HashEntry> entities, CancellationToken ct = default);
    void Update(HashEntry entity);
    void Delete(HashEntry entity);
    Task DeleteByIdAsync(long id, CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task<bool> InsertIgnoreAsync(HashEntry entry, CancellationToken ct = default);
}
