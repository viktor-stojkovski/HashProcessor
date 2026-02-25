using HashProcessor.Data.Entities;

namespace HashProcessor.Data.Repositories.Interfaces;

public interface IHashCountRepository
{
    Task IncrementAsync(DateOnly date, long delta, CancellationToken ct);

    Task<HashCount?> GetAsync(DateOnly date);

    Task<IReadOnlyList<HashCount>> GetAllAsync();
}
