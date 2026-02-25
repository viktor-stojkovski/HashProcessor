using HashProcessor.Application.Dtos;

namespace HashProcessor.Application.Interfaces;

public interface IHashService
{
    Task<int> GenerateAndPublishHashes(int count, CancellationToken ct = default);
    Task<IReadOnlyList<HashCountByDateDto>> GetCountsByDateAsync();
}
