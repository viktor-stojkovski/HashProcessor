using HashProcessor.Data.Contracts;

namespace HashProcessor.Application.Interfaces;

public interface IHashProcessingService
{
    Task ProcessIncomingMessage(HashMessage hashMessage, CancellationToken cancellationToken);
}
