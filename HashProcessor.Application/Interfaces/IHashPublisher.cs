using HashProcessor.Data.Contracts;

namespace HashProcessor.Application.Interfaces;

public interface IHashPublisher
{
    Task PublishMessage(HashMessage message, CancellationToken ct = default);
    Task PublishBatchesInParallelAsync(IReadOnlyList<HashMessage> messages, int batchSize, int degreeOfParallelism, CancellationToken ct = default);
}
