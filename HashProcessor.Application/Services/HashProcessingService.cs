using HashProcessor.Application.Interfaces;
using HashProcessor.Data;
using HashProcessor.Data.Contracts;
using HashProcessor.Data.Entities;
using HashProcessor.Data.Repositories.Interfaces;

namespace HashProcessor.Application.Services;

public class HashProcessingService : IHashProcessingService
{
    private readonly AppDbContext _db;
    private readonly IHashEntryRepository _hashEntryRepository;
    private readonly IHashCountRepository _hashCountRepository;

    public HashProcessingService(AppDbContext db, IHashEntryRepository hashEntryRepository, IHashCountRepository hashCountRepository)
    {
        _db = db;
        _hashEntryRepository = hashEntryRepository;
        _hashCountRepository = hashCountRepository;
    }

    public async Task ProcessIncomingMessage(HashMessage hashMessage, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var inserted = await _hashEntryRepository.InsertIgnoreAsync(
                new HashEntry
                {
                    MessageId = hashMessage.MessageId,
                    Sha1 = hashMessage.Sha1,
                    Date = hashMessage.Date
                }, cancellationToken);

            // if new hash message was inserted only then we increment the aggregate table
            if (inserted)
            {
                // increment hash count which is aggregate table
                await _hashCountRepository.IncrementAsync(hashMessage.Date, 1, cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
